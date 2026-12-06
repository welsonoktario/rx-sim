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

    [Test]
    public async Task UnfittedDevicesSucceedImmediatelyWithoutMoving()
    {
        const string json = """
      { "dispensers": 1, "parts": [
        { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
        { "id": "liquid-handler.dispenser-head-z1", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "liquid-handler.dispenser-head-z1", "type": "slide", "direction": [0, 0, -1], "min": 0, "max": 64, "velocity": 50,
                    "homing": { "velocity": 2, "acceleration": 12.5 } } },
        { "id": "liquid-handler.dispenser-head-z2", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "liquid-handler.dispenser-head-z2", "type": "slide", "direction": [0, 0, -1], "min": 0, "max": 64, "velocity": 50,
                    "homing": { "velocity": 2, "acceleration": 12.5 } } } ] }
      """;
        Simulator sim = new( MachineLoader.Load( json ), _time );

        sim.IsUnfitted( "liquid-handler.dispenser-head-z2" ).ShouldBeTrue();
        ( await sim.MoveAsync( "liquid-handler.dispenser-head-z2", 29, null, CommandSource.ReControl, CancellationToken.None ) ).Ok.ShouldBeTrue();
        ( await sim.HomeAsync( "liquid-handler.dispenser-head-z2", CommandSource.ReControl, CancellationToken.None ) ).Ok.ShouldBeTrue();
        sim.Stop( "liquid-handler.dispenser-head-z2", CommandSource.ReControl ).Ok.ShouldBeTrue();
    }

    [Test]
    public async Task NonHomingAxisRefusesHomeAndIsSkippedByHomeAll()
    {
        const string json = """
      { "dispensers": 1, "parts": [
        { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
        { "id": "tilt", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "plate-stage.hand-r", "type": "rotate", "direction": [0, 1, 0], "scale": 20, "min": 0, "max": 1, "velocity": 100 } },
        { "id": "slide", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "test.slide", "type": "slide", "direction": [0, 1, 0], "min": 0, "max": 100, "velocity": 50,
                    "homing": { "velocity": 25, "acceleration": 250 } } } ] }
      """;
        Simulator sim = new( MachineLoader.Load( json ), _time );

        MoveResult refusal = await sim.HomeAsync( "plate-stage.hand-r", CommandSource.Panel, CancellationToken.None );
        refusal.Ok.ShouldBeFalse();
        refusal.Error.ShouldNotBeNull();
        refusal.Error.ShouldContain( "homing not supported" );

        IReadOnlyList<Task<MoveResult>> tasks = sim.HomeAll( CommandSource.Panel );
        tasks.Count.ShouldBe( 1 );
        ( await tasks[0] ).Ok.ShouldBeTrue();
    }

    [Test]
    public void SpinAndDeviceStateAndKeyframeRestoreWorkAtomically()
    {
        const string json = """
      { "dispensers": 1, "parts": [
        { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
        { "id": "delidder", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "delidder.head-z", "type": "slide", "direction": [0, 0, -1], "min": -3, "max": 61.5, "velocity": 100, "acceleration": 250,
                    "homing": { "velocity": 8, "acceleration": 20 } } } ] }
      """;
        Simulator sim = new( MachineLoader.Load( json ), _time );
        SimulatorKeyframe initial = sim.CaptureKeyframe();

        _ = sim.MoveAsync( "delidder.head-z", 52.6, null, CommandSource.Replay, CancellationToken.None );
        _time.Advance( TimeSpan.FromSeconds( 5 ) );
        sim.Tick();

        sim.SetLed( "Lime", rainbow: false );
        sim.SetGripper( closed: true );
        sim.SetValves( ["Valve1", "CleanMainWaste"], open: true );
        sim.SetCleanSource( "Source1" );
        sim.SetPumpTarget( "Aspirator", 80 );
        sim.SetPumpState( "Aspirator", active: true );
        sim.Spin( Simulator.STIRRER_DEVICE, 250, active: true, CommandSource.Replay ).Ok.ShouldBeTrue();

        DeviceState active = sim.DeviceSnapshot();
        active.Led.ShouldBe( new LedState( "Lime", false ) );
        active.GripperClosed.ShouldBeTrue();
        active.LidHeld.ShouldBeTrue();
        active.StirrerActive.ShouldBeTrue();
        active.StirrerVelocity.ShouldBe( 250 );
        active.OpenValves.ShouldBe( ["CleanMainWaste", "Valve1"] );
        active.CleanSource.ShouldBe( "Source1" );
        active.Pumps["Aspirator"].Active.ShouldBeTrue();
        active.Pumps["Aspirator"].Target.ShouldBe( 80 );

        sim.RestoreKeyframe( initial, CommandSource.Replay );

        sim.GetPosition( "delidder.head-z" ).ShouldBe( 0 );
        DeviceState restored = sim.DeviceSnapshot();
        restored.Led.ShouldBe( DeviceState.Initial.Led );
        restored.GripperClosed.ShouldBeFalse();
        restored.LidHeld.ShouldBeFalse();
        restored.StirrerActive.ShouldBeFalse();
        restored.OpenValves.ShouldBeEmpty();
        restored.Pumps.ShouldBeEmpty();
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