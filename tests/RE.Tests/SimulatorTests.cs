using Microsoft.Extensions.Time.Testing;
using RE.Engine;
using RE.Engine.Machine;

namespace RE.Tests;

public class SimulatorTests
{
  private const string SLIDE = "test.slide";
  private const string OTHER = "test.other";

  // test.slide uses the plate-rocking speeds from the sample log
  private const string MACHINE_JSON = """
    { "dispensers": 1, "parts": [
      { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
      { "id": "slide", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
        "axis": { "device": "test.slide", "type": "slide", "direction": [0, 1, 0], "min": -1, "max": 270,
                  "velocity": 300, "acceleration": 550, "jerk": 2000,
                  "homing": { "velocity": 100, "acceleration": 1000 } } },
      { "id": "other", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
        "axis": { "device": "test.other", "type": "slide", "direction": [0, 1, 0], "min": 0, "max": 50,
                  "velocity": 50, "acceleration": 500, "jerk": 5000,
                  "homing": { "velocity": 25, "acceleration": 250 } } } ] }
    """;

  private FakeTimeProvider _time = null!;
  private Simulator _simulator = null!;

  [SetUp]
  public void SetUp()
  {
    _time = new FakeTimeProvider();
    _simulator = new Simulator( MachineLoader.Load( MACHINE_JSON ), _time );
  }

  [Test]
  public void NewAxisStartsAtZeroAndNotHomed()
  {
    AxisState state = StateOf( SLIDE );

    state.Position.ShouldBe( 0 );
    state.Moving.ShouldBeFalse();
    state.Homed.ShouldBeFalse();
  }

  [Test]
  public async Task MoveTakesAsLongAsInTheSampleLog()
  {
    Task<MoveResult> toStart = Move( SLIDE, -1 );
    Advance( 1 );
    ( await toStart ).Ok.ShouldBeTrue();

    Task<MoveResult> toEnd = Move( SLIDE, 270 );
    Advance( 1.6 );
    toEnd.IsCompleted.ShouldBeFalse();
    StateOf( SLIDE ).Moving.ShouldBeTrue();
    StateOf( SLIDE ).Position.ShouldBeInRange( -1, 270 );

    Advance( 0.35 );
    ( await toEnd ).Ok.ShouldBeTrue();
    StateOf( SLIDE ).Position.ShouldBe( 270 );
    StateOf( SLIDE ).Moving.ShouldBeFalse();
  }

  [Test]
  public async Task OutOfRangeIsRefused()
  {
    Task<MoveResult> pending = Move( SLIDE, 300 );

    pending.IsCompleted.ShouldBeTrue();
    ( await pending ).ShouldBe( new MoveResult( false, "position out of range" ) );
    StateOf( SLIDE ).Position.ShouldBe( 0 );
  }

  [Test]
  public async Task UnknownDeviceIsRefused()
  {
    Task<MoveResult> pending = Move( "no.such.motor", 5 );

    pending.IsCompleted.ShouldBeTrue();
    MoveResult result = await pending;
    result.Ok.ShouldBeFalse();
    result.Error.ShouldNotBeNull();
    result.Error.ShouldContain( "no.such.motor" );
  }

  [Test]
  public void GivenSpeedIsUsed()
  {
    Task<MoveResult> pending = Move( SLIDE, 270, new MoveSpeed( Velocity: 30 ) );

    Advance( 5 );

    pending.IsCompleted.ShouldBeFalse();
    StateOf( SLIDE ).Moving.ShouldBeTrue();
  }

  [Test]
  public async Task SecondMoveReplacesTheFirst()
  {
    Task<MoveResult> first = Move( SLIDE, 100 );
    Advance( 0.2 );

    Task<MoveResult> second = Move( SLIDE, 50 );

    first.IsCompleted.ShouldBeTrue();
    ( await first ).Ok.ShouldBeTrue();
    Advance( 5 );
    ( await second ).Ok.ShouldBeTrue();
    StateOf( SLIDE ).Position.ShouldBe( 50 );
  }

  [Test]
  public async Task StopHaltsTheAxisWhereItIs()
  {
    Task<MoveResult> pending = Move( SLIDE, 270 );
    Advance( 0.5 );

    _simulator.Stop( SLIDE, CommandSource.Panel );

    pending.IsCompleted.ShouldBeTrue();
    ( await pending ).ShouldBe( new MoveResult( false, "stopped" ) );
    double stoppedAt = StateOf( SLIDE ).Position;
    stoppedAt.ShouldBeInRange( 0.001, 269.999 );
    Advance( 5 );
    StateOf( SLIDE ).Position.ShouldBe( stoppedAt );
    StateOf( SLIDE ).Moving.ShouldBeFalse();
  }

  [Test]
  public async Task CancelledTokenStopsTheAxis()
  {
    using CancellationTokenSource cancel = new();
    Task<MoveResult> pending = Move( SLIDE, 270, token: cancel.Token );
    Advance( 0.5 );

    await cancel.CancelAsync();

    pending.IsCompleted.ShouldBeTrue();
    ( await pending ).Ok.ShouldBeFalse();
    StateOf( SLIDE ).Moving.ShouldBeFalse();
    double stoppedAt = StateOf( SLIDE ).Position;
    stoppedAt.ShouldBeInRange( 0.001, 269.999 );
    Advance( 5 );
    StateOf( SLIDE ).Position.ShouldBe( stoppedAt );
  }

  [Test]
  public async Task HomeEndsAtZeroAndHomed()
  {
    _ = Move( SLIDE, 100 );
    Advance( 5 );

    Task<MoveResult> homing = _simulator.HomeAsync( SLIDE, CommandSource.Panel, CancellationToken.None );
    Advance( 0.2 );
    StateOf( SLIDE ).Homing.ShouldBeTrue();

    Advance( 5 );
    ( await homing ).Ok.ShouldBeTrue();
    AxisState state = StateOf( SLIDE );
    state.Position.ShouldBe( 0 );
    state.Homed.ShouldBeTrue();
    state.Homing.ShouldBeFalse();
  }

  [Test]
  public async Task MoveWhileHomingIsRefused()
  {
    _ = Move( SLIDE, 100 );
    Advance( 5 );
    _ = _simulator.HomeAsync( SLIDE, CommandSource.Panel, CancellationToken.None );

    Task<MoveResult> pending = Move( SLIDE, 50 );

    pending.IsCompleted.ShouldBeTrue();
    ( await pending ).Ok.ShouldBeFalse();
    StateOf( SLIDE ).Homing.ShouldBeTrue();
  }

  [Test]
  public async Task HomeAllHomesEveryAxis()
  {
    IReadOnlyList<Task<MoveResult>> homing = _simulator.HomeAll( CommandSource.Panel );
    Advance( 5 );

    foreach( Task<MoveResult> pending in homing )
      ( await pending ).Ok.ShouldBeTrue();
    foreach( string device in new[] { SLIDE, OTHER } )
    {
      StateOf( device ).Position.ShouldBe( 0 );
      StateOf( device ).Homed.ShouldBeTrue();
    }
  }

  [Test]
  public void LastCommandSourceIsRemembered()
  {
    _simulator.MoveAsync( SLIDE, 100, null, CommandSource.ReControl, CancellationToken.None );

    StateOf( SLIDE ).LastFrom.ShouldBe( CommandSource.ReControl );
  }

  private Task<MoveResult> Move( string device, double position, MoveSpeed? speed = null, CancellationToken token = default )
  {
    return _simulator.MoveAsync( device, position, speed, CommandSource.Panel, token );
  }

  private AxisState StateOf( string device ) => _simulator.Snapshot().Single( s => s.Device == device );

  private void Advance( double seconds )
  {
    _time.Advance( TimeSpan.FromSeconds( seconds ) );
    _simulator.Tick();
  }
}
