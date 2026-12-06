using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc.Testing;
using RE.Host.Grpc;

namespace RE.Tests;

public class ProtocolApiTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _http = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _http = _factory.CreateClient();
    }

    [TearDown]
    public async Task TearDown()
    {
        _http.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task SamplesListAndLoadBundledSampleProtocol()
    {
        string[]? samples = await _http.GetFromJsonAsync<string[]>( "/api/protocol/samples" );
        samples.ShouldNotBeNull();
        samples.ShouldContain( "sample_protocol_sw.log" );

        HttpResponseMessage loadResp = await _http.PostAsync( "/api/protocol/samples/sample_protocol_sw.log", null );
        loadResp.StatusCode.ShouldBe( HttpStatusCode.OK );

        JsonElement script = await loadResp.Content.ReadFromJsonAsync<JsonElement>();
        script.GetProperty( "name" ).GetString().ShouldBe( "Sample Protocol" );
        script.GetProperty( "chapters" ).GetArrayLength().ShouldBe( 15 );
        script.GetProperty( "steps" ).GetArrayLength().ShouldBeGreaterThan( 50 );

        HttpResponseMessage getResp = await _http.GetAsync( "/api/protocol/script" );
        getResp.StatusCode.ShouldBe( HttpStatusCode.OK );
    }

    [Test]
    public async Task TransportEndpointsPlayPauseStepSeekAndSpeedWork()
    {
        await _http.PostAsync( "/api/protocol/samples/sample_protocol_sw.log", null );

        JsonElement next = await PostJson( "/api/protocol/step/next" );
        next.GetProperty( "stepIndex" ).GetInt32().ShouldBe( 1 );

        JsonElement back = await PostJson( "/api/protocol/step/back" );
        back.GetProperty( "stepIndex" ).GetInt32().ShouldBe( 0 );

        JsonElement sought = await PostJson( "/api/protocol/seek", new { stepIndex = 10 } );
        sought.GetProperty( "stepIndex" ).GetInt32().ShouldBe( 10 );

        JsonElement sped = await PostJson( "/api/protocol/speed", new { speed = 4.0 } );
        sped.GetProperty( "speed" ).GetDouble().ShouldBe( 4.0 );

        JsonElement playing = await PostJson( "/api/protocol/play" );
        playing.GetProperty( "state" ).GetString().ShouldBe( "playing" );

        JsonElement paused = await PostJson( "/api/protocol/pause" );
        paused.GetProperty( "state" ).GetString().ShouldBe( "paused" );

        JsonElement stopped = await PostJson( "/api/protocol/stop" );
        stopped.GetProperty( "stepIndex" ).GetInt32().ShouldBe( 0 );
        stopped.GetProperty( "elapsedMs" ).GetDouble().ShouldBe( 0 );
    }

    [Test]
    public async Task LoadTimelineAcceptsDryRunJsonAndGrpcYieldsActiveReplay()
    {
        var payload = new
        {
            autoPlay = true,
            timeline = new
            {
                name = "DryRun Test",
                labware = "Test Plate",
                durationMs = 5000.0,
                chapters = new[] { new { name = "Init", offsetMs = 0.0 } },
                items = new object[]
                {
                new
                {
                    offsetMs = 0.0,
                    durationMs = 100.0,
                    task = "Init",
                    subTask = ( string? )null,
                    type = "LedSetColorSeq",
                    arg = ( object )new { Color = "Blue", Fade = true },
                    desc = "turn led blue"
                },
                new
                {
                    offsetMs = 1000.0,
                    durationMs = 500.0,
                    task = "Init",
                    subTask = ( string? )null,
                    type = "MotorMoveAbsSeq",
                    arg = ( object )new { Target = "PlateStageY", Args = new { Pos = 50.0 } },
                    desc = "move y"
                }
                }
            }
        };

        HttpResponseMessage loadResp = await _http.PostAsJsonAsync( "/api/protocol/load-timeline", payload );
        loadResp.StatusCode.ShouldBe( HttpStatusCode.OK );

        // Now simulate re-control taking over via gRPC — active replay must yield (pause)
        using GrpcChannel channel = GrpcChannel.ForAddress( "http://localhost:50061", new GrpcChannelOptions { HttpHandler = _factory.Server.CreateHandler() } );
        RxSim.RxSimClient grpc = new( channel );
        MoveReply reply = await grpc.MoveAsync( new MoveRequest { Device = "plate-stage.hand-y", Position = 5, UseLimit = true } );
        reply.Ok.ShouldBeTrue();

        JsonElement status = await PostJson( "/api/protocol/speed", new { speed = 1.0 } );
        status.GetProperty( "state" ).GetString().ShouldBe( "paused" );
    }

    [Test]
    public async Task InvalidLogReturnsBadRequest()
    {
        HttpResponseMessage resp = await _http.PostAsJsonAsync( "/api/protocol/load", new { name = "bad.log", content = "not a protocol log" } );
        resp.StatusCode.ShouldBe( HttpStatusCode.BadRequest );
    }

    private async Task<JsonElement> PostJson( string url, object? body = null )
    {
        HttpResponseMessage resp = body is null
            ? await _http.PostAsync( url, null )
            : await _http.PostAsJsonAsync( url, body );
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<JsonElement>();
    }
}