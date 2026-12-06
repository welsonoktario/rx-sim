using System.Globalization;
using Grpc.Core;
using RE.Engine;
using RE.Engine.Protocol;
using RE.Host.Grpc;

namespace RE.Host;

public sealed class RxSimService( Simulator simulator, ProtocolPlayer player ) : RxSim.RxSimBase
{
    public override async Task<MoveReply> Home( MotorRef request, ServerCallContext context )
    {
        player.YieldToExternalControl();
        MoveResult result = await simulator.HomeAsync( request.Device, CommandSource.ReControl, context.CancellationToken );
        return ToReply( result );
    }

    public override async Task<MoveReply> Move( MoveRequest request, ServerCallContext context )
    {
        player.YieldToExternalControl();
        // use_limit is not read: rx-sim always keeps moves inside min...max
        MoveSpeed speed = new( ZeroToNull( request.Velocity ), ZeroToNull( request.Acceleration ), ZeroToNull( request.Jerk ) );
        MoveResult result = await simulator.MoveAsync( request.Device, request.Position, speed, CommandSource.ReControl, context.CancellationToken );
        return ToReply( result );
    }

    public override async Task<MoveReply> Spin( SpinRequest request, ServerCallContext context )
    {
        player.YieldToExternalControl();
        double velocity = request.Velocity == 0 ? 250.0 : request.Velocity;
        MoveResult result = await simulator.SpinAsync( request.Device, velocity, CommandSource.ReControl, context.CancellationToken );
        return ToReply( result );
    }

    public override Task<Empty> Stop( MotorRef request, ServerCallContext context )
    {
        simulator.Stop( request.Device, CommandSource.ReControl );
        return Task.FromResult( new Empty() );
    }

    public override Task<MotorStatus> GetStatus( MotorRef request, ServerCallContext context )
    {
        if( simulator.IsUnfitted( request.Device ) )
        {
            return Task.FromResult( new MotorStatus
            {
                Position = 0,
                Moving = false,
                Homing = false,
                Homed = true
            } );
        }

        if( request.Device == Simulator.STIRRER_DEVICE )
        {
            DeviceState dev = simulator.DeviceSnapshot();
            return Task.FromResult( new MotorStatus
            {
                Position = 0,
                Moving = dev.StirrerActive,
                Homing = false,
                Homed = true
            } );
        }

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

    public override Task<Empty> ReportEvent( DeviceEventRequest request, ServerCallContext context )
    {
        switch( request.Kind.ToLowerInvariant() )
        {
            case "led":
                bool rainbow = string.Equals( request.Value, "Rainbow", StringComparison.OrdinalIgnoreCase );
                simulator.SetLed( string.IsNullOrEmpty( request.Value ) ? "Off" : request.Value, rainbow );
                break;

            case "gripper":
                simulator.SetGripper( request.Active );
                break;

            case "pump":
                if( !string.IsNullOrEmpty( request.Target ) )
                    simulator.SetPumpState( request.Target, request.Active );
                break;

            case "pump-target":
                if( !string.IsNullOrEmpty( request.Target ) && double.TryParse( request.Value, CultureInfo.InvariantCulture, out double targetVal ) )
                    simulator.SetPumpTarget( request.Target, targetVal );
                break;

            case "peristaltic":
                if( !string.IsNullOrEmpty( request.Target ) )
                {
                    double? dose = double.TryParse( request.Value, CultureInfo.InvariantCulture, out double parsedDose ) ? parsedDose : null;
                    simulator.SetPeristaltic( request.Target, request.Active, direction: dose is null && !string.IsNullOrEmpty( request.Value ) ? request.Value : null, dose: dose );
                }

                break;

            case "valve":
                if( !string.IsNullOrEmpty( request.Target ) )
                {
                    string[] valves = request.Target.Split( ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries );
                    simulator.SetValves( valves, request.Active );
                }

                break;

            case "clean-source":
                simulator.SetCleanSource( string.IsNullOrEmpty( request.Value ) ? null : request.Value );
                break;

            case "stirrer":
                double vel = double.TryParse( request.Value, CultureInfo.InvariantCulture, out double parsedVel ) ? parsedVel : 250.0;
                simulator.Spin( Simulator.STIRRER_DEVICE, vel, request.Active, CommandSource.ReControl );
                break;
        }

        return Task.FromResult( new Empty() );
    }

    private static double? ZeroToNull( double value ) => value == 0 ? null : value;

    private static MoveReply ToReply( MoveResult result ) => new() { Ok = result.Ok, Error = result.Error ?? "" };
}