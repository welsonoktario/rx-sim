using RE.Engine.Machine;

namespace RE.Engine.Protocol;

public sealed class ProtocolPlayer
{
    private const double MIN_SPEED = 0.25;
    private const double MAX_SPEED = 16.0;
    private const double TRI_MIN_POS = 0.0;
    private const double TRI_MID_POS = 7.8;
    private const double TRI_MAX_POS = 29.0;
    private const double TRI_VELOCITY = 30.0;
    private const double TILT_VELOCITY = 100.0;
    private const double LID_PICKUP_Z_THRESHOLD = 40.0;

    private readonly Simulator _simulator;
    private readonly TimeProvider _time;
    private readonly Lock _lock = new();
    private readonly HashSet<string> _transientPumps = new( StringComparer.Ordinal );

    private ProtocolScript? _script;
    private IReadOnlyList<SimulatorKeyframe> _keyframes = [];
    private ProtocolPlaybackState _state = ProtocolPlaybackState.Idle;
    private TimeSpan _elapsed = TimeSpan.Zero;
    private double _speed = 1.0;
    private int _stepIndex;
    private long _lastTickTimestamp;

    public ProtocolPlayer( Simulator simulator, TimeProvider time )
    {
        _simulator = simulator;
        _time = time;
        _lastTickTimestamp = time.GetTimestamp();
    }

    public ProtocolScript? CurrentScript
    {
        get
        {
            lock( _lock )
            {
                return _script;
            }
        }
    }

    public ProtocolStatus Load( ProtocolScript script, bool autoPlay = false )
    {
        lock( _lock )
        {
            _script = script;
            _keyframes = BuildKeyframes( script );
            _transientPumps.Clear();
            _elapsed = TimeSpan.Zero;
            _stepIndex = 0;
            _lastTickTimestamp = _time.GetTimestamp();
            _simulator.RestoreKeyframe( _keyframes[0], CommandSource.Replay );
            _state = autoPlay ? ProtocolPlaybackState.Playing : ProtocolPlaybackState.Paused;

            if( autoPlay )
                DispatchDueStepsUnsafe();

            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus Play()
    {
        lock( _lock )
        {
            if( _script is null ) return SnapshotUnsafe();

            if( _state == ProtocolPlaybackState.Completed || _stepIndex >= _script.Steps.Count )
            {
                _elapsed = TimeSpan.Zero;
                _stepIndex = 0;
                _transientPumps.Clear();
                _simulator.RestoreKeyframe( _keyframes[0], CommandSource.Replay );
            }

            _state = ProtocolPlaybackState.Playing;
            _lastTickTimestamp = _time.GetTimestamp();
            DispatchDueStepsUnsafe();
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus Pause()
    {
        lock( _lock )
        {
            if( _state == ProtocolPlaybackState.Playing )
            {
                _state = ProtocolPlaybackState.Paused;
                _simulator.StopAll( CommandSource.Replay );
            }

            _lastTickTimestamp = _time.GetTimestamp();
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus Stop()
    {
        lock( _lock )
        {
            if( _script is null ) return SnapshotUnsafe();

            _state = ProtocolPlaybackState.Paused;
            _elapsed = TimeSpan.Zero;
            _stepIndex = 0;
            _transientPumps.Clear();
            _lastTickTimestamp = _time.GetTimestamp();
            _simulator.RestoreKeyframe( _keyframes[0], CommandSource.Replay );
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus StepNext()
    {
        lock( _lock )
        {
            if( _script is null || _stepIndex >= _script.Steps.Count ) return SnapshotUnsafe();

            // Restore the steady state before this step so stepping while paused is exact and animates cleanly.
            if( _state != ProtocolPlaybackState.Playing )
                _simulator.RestoreKeyframe( _keyframes[_stepIndex], CommandSource.Replay );

            ProtocolStepGroup step = _script.Steps[_stepIndex];
            DispatchStepUnsafe( step );
            _stepIndex++;
            _elapsed = step.Offset;
            _lastTickTimestamp = _time.GetTimestamp();

            if( _stepIndex >= _script.Steps.Count && _state == ProtocolPlaybackState.Playing )
            {
                _elapsed = _script.Duration;
                _state = ProtocolPlaybackState.Completed;
            }

            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus StepBack()
    {
        lock( _lock )
        {
            if( _script is null ) return SnapshotUnsafe();

            int target = Math.Max( 0, _stepIndex - 1 );
            _stepIndex = target;
            _elapsed = target == 0 ? TimeSpan.Zero : _script.Steps[target - 1].Offset;
            _transientPumps.Clear();
            _simulator.RestoreKeyframe( _keyframes[target], CommandSource.Replay );

            if( _state == ProtocolPlaybackState.Completed )
                _state = ProtocolPlaybackState.Paused;

            _lastTickTimestamp = _time.GetTimestamp();
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus SeekToTime( TimeSpan offset )
    {
        lock( _lock )
        {
            if( _script is null ) return SnapshotUnsafe();

            TimeSpan clamped = offset < TimeSpan.Zero ? TimeSpan.Zero : offset > _script.Duration ? _script.Duration : offset;
            int targetStep = 0;
            while( targetStep < _script.Steps.Count && _script.Steps[targetStep].Offset <= clamped )
                targetStep++;

            _stepIndex = targetStep;
            _elapsed = clamped;
            _transientPumps.Clear();
            _simulator.RestoreKeyframe( _keyframes[targetStep], CommandSource.Replay );

            if( _state == ProtocolPlaybackState.Completed && clamped < _script.Duration )
                _state = ProtocolPlaybackState.Paused;

            _lastTickTimestamp = _time.GetTimestamp();
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus SeekToStep( int stepIndex )
    {
        lock( _lock )
        {
            if( _script is null ) return SnapshotUnsafe();

            int clamped = Math.Clamp( stepIndex, 0, _script.Steps.Count );
            _stepIndex = clamped;
            _elapsed = clamped == 0 ? TimeSpan.Zero : _script.Steps[clamped - 1].Offset;
            _transientPumps.Clear();
            _simulator.RestoreKeyframe( _keyframes[clamped], CommandSource.Replay );

            if( _state == ProtocolPlaybackState.Completed && clamped < _script.Steps.Count )
                _state = ProtocolPlaybackState.Paused;

            _lastTickTimestamp = _time.GetTimestamp();
            return SnapshotUnsafe();
        }
    }

    public ProtocolStatus SetSpeed( double speed )
    {
        lock( _lock )
        {
            if( double.IsFinite( speed ) )
                _speed = Math.Clamp( speed, MIN_SPEED, MAX_SPEED );
            return SnapshotUnsafe();
        }
    }

    public void YieldToExternalControl()
    {
        lock( _lock )
        {
            if( _state == ProtocolPlaybackState.Playing )
                _state = ProtocolPlaybackState.Paused;
            _lastTickTimestamp = _time.GetTimestamp();
        }
    }

    public void Tick()
    {
        lock( _lock )
        {
            long now = _time.GetTimestamp();
            TimeSpan dt = _time.GetElapsedTime( _lastTickTimestamp, now );
            _lastTickTimestamp = now;

            if( _script is null || _state != ProtocolPlaybackState.Playing || dt <= TimeSpan.Zero )
                return;

            _elapsed += TimeSpan.FromTicks( ( long )( dt.Ticks * _speed ) );
            DispatchDueStepsUnsafe();

            if( _stepIndex >= _script.Steps.Count && _elapsed >= _script.Duration )
            {
                _elapsed = _script.Duration;
                _state = ProtocolPlaybackState.Completed;
            }
        }
    }

    public ProtocolStatus Snapshot()
    {
        lock( _lock )
        {
            return SnapshotUnsafe();
        }
    }

    private void DispatchDueStepsUnsafe()
    {
        if( _script is null ) return;

        while( _stepIndex < _script.Steps.Count && _script.Steps[_stepIndex].Offset <= _elapsed )
        {
            DispatchStepUnsafe( _script.Steps[_stepIndex] );
            _stepIndex++;
        }
    }

    private void DispatchStepUnsafe( ProtocolStepGroup step )
    {
        HashSet<string> reactivated = new( StringComparer.Ordinal );
        foreach( ProtocolAction action in step.Actions )
        {
            if( action is PeristalticAction { Active: true } p )
                reactivated.Add( p.Target );
        }

        foreach( string pump in _transientPumps.Where( p => !reactivated.Contains( p ) ).ToList() )
        {
            _simulator.SetPeristaltic( pump, active: false );
            _transientPumps.Remove( pump );
        }

        foreach( ProtocolAction action in step.Actions )
            DispatchActionUnsafe( action );
    }

    private void DispatchActionUnsafe( ProtocolAction action )
    {
        switch( action )
        {
            case MoveAction move:
                DispatchMoveUnsafe( move );
                break;

            case HomeAction home:
                _ = _simulator.HomeAsync( home.Device, CommandSource.Replay, CancellationToken.None );
                break;

            case TriActuatorAction tri:
                double triTarget = TriPosition( tri.State );
                _ = _simulator.MoveAsync( tri.Device, triTarget, ScaleSpeed( tri.Device, velocity: TRI_VELOCITY ), CommandSource.Replay, CancellationToken.None );
                break;

            case TiltAction tilt:
                _ = _simulator.MoveAsync( "plate-stage.hand-r", tilt.Engage ? 1.0 : 0.0, ScaleSpeed( "plate-stage.hand-r", velocity: TILT_VELOCITY ), CommandSource.Replay, CancellationToken.None );
                break;

            case GripperAction gripper:
                _simulator.SetGripper( gripper.Close );
                break;

            case LedAction led:
                _simulator.SetLed( led.Color, led.Rainbow );
                break;

            case PumpStateAction pump:
                _simulator.SetPumpState( pump.Target, pump.Active );
                break;

            case PumpTargetAction pumpTarget:
                _simulator.SetPumpTarget( pumpTarget.Target, pumpTarget.Value );
                break;

            case PeristalticAction peri:
                _simulator.SetPeristaltic( peri.Target, peri.Active, peri.Direction, peri.Dose );
                if( peri.IsTransient && peri.Active ) _transientPumps.Add( peri.Target );
                else _transientPumps.Remove( peri.Target );
                break;

            case ValveAction valve:
                _simulator.SetValves( valve.Valves, valve.Open );
                break;

            case CleanSourceAction cleanSource:
                _simulator.SetCleanSource( cleanSource.Source );
                break;

            case StirrerAction stirrer:
                _simulator.Spin( Simulator.STIRRER_DEVICE, stirrer.Velocity ?? 250.0, stirrer.Activate, CommandSource.Replay );
                break;

            case InfoAction:
                break;
        }
    }

    private void DispatchMoveUnsafe( MoveAction move )
    {
        if( _simulator.IsUnfitted( move.Device ) ) return;
        if( !_simulator.TryGetAxis( move.Device, out Axis axis ) ) return;

        double target;
        if( move.Target is double abs )
            target = abs;
        else if( move.RelativeDistance is double rel )
            target = ( _simulator.GetPosition( move.Device ) ?? 0.0 ) + rel;
        else if( move.Limit is LimitTarget limit )
            target = limit == LimitTarget.Lower ? axis.Min : axis.Max;
        else
            return;

        target = Math.Clamp( target, axis.Min, axis.Max );
        MoveSpeed speed = ResolveMoveSpeed( axis, move );
        _ = _simulator.MoveAsync( move.Device, target, speed, CommandSource.Replay, CancellationToken.None );
    }

    private MoveSpeed ResolveMoveSpeed( Axis axis, MoveAction move )
    {
        double vel = move.Velocity
            ?? ( move.VelocityFraction is double vf ? ResolveFraction( vf, axis.VelocityMin, axis.VelocityMax, axis.Velocity ) : axis.Velocity );
        double acc = move.Acceleration
            ?? ( move.AccelerationFraction is double af ? ResolveFraction( af, axis.AccelerationMin, axis.AccelerationMax, axis.Acceleration ) : axis.Acceleration );
        double jrk = move.Jerk ?? axis.Jerk;

        return Scale( vel, acc, jrk );
    }

    private MoveSpeed ScaleSpeed( string device, double? velocity = null )
    {
        if( !_simulator.TryGetAxis( device, out Axis axis ) ) return new MoveSpeed( velocity );
        return Scale( velocity ?? axis.Velocity, axis.Acceleration, axis.Jerk );
    }

    private MoveSpeed Scale( double vel, double acc, double jrk )
    {
        double k = _speed;
        return new MoveSpeed( vel * k, acc * k * k, jrk * k * k * k );
    }

    private static double ResolveFraction( double frac, double? min, double? max, double fallback )
    {
        if( min is double lo && max is double hi && hi > lo )
            return lo + frac * ( hi - lo );
        return Math.Max( 0.1, fallback * frac );
    }

    private static double TriPosition( string state ) => state.ToLowerInvariant() switch
    {
        "min" => TRI_MIN_POS,
        "mid" => TRI_MID_POS,
        "max" => TRI_MAX_POS,
        _ => TRI_MIN_POS
    };

    private List<SimulatorKeyframe> BuildKeyframes( ProtocolScript script )
    {
        Dictionary<string, double> positions = _simulator.Snapshot().ToDictionary( a => a.Device, _ => 0.0, StringComparer.Ordinal );
        HashSet<string> homed = new( StringComparer.Ordinal );
        LedState led = DeviceState.Initial.Led;
        bool gripperClosed = false;
        bool lidHeld = false;
        bool stirrerActive = false;
        double stirrerVelocity = 0;
        HashSet<string> openValves = new( StringComparer.Ordinal );
        string? cleanSource = null;
        Dictionary<string, PumpState> pumps = new( StringComparer.Ordinal );
        HashSet<string> transientPumps = new( StringComparer.Ordinal );

        SimulatorKeyframe SnapshotNow() => new(
            new Dictionary<string, double>( positions, StringComparer.Ordinal ),
            new HashSet<string>( homed, StringComparer.Ordinal ),
            new DeviceState(
                led,
                gripperClosed,
                lidHeld,
                stirrerActive,
                stirrerVelocity,
                openValves.Order( StringComparer.Ordinal ).ToList(),
                cleanSource,
                new Dictionary<string, PumpState>( pumps, StringComparer.Ordinal ) ) );

        List<SimulatorKeyframe> keyframes = new( script.Steps.Count + 1 ) { SnapshotNow() };

        foreach( ProtocolStepGroup step in script.Steps )
        {
            HashSet<string> reactivated = new( StringComparer.Ordinal );
            foreach( ProtocolAction action in step.Actions )
            {
                if( action is PeristalticAction { Active: true } p )
                    reactivated.Add( p.Target );
            }

            foreach( string pump in transientPumps.Where( p => !reactivated.Contains( p ) ).ToList() )
            {
                PumpState existing = pumps.GetValueOrDefault( pump ) ?? new PumpState( false, 0 );
                pumps[pump] = existing with { Active = false, Dose = null };
                transientPumps.Remove( pump );
            }

            foreach( ProtocolAction action in step.Actions )
            {
                switch( action )
                {
                    case MoveAction move when _simulator.TryGetAxis( move.Device, out Axis axis ):
                    {
                        double next = move.Target
                            ?? ( move.RelativeDistance is double rel ? positions.GetValueOrDefault( move.Device ) + rel
                            : move.Limit == LimitTarget.Lower ? axis.Min
                            : move.Limit == LimitTarget.Upper ? axis.Max
                            : positions.GetValueOrDefault( move.Device ) );
                        positions[move.Device] = Math.Clamp( next, axis.Min, axis.Max );
                        break;
                    }

                    case HomeAction home when _simulator.TryGetAxis( home.Device, out Axis axis ) && axis.Homing is not null:
                        positions[home.Device] = 0.0;
                        homed.Add( home.Device );
                        break;

                    case TriActuatorAction tri when _simulator.TryGetAxis( tri.Device, out Axis axis ):
                        positions[tri.Device] = Math.Clamp( TriPosition( tri.State ), axis.Min, axis.Max );
                        break;

                    case TiltAction tilt when positions.ContainsKey( "plate-stage.hand-r" ):
                        positions["plate-stage.hand-r"] = tilt.Engage ? 1.0 : 0.0;
                        break;

                    case GripperAction gripper:
                        gripperClosed = gripper.Close;
                        if( gripper.Close )
                        {
                            if( positions.GetValueOrDefault( "delidder.head-z" ) >= LID_PICKUP_Z_THRESHOLD )
                                lidHeld = true;
                        }
                        else
                        {
                            lidHeld = false;
                        }

                        break;

                    case LedAction ledAct:
                        led = new LedState( ledAct.Color, ledAct.Rainbow );
                        break;

                    case PumpStateAction pumpAct:
                    {
                        PumpState existing = pumps.GetValueOrDefault( pumpAct.Target ) ?? new PumpState( false, 0 );
                        pumps[pumpAct.Target] = existing with { Active = pumpAct.Active };
                        break;
                    }

                    case PumpTargetAction pumpTgt:
                    {
                        PumpState existing = pumps.GetValueOrDefault( pumpTgt.Target ) ?? new PumpState( false, 0 );
                        pumps[pumpTgt.Target] = existing with { Target = pumpTgt.Value };
                        break;
                    }

                    case PeristalticAction peri:
                    {
                        PumpState existing = pumps.GetValueOrDefault( peri.Target ) ?? new PumpState( false, 0 );
                        pumps[peri.Target] = new PumpState( peri.Active, existing.Target, peri.Direction ?? existing.Direction, peri.Active ? peri.Dose ?? existing.Dose : null );
                        if( peri.IsTransient && peri.Active ) transientPumps.Add( peri.Target );
                        else transientPumps.Remove( peri.Target );
                        break;
                    }

                    case ValveAction valveAct:
                        foreach( string v in valveAct.Valves )
                        {
                            if( valveAct.Open ) openValves.Add( v );
                            else openValves.Remove( v );
                        }

                        break;

                    case CleanSourceAction cleanSrc:
                        cleanSource = cleanSrc.Source;
                        break;

                    case StirrerAction stirrer:
                        stirrerActive = stirrer.Activate;
                        stirrerVelocity = stirrer.Activate ? stirrer.Velocity ?? 250.0 : 0;
                        break;
                }
            }

            keyframes.Add( SnapshotNow() );
        }

        return keyframes;
    }

    private ProtocolStatus SnapshotUnsafe()
    {
        if( _script is null )
            return new ProtocolStatus( ProtocolPlaybackState.Idle, null, null, 0, 0, _speed, 0, 0, null, null );

        ProtocolStepGroup? activeStep = _stepIndex > 0
            ? _script.Steps[Math.Min( _stepIndex - 1, _script.Steps.Count - 1 )]
            : _script.Steps.Count > 0 ? _script.Steps[0] : null;

        return new ProtocolStatus(
            _state,
            _script.Name,
            _script.Labware,
            _elapsed.TotalMilliseconds,
            _script.Duration.TotalMilliseconds,
            _speed,
            _stepIndex,
            _script.Steps.Count,
            activeStep?.Task,
            activeStep?.Summary );
    }
}