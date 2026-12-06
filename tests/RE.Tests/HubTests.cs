using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;

namespace RE.Tests;

public class HubTests
{
    private const int PATIENCE_MS = 2000;
    private const int POLL_MS = 20;

    private const string HAND_Y = "plate-stage.hand-y";

    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public void SetUp() => _factory = new WebApplicationFactory<Program>();

    [TearDown]
    public async Task TearDown() => await _factory.DisposeAsync();

    [Test]
    public async Task BrowserReceivesSnapshotsOfEveryMotor()
    {
        await using Browser browser = await ConnectBrowser();

        Assert.That( () => browser.HasSnapshot( snapshot => snapshot.GetArrayLength() == 10 ), Is.True.After( 1000, POLL_MS ) );
        Assert.That( () => browser.HasDevices, Is.True.After( 1000, POLL_MS ) );
        Assert.That( () => browser.HasProtocol, Is.True.After( 1000, POLL_MS ) );
    }

    [Test]
    public async Task MoveFromBrowserMovesTheMotor()
    {
        await using Browser browser = await ConnectBrowser();

        await browser.Send( "Move", HAND_Y, 5 );

        Assert.That( () => browser.HasSnapshot( snapshot => IsAt( snapshot, HAND_Y, 5 ) && LastFrom( snapshot, HAND_Y ) == "panel" ), Is.True.After( PATIENCE_MS, POLL_MS ) );
    }

    [Test]
    public async Task RefusedCommandSendsErrorToThatBrowserOnly()
    {
        await using Browser sender = await ConnectBrowser();
        await using Browser bystander = await ConnectBrowser();

        await sender.Send( "Move", HAND_Y, 300 );

        Assert.That( () => sender.Errors.FirstOrDefault(), Does.Contain( "position out of range" ).After( PATIENCE_MS, POLL_MS ) );
        await Task.Delay( 300 );
        bystander.Errors.ShouldBeEmpty();
    }

    [Test]
    public async Task StopFromBrowserHaltsTheMotor()
    {
        await using Browser browser = await ConnectBrowser();
        await browser.Send( "Move", HAND_Y, 270 );
        await Task.Delay( 200 );

        await browser.Send( "Stop", HAND_Y );

        Assert.That( () => browser.HasSnapshot( snapshot => IsHaltedBetween( snapshot, HAND_Y, 0, 270 ) ), Is.True.After( PATIENCE_MS, POLL_MS ) );
    }

    [Test]
    public async Task HomeFromBrowserHomesThatMotor()
    {
        await using Browser browser = await ConnectBrowser();

        await browser.Send( "Home", HAND_Y );

        Assert.That( () => browser.HasSnapshot( snapshot => AxisOf( snapshot, HAND_Y ).GetProperty( "homed" ).GetBoolean() ), Is.True.After( PATIENCE_MS, POLL_MS ) );
    }

    [Test]
    public async Task HomeAllFromBrowserHomesEveryMotor()
    {
        await using Browser browser = await ConnectBrowser();

        await browser.Send( "HomeAll" );

        Assert.That( () => browser.HasSnapshot( snapshot => snapshot.EnumerateArray()
            .Where( axis => axis.GetProperty( "device" ).GetString() != "plate-stage.hand-r" )
            .All( axis => axis.GetProperty( "homed" ).GetBoolean() ) ), Is.True.After( PATIENCE_MS, POLL_MS ) );
    }

    private static bool IsHaltedBetween( JsonElement snapshot, string device, double low, double high )
    {
        JsonElement axis = AxisOf( snapshot, device );
        double position = axis.GetProperty( "position" ).GetDouble();
        return !axis.GetProperty( "moving" ).GetBoolean() && position > low && position < high;
    }

    private static JsonElement AxisOf( JsonElement snapshot, string device )
    {
        return snapshot.EnumerateArray().Single( axis => axis.GetProperty( "device" ).GetString() == device );
    }

    private static bool IsAt( JsonElement snapshot, string device, double position )
    {
        JsonElement axis = AxisOf( snapshot, device );
        return !axis.GetProperty( "moving" ).GetBoolean() && Math.Abs( axis.GetProperty( "position" ).GetDouble() - position ) < 1e-9;
    }

    private static string? LastFrom( JsonElement snapshot, string device )
    {
        return AxisOf( snapshot, device ).GetProperty( "lastFrom" ).GetString();
    }

    private async Task<Browser> ConnectBrowser()
    {
        HubConnection connection = new HubConnectionBuilder()
            .WithUrl( "http://localhost/hub/sim", options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            } )
            .Build();

        Browser browser = new( connection );
        await connection.StartAsync();
        return browser;
    }

    private sealed class Browser : IAsyncDisposable
    {
        private readonly HubConnection _connection;
        private readonly ConcurrentQueue<string> _errors = new();
        private JsonElement _latest;
        private JsonElement _devices;
        private JsonElement _protocol;

        public IReadOnlyCollection<string> Errors => _errors;
        public bool HasDevices => _devices.ValueKind == JsonValueKind.Object;
        public bool HasProtocol => _protocol.ValueKind == JsonValueKind.Object;

        public Browser( HubConnection connection )
        {
            _connection = connection;
            connection.On<JsonElement>( "Snapshot", snapshot => _latest = snapshot );
            connection.On<JsonElement>( "Devices", devices => _devices = devices );
            connection.On<JsonElement>( "Protocol", protocol => _protocol = protocol );
            connection.On<string>( "Error", _errors.Enqueue );
        }

        public bool HasSnapshot( Func<JsonElement, bool> condition ) => _latest.ValueKind == JsonValueKind.Array && condition( _latest );

        public Task Send( string method, params object[] args ) => _connection.InvokeCoreAsync( method, args );

        public ValueTask DisposeAsync() => _connection.DisposeAsync();
    }
}