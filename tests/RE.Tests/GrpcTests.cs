using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc.Testing;
using RE.Host.Grpc;

namespace RE.Tests;

public class GrpcTests
{
  private const string HAND_Y = "plate-stage.hand-y";

  private WebApplicationFactory<Program> _factory = null!;
  private GrpcChannel _channel = null!;
  private RxSim.RxSimClient _client = null!;

  [SetUp]
  public void SetUp()
  {
    _factory = new WebApplicationFactory<Program>();
    _channel = GrpcChannel.ForAddress( "http://localhost:50061", new GrpcChannelOptions { HttpHandler = _factory.Server.CreateHandler() } );
    _client = new RxSim.RxSimClient( _channel );
  }

  [TearDown]
  public async Task TearDown()
  {
    _channel.Dispose();
    await _factory.DisposeAsync();
  }

  [Test]
  public async Task MoveAnswersWhenDoneAndStatusShowsIt()
  {
    MoveReply reply = await _client.MoveAsync( new MoveRequest { Device = HAND_Y, Position = 5, UseLimit = true } );

    reply.Ok.ShouldBeTrue();
    MotorStatus status = await _client.GetStatusAsync( new MotorRef { Device = HAND_Y } );
    status.Position.ShouldBe( 5 );
    status.Moving.ShouldBeFalse();
  }

  [Test]
  public async Task RefusedMoveAnswersNotOk()
  {
    MoveReply reply = await _client.MoveAsync( new MoveRequest { Device = HAND_Y, Position = 300, UseLimit = true } );

    reply.Ok.ShouldBeFalse();
    reply.Error.ShouldBe( "position out of range" );
  }

  [Test]
  public async Task CancelledCallStopsTheAxis()
  {
    using CancellationTokenSource cancel = new();
    AsyncUnaryCall<MoveReply> call = _client.MoveAsync( new MoveRequest { Device = HAND_Y, Position = 270, UseLimit = true }, cancellationToken: cancel.Token );
    await Task.Delay( 200 );
    ( await StatusOf( HAND_Y ) ).Moving.ShouldBeTrue();

    await cancel.CancelAsync();

    await Should.ThrowAsync<RpcException>( async () => await call );
    Assert.That( () => _client.GetStatus( new MotorRef { Device = HAND_Y } ).Moving, Is.False.After( 1000, 20 ) );
    MotorStatus status = await StatusOf( HAND_Y );
    status.Position.ShouldBeLessThan( 270 );
  }

  [Test]
  public async Task StopHaltsTheAxis()
  {
    AsyncUnaryCall<MoveReply> call = _client.MoveAsync( new MoveRequest { Device = HAND_Y, Position = 270, UseLimit = true } );
    await Task.Delay( 200 );

    await _client.StopAsync( new MotorRef { Device = HAND_Y } );

    MotorStatus status = await StatusOf( HAND_Y );
    status.Moving.ShouldBeFalse();
    status.Position.ShouldBeLessThan( 270 );
    ( await call ).Ok.ShouldBeFalse();
  }

  [Test]
  public async Task HomeAnswersWhenHomed()
  {
    MoveReply reply = await _client.HomeAsync( new MotorRef { Device = HAND_Y } );

    reply.Ok.ShouldBeTrue();
    ( await StatusOf( HAND_Y ) ).Homed.ShouldBeTrue();
  }

  [Test]
  public async Task UnknownDeviceIsRefused()
  {
    MoveReply reply = await _client.MoveAsync( new MoveRequest { Device = "no.such.motor", Position = 5, UseLimit = true } );

    reply.Ok.ShouldBeFalse();
    reply.Error.ShouldContain( "no.such.motor" );
    RpcException error = await Should.ThrowAsync<RpcException>( async () => await StatusOf( "no.such.motor" ) );
    error.StatusCode.ShouldBe( StatusCode.NotFound );
  }

  private async Task<MotorStatus> StatusOf( string device )
  {
    return await _client.GetStatusAsync( new MotorRef { Device = device } );
  }
}
