using RE.Engine.Machine;
using RE.Engine.Motion;

namespace RE.Engine;

public sealed class Simulator
{
    public const string STIRRER_DEVICE = "trough-station.stirrer";
    private const double SAME_POSITION_TOLERANCE = 1e-9;
    private const double LID_PICKUP_Z_THRESHOLD = 40.0;

    private readonly TimeProvider _time;
    private readonly SCurveCalculatorGenerator _planner = new();
    private readonly Dictionary<string, AxisRuntime> _axes;
    private readonly IReadOnlySet<string> _unfittedDevices;

    // ponytail: one lock for all axes and device state; fine for 14 motors
    private readonly Lock _lock = new();

    private LedState _led = DeviceState.Initial.Led;
    private bool _gripperClosed;
    private bool _lidHeld;
    private bool _stirrerActive;
    private double _stirrerVelocity;
    private ActiveSpin? _activeSpin;
    private readonly HashSet<string> _openValves = new( StringComparer.Ordinal );
    private string? _cleanSource;
    private readonly Dictionary<string, PumpState> _pumps = new( StringComparer.Ordinal );

    public Simulator( Machine.Machine machine, TimeProvider time )
    {
        _time = time;
        _axes = machine.Axes.ToDictionary( a => a.Device, a => new AxisRuntime( a ) );
        _unfittedDevices = machine.UnfittedDevices;
    }

    public bool IsUnfitted( string device ) => _unfittedDevices.Contains( device );

    public bool TryGetAxis( string device, out Axis axis )
    {
        if( _axes.TryGetValue( device, out AxisRuntime? runtime ) )
        {
            axis = runtime.Definition;
            return true;
        }

        axis = null!;
        return false;
    }

    public double? GetPosition( string device )
    {
        lock( _lock )
        {
            return _axes.TryGetValue( device, out AxisRuntime? axis ) ? CurrentPosition( axis ) : null;
        }
    }

    public Task<MoveResult> MoveAsync( string device, double position, MoveSpeed? speed, CommandSource from, CancellationToken token )
    {
        lock( _lock )
        {
            if( _unfittedDevices.Contains( device ) ) return Task.FromResult( new MoveResult( true ) );
            if( !_axes.TryGetValue( device, out AxisRuntime? axis ) ) return Refused( UnknownDevice( device ) );
            if( axis.Homing ) return Refused( "axis is homing" );
            Axis definition = axis.Definition;

            // re-control's "free" moves stay inside min...max too, like its simulated motor
            bool inRange = position >= definition.Min && position <= definition.Max;
            if( !inRange ) return Refused( "position out of range" );

            MoveSpeed given = speed ?? new MoveSpeed();
            Speeds speeds = new(
                given.Velocity ?? definition.Velocity,
                given.Acceleration ?? definition.Acceleration,
                given.Jerk ?? definition.Jerk );
            return StartMove( axis, position, speeds, isHoming: false, from, token );
        }
    }

    public Task<MoveResult> HomeAsync( string device, CommandSource from, CancellationToken token )
    {
        lock( _lock )
        {
            if( _unfittedDevices.Contains( device ) ) return Task.FromResult( new MoveResult( true ) );
            if( !_axes.TryGetValue( device, out AxisRuntime? axis ) ) return Refused( UnknownDevice( device ) );
            return HomeAxis( axis, from, token );
        }
    }

    public IReadOnlyList<Task<MoveResult>> HomeAll( CommandSource from )
    {
        lock( _lock )
        {
            return _axes.Values
                .Where( axis => axis.Definition.Homing is not null )
                .Select( axis => HomeAxis( axis, from, CancellationToken.None ) )
                .ToList();
        }
    }

    public MoveResult Stop( string device, CommandSource from )
    {
        lock( _lock )
        {
            if( device == STIRRER_DEVICE )
            {
                StopSpinUnsafe( new MoveResult( false, "stopped" ) );
                return new MoveResult( true );
            }

            if( _unfittedDevices.Contains( device ) ) return new MoveResult( true );
            if( !_axes.TryGetValue( device, out AxisRuntime? axis ) ) return new MoveResult( false, UnknownDevice( device ) );
            axis.LastFrom = from;
            StopAxis( axis, new MoveResult( false, "stopped" ) );
            return new MoveResult( true );
        }
    }

    public void StopAll( CommandSource from )
    {
        lock( _lock )
        {
            foreach( AxisRuntime axis in _axes.Values )
            {
                if( axis.Moving )
                {
                    axis.LastFrom = from;
                    StopAxis( axis, new MoveResult( false, "stopped" ) );
                }
            }

            StopSpinUnsafe( new MoveResult( false, "stopped" ) );
        }
    }

    public MoveResult Spin( string device, double velocity, bool active, CommandSource from )
    {
        lock( _lock )
        {
            if( device != STIRRER_DEVICE ) return new MoveResult( false, UnknownDevice( device ) );
            if( !active )
            {
                StopSpinUnsafe( new MoveResult( true ) );
                return new MoveResult( true );
            }

            _stirrerActive = true;
            _stirrerVelocity = velocity;
            _ = from;
            return new MoveResult( true );
        }
    }

    public Task<MoveResult> SpinAsync( string device, double velocity, CommandSource from, CancellationToken token )
    {
        lock( _lock )
        {
            if( device != STIRRER_DEVICE ) return Refused( UnknownDevice( device ) );
            if( token.IsCancellationRequested ) return Task.FromResult( new MoveResult( false, "cancelled" ) );

            StopSpinUnsafe( new MoveResult( true ) );
            _stirrerActive = true;
            _stirrerVelocity = velocity;
            _ = from;

            ActiveSpin spin = new();
            _activeSpin = spin;
            spin.Registration = token.Register( () => CancelSpin( spin ) );
            return spin.Completion.Task;
        }
    }

    private void CancelSpin( ActiveSpin spin )
    {
        lock( _lock )
        {
            if( _activeSpin == spin )
                StopSpinUnsafe( new MoveResult( false, "cancelled" ) );
        }
    }

    private void StopSpinUnsafe( MoveResult result )
    {
        _stirrerActive = false;
        _stirrerVelocity = 0;
        if( _activeSpin is not { } spin ) return;
        _activeSpin = null;
        spin.Registration.Unregister();
        spin.Completion.TrySetResult( result );
    }

    public void SetLed( string color, bool rainbow )
    {
        lock( _lock )
        {
            _led = new LedState( color, rainbow );
        }
    }

    public void SetGripper( bool closed )
    {
        lock( _lock )
        {
            _gripperClosed = closed;
            if( closed )
            {
                if( _axes.TryGetValue( "delidder.head-z", out AxisRuntime? delidder ) && CurrentPosition( delidder ) >= LID_PICKUP_Z_THRESHOLD )
                    _lidHeld = true;
            }
            else
            {
                _lidHeld = false;
            }
        }
    }

    public void SetPumpState( string target, bool active )
    {
        lock( _lock )
        {
            PumpState existing = _pumps.GetValueOrDefault( target ) ?? new PumpState( false, 0 );
            _pumps[target] = existing with { Active = active };
        }
    }

    public void SetPumpTarget( string target, double value )
    {
        lock( _lock )
        {
            PumpState existing = _pumps.GetValueOrDefault( target ) ?? new PumpState( false, 0 );
            _pumps[target] = existing with { Target = value };
        }
    }

    public void SetPeristaltic( string target, bool active, string? direction = null, double? dose = null )
    {
        lock( _lock )
        {
            PumpState existing = _pumps.GetValueOrDefault( target ) ?? new PumpState( false, 0 );
            _pumps[target] = new PumpState( active, existing.Target, direction ?? existing.Direction, active ? dose ?? existing.Dose : null );
        }
    }

    public void SetValves( IEnumerable<string> valves, bool open )
    {
        lock( _lock )
        {
            foreach( string valve in valves )
            {
                if( open ) _openValves.Add( valve );
                else _openValves.Remove( valve );
            }
        }
    }

    public void SetCleanSource( string? source )
    {
        lock( _lock )
        {
            _cleanSource = source;
        }
    }

    public SimulatorKeyframe CaptureKeyframe()
    {
        lock( _lock )
        {
            Dictionary<string, double> positions = _axes.ToDictionary( kv => kv.Key, kv => CurrentPosition( kv.Value ) );
            HashSet<string> homed = _axes.Where( kv => kv.Value.Homed ).Select( kv => kv.Key ).ToHashSet();
            return new SimulatorKeyframe( positions, homed, SnapshotDevicesUnsafe() );
        }
    }

    public void RestoreKeyframe( SimulatorKeyframe keyframe, CommandSource from )
    {
        lock( _lock )
        {
            foreach( AxisRuntime axis in _axes.Values )
            {
                if( axis.Move is not null )
                    EndMove( axis, new MoveResult( false, "stopped" ) );

                axis.Position = keyframe.Positions.TryGetValue( axis.Definition.Device, out double pos ) ? pos : 0;
                axis.Homed = keyframe.HomedDevices.Contains( axis.Definition.Device );
                axis.LastFrom = from;
            }

            DeviceState d = keyframe.Devices;
            StopSpinUnsafe( new MoveResult( false, "stopped" ) );
            _led = d.Led;
            _gripperClosed = d.GripperClosed;
            _lidHeld = d.LidHeld;
            _stirrerActive = d.StirrerActive;
            _stirrerVelocity = d.StirrerVelocity;
            _openValves.Clear();
            foreach( string valve in d.OpenValves ) _openValves.Add( valve );
            _cleanSource = d.CleanSource;
            _pumps.Clear();
            foreach( KeyValuePair<string, PumpState> kv in d.Pumps ) _pumps[kv.Key] = kv.Value;
        }
    }

    public void Tick()
    {
        lock( _lock )
        {
            foreach( AxisRuntime axis in _axes.Values.Where( IsMoveTimeUp ) )
                FinishMove( axis );
        }
    }

    public IReadOnlyList<AxisState> Snapshot()
    {
        lock( _lock )
        {
            return _axes.Values.Select( ToState ).ToList();
        }
    }

    public DeviceState DeviceSnapshot()
    {
        lock( _lock )
        {
            return SnapshotDevicesUnsafe();
        }
    }

    private DeviceState SnapshotDevicesUnsafe() => new(
        _led,
        _gripperClosed,
        _lidHeld,
        _stirrerActive,
        _stirrerVelocity,
        _openValves.Order( StringComparer.Ordinal ).ToList(),
        _cleanSource,
        new Dictionary<string, PumpState>( _pumps, StringComparer.Ordinal ) );

    private static Task<MoveResult> Refused( string error ) => Task.FromResult( new MoveResult( false, error ) );

    private static string UnknownDevice( string device ) => $"unknown device '{device}'";

    private Task<MoveResult> HomeAxis( AxisRuntime axis, CommandSource from, CancellationToken token )
    {
        if( axis.Definition.Homing is not { } homing ) return Refused( "homing not supported" );
        Speeds speeds = new( homing.Velocity, homing.Acceleration, axis.Definition.Jerk );
        axis.Homed = false;
        return StartMove( axis, 0, speeds, isHoming: true, from, token );
    }

    private Task<MoveResult> StartMove( AxisRuntime axis, double target, Speeds speeds, bool isHoming, CommandSource from, CancellationToken token )
    {
        double start = CurrentPosition( axis );
        bool alreadyThere = Math.Abs( target - start ) < SAME_POSITION_TOLERANCE;
        MotionCalculator? plan = alreadyThere ? null : _planner.Generate( start, target, speeds.Velocity, speeds.Acceleration, speeds.Jerk );

        StopAxis( axis, new MoveResult( true, "overridden by move" ) );
        axis.LastFrom = from;

        if( alreadyThere )
        {
            axis.Position = target;
            axis.Homed |= isHoming;
            return Task.FromResult( new MoveResult( true ) );
        }

        ActiveMove move = new( plan!, target, isHoming, _time.GetTimestamp() );
        axis.Move = move;
        move.Registration = token.Register( () => CancelMove( axis, move ) );
        return move.Completion.Task;
    }

    private void CancelMove( AxisRuntime axis, ActiveMove move )
    {
        lock( _lock )
        {
            if( axis.Move == move ) StopAxis( axis, new MoveResult( false, "cancelled" ) );
        }
    }

    private void StopAxis( AxisRuntime axis, MoveResult result )
    {
        if( axis.Move is null ) return;
        axis.Position = CurrentPosition( axis );
        EndMove( axis, result );
    }

    private static void FinishMove( AxisRuntime axis )
    {
        axis.Position = axis.Move!.Target;
        axis.Homed |= axis.Move.IsHoming;
        EndMove( axis, new MoveResult( true ) );
    }

    private static void EndMove( AxisRuntime axis, MoveResult result )
    {
        ActiveMove move = axis.Move!;
        axis.Move = null;
        move.Registration.Unregister(); // Dispose could wait on a cancel callback that is waiting for our lock
        move.Completion.TrySetResult( result );
    }

    private bool IsMoveTimeUp( AxisRuntime axis )
    {
        return axis.Move is not null && ElapsedSeconds( axis.Move ) >= axis.Move.Plan.TotalTime.TotalSeconds;
    }

    private double CurrentPosition( AxisRuntime axis )
    {
        return axis.Move is null ? axis.Position : axis.Move.Plan.Calculate( ElapsedSeconds( axis.Move ) ).Position;
    }

    private double ElapsedSeconds( ActiveMove move ) => _time.GetElapsedTime( move.StartTimestamp ).TotalSeconds;

    private AxisState ToState( AxisRuntime axis )
    {
        return new AxisState( axis.Definition.Device, CurrentPosition( axis ), axis.Moving, axis.Homing, axis.Homed, axis.LastFrom );
    }

    private readonly record struct Speeds( double Velocity, double Acceleration, double Jerk );

    private sealed class AxisRuntime( Axis definition )
    {
        public Axis Definition { get; } = definition;
        public double Position { get; set; }
        public ActiveMove? Move { get; set; }
        public bool Homed { get; set; }
        public CommandSource? LastFrom { get; set; }
        public bool Moving => Move is not null;
        public bool Homing => Move?.IsHoming ?? false;
    }

    private sealed class ActiveMove( MotionCalculator plan, double target, bool isHoming, long startTimestamp )
    {
        public MotionCalculator Plan { get; } = plan;
        public double Target { get; } = target;
        public bool IsHoming { get; } = isHoming;
        public long StartTimestamp { get; } = startTimestamp;
        public TaskCompletionSource<MoveResult> Completion { get; } = new( TaskCreationOptions.RunContinuationsAsynchronously );
        public CancellationTokenRegistration Registration { get; set; }
    }

    private sealed class ActiveSpin
    {
        public TaskCompletionSource<MoveResult> Completion { get; } = new( TaskCreationOptions.RunContinuationsAsynchronously );
        public CancellationTokenRegistration Registration { get; set; }
    }
}