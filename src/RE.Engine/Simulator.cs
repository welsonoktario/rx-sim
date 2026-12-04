using RE.Engine.Machine;
using RE.Engine.Motion;

namespace RE.Engine;

public sealed class Simulator
{
  private const double SAME_POSITION_TOLERANCE = 1e-9;

  private readonly TimeProvider _time;
  private readonly SCurveCalculatorGenerator _planner = new();
  private readonly Dictionary<string, AxisRuntime> _axes;

  // ponytail: one lock for all axes; fine for 11 motors
  private readonly Lock _lock = new();

  public Simulator( Machine.Machine machine, TimeProvider time )
  {
    _time = time;
    _axes = machine.Axes.ToDictionary( a => a.Device, a => new AxisRuntime( a ) );
  }

  public Task<MoveResult> MoveAsync( string device, double position, MoveSpeed? speed, CommandSource from, CancellationToken token )
  {
    lock( _lock )
    {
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
      if( !_axes.TryGetValue( device, out AxisRuntime? axis ) ) return Refused( UnknownDevice( device ) );
      return HomeAxis( axis, from, token );
    }
  }

  public IReadOnlyList<Task<MoveResult>> HomeAll( CommandSource from )
  {
    lock( _lock )
    {
      return _axes.Values.Select( axis => HomeAxis( axis, from, CancellationToken.None ) ).ToList();
    }
  }

  public MoveResult Stop( string device, CommandSource from )
  {
    lock( _lock )
    {
      if( !_axes.TryGetValue( device, out AxisRuntime? axis ) ) return new MoveResult( false, UnknownDevice( device ) );
      axis.LastFrom = from;
      StopAxis( axis, new MoveResult( false, "stopped" ) );
      return new MoveResult( true );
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

  private static Task<MoveResult> Refused( string error ) => Task.FromResult( new MoveResult( false, error ) );

  private static string UnknownDevice( string device ) => $"unknown device '{device}'";

  private Task<MoveResult> HomeAxis( AxisRuntime axis, CommandSource from, CancellationToken token )
  {
    Homing homing = axis.Definition.Homing;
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
}
