using Grpc.Core;
using RE.Engine;
using RE.Host.Grpc;

namespace RE.Host;

public sealed class RxSimService( Simulator simulator ) : RxSim.RxSimBase
{
  public override async Task<MoveReply> Home( MotorRef request, ServerCallContext context )
  {
    MoveResult result = await simulator.HomeAsync( request.Device, CommandSource.ReControl, context.CancellationToken );
    return ToReply( result );
  }

  public override async Task<MoveReply> Move( MoveRequest request, ServerCallContext context )
  {
    // use_limit is not read: rx-sim always keeps moves inside min...max
    MoveSpeed speed = new( ZeroToNull( request.Velocity ), ZeroToNull( request.Acceleration ), ZeroToNull( request.Jerk ) );
    MoveResult result = await simulator.MoveAsync( request.Device, request.Position, speed, CommandSource.ReControl, context.CancellationToken );
    return ToReply( result );
  }

  public override Task<Empty> Stop( MotorRef request, ServerCallContext context )
  {
    simulator.Stop( request.Device, CommandSource.ReControl );
    return Task.FromResult( new Empty() );
  }

  public override Task<MotorStatus> GetStatus( MotorRef request, ServerCallContext context )
  {
    AxisState? state = simulator.Snapshot().FirstOrDefault( s => s.Device == request.Device );
    if( state is null ) throw new RpcException( new Status( StatusCode.NotFound, $"unknown device '{request.Device}'" ) );

    return Task.FromResult( new MotorStatus
    {
        Position = state.Position,
        Moving = state.Moving,
        Homing = state.Homing,
        Homed = state.Homed
    } );
  }

  private static double? ZeroToNull( double value ) => value == 0 ? null : value;

  private static MoveReply ToReply( MoveResult result ) => new() { Ok = result.Ok, Error = result.Error ?? "" };
}
