using Microsoft.Extensions.Time.Testing;
using RE.Engine;
using RE.Engine.Machine;
using RE.Engine.Protocol;

namespace RE.Tests;

public class ProtocolPlayerTests
{
    private FakeTimeProvider _time = null!;
    private Simulator _simulator = null!;
    private ProtocolPlayer _player = null!;
    private ProtocolScript _sampleScript = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _simulator = new Simulator( MachineLoader.Load( ReadCuscusJson() ), _time );
        _player = new ProtocolPlayer( _simulator, _time );
        _sampleScript = ProtocolLogParser.Parse( ReadSampleLog() );
    }

    [Test]
    public void FullSampleProtocolPlaysFromStartToCompletion()
    {
        _player.Load( _sampleScript );
        _player.Snapshot().State.ShouldBe( ProtocolPlaybackState.Paused );

        _player.Play();
        _player.Snapshot().State.ShouldBe( ProtocolPlaybackState.Playing );

        bool sawBlue = false;
        bool sawLime = false;
        bool sawLidHeld = false;
        bool sawProbeInTrough = false;
        bool sawPlateRockUpper = false;

        // Advance in 50ms increments across ~180s
        for( int i = 0; i < 3650; i++ )
        {
            Advance( 0.05 );
            DeviceState dev = _simulator.DeviceSnapshot();
            if( dev.Led.Color == "Blue" ) sawBlue = true;
            if( dev.Led.Color == "Lime" ) sawLime = true;
            if( dev.LidHeld ) sawLidHeld = true;
            if( ( _simulator.GetPosition( "trough-station.probe-r" ) ?? 0 ) > 50 &&
                ( _simulator.GetPosition( "trough-station.probe-z" ) ?? 0 ) > 50 )
                sawProbeInTrough = true;
            if( ( _simulator.GetPosition( "plate-stage.hand-y" ) ?? 0 ) > 265 )
                sawPlateRockUpper = true;

            if( _player.Snapshot().State == ProtocolPlaybackState.Completed )
                break;
        }

        ProtocolStatus finalStatus = _player.Snapshot();
        finalStatus.State.ShouldBe( ProtocolPlaybackState.Completed );
        finalStatus.StepIndex.ShouldBe( _sampleScript.Steps.Count );

        sawBlue.ShouldBeTrue();
        sawLime.ShouldBeTrue();
        sawLidHeld.ShouldBeTrue();
        sawProbeInTrough.ShouldBeTrue();
        sawPlateRockUpper.ShouldBeTrue();

        DeviceState endDev = _simulator.DeviceSnapshot();
        endDev.LidHeld.ShouldBeFalse();
        endDev.Led.Rainbow.ShouldBeTrue();
    }

    [Test]
    public void StepNextAndStepBackNavigateCleanlyWithExactKeyframes()
    {
        _player.Load( _sampleScript );

        // Jump straight to the step right before Lid Pickup closes gripper
        int lidPickupStep = _sampleScript.Steps
            .First( s => s.Actions.OfType<GripperAction>().Any( g => g.Close ) )
            .Index;

        _player.SeekToStep( lidPickupStep );
        _simulator.DeviceSnapshot().LidHeld.ShouldBeFalse();

        // StepNext executes the lid-pickup gripper close step
        _player.StepNext();
        _player.Snapshot().StepIndex.ShouldBe( lidPickupStep + 1 );
        _simulator.DeviceSnapshot().LidHeld.ShouldBeTrue();

        // StepBack restores the exact keyframe before lid pickup
        _player.StepBack();
        _player.Snapshot().StepIndex.ShouldBe( lidPickupStep );
        _simulator.DeviceSnapshot().LidHeld.ShouldBeFalse();
    }

    [Test]
    public void SeekToTimeJumpsForwardAndBackwardCleanly()
    {
        _player.Load( _sampleScript );

        // Seek to ~40s (during Plate Rocking / Media Exchange, lid is held, probe is in trough)
        _player.SeekToTime( TimeSpan.FromSeconds( 40 ) );
        _simulator.DeviceSnapshot().LidHeld.ShouldBeTrue();
        ( _simulator.GetPosition( "trough-station.probe-r" ) ?? 0 ).ShouldBeGreaterThan( 45 );

        // Seek back to 0s
        _player.SeekToTime( TimeSpan.Zero );
        _player.Snapshot().StepIndex.ShouldBe( 0 );
        _simulator.DeviceSnapshot().LidHeld.ShouldBeFalse();
        _simulator.GetPosition( "trough-station.probe-r" ).ShouldBe( 0 );
    }

    [Test]
    public void DoubleSpeedHalvesPlaybackTime()
    {
        _player.Load( _sampleScript );
        _player.SetSpeed( 2.0 );
        _player.Play();

        // At 2x speed, ~176.7s protocol finishes in ~88.5s simulated wall time
        for( int i = 0; i < 1800; i++ )
            Advance( 0.05 );

        _player.Snapshot().State.ShouldBe( ProtocolPlaybackState.Completed );
    }

    [Test]
    public void PauseStopAndYieldToExternalControlWork()
    {
        _player.Load( _sampleScript );
        _player.Play();
        Advance( 2.0 );
        double elapsedBeforePause = _player.Snapshot().ElapsedMs;

        _player.Pause();
        _player.Snapshot().State.ShouldBe( ProtocolPlaybackState.Paused );
        Advance( 5.0 );
        _player.Snapshot().ElapsedMs.ShouldBe( elapsedBeforePause );

        _player.Play();
        _player.YieldToExternalControl();
        _player.Snapshot().State.ShouldBe( ProtocolPlaybackState.Paused );

        _player.Stop();
        _player.Snapshot().ElapsedMs.ShouldBe( 0 );
        _player.Snapshot().StepIndex.ShouldBe( 0 );
    }

    private void Advance( double seconds )
    {
        _time.Advance( TimeSpan.FromSeconds( seconds ) );
        _player.Tick();
        _simulator.Tick();
    }

    private static string ReadCuscusJson()
    {
        DirectoryInfo? dir = new( AppContext.BaseDirectory );
        while( dir is not null && !File.Exists( Path.Combine( dir.FullName, "machine", "cuscus.json" ) ) )
            dir = dir.Parent;
        return File.ReadAllText( Path.Combine( dir!.FullName, "machine", "cuscus.json" ) );
    }

    private static string ReadSampleLog()
    {
        const string path = "/Users/welson/Documents/Work/Sample Protocol/sample_protocol_sw.log";
        return File.ReadAllText( path );
    }
}