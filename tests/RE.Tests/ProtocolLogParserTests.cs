using RE.Engine.Protocol;

namespace RE.Tests;

public class ProtocolLogParserTests
{
    private const string EMBEDDED_SAMPLE_LOG = """
    2026-12-04 10:45:08.3527 +07 INFO  [.NET TP Worker] TicketingAgent | run BEGIN, ticket={"ProtocolName":"Embedded Sample"}
    2026-12-04 10:45:09.1600 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec BEGIN, name=Embedded Sample, labware=Test Microplate 96
    2026-12-04 10:45:09.1600 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN, task=Protocol Initialization, args="Init"
    2026-12-04 10:45:09.1700 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=LedSetColorSeq, arg={"Color":"Blue", "Fade":true, "Mode":"Sync", "Desc":"indicate initializing"}
    2026-12-04 10:45:09.1750 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=StirrerSeq, arg={"Activate":false, "Mode":"Sync", "Desc":"stop stirrer"}
    2026-12-04 10:45:09.1800 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=TriActuatorSeq, arg={"Target":"Aspirator", "State":"Mid", "Mode":"Async", "Id":"t1"}
    2026-12-04 10:45:09.1800 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=WaitAsynchronousItemsSeq, arg={"Ids":["t1"], "Mode":"Sync"}
    2026-12-04 10:45:09.5000 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=MotorHomeSeq, arg={"Target":"TroughProbeR", "Mode":"Sync", "Desc":"homing probe r"}
    2026-12-04 10:45:10.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN, task=Breakpoint, args="Breakpoint"
    2026-12-04 10:45:10.0000 +07 INFO  [.NET TP Worker] SubTask | sub-task RUN, desc=Breakpoint
    2026-12-04 10:45:10.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN, task=Asynchronously Conjoined, args={}
    2026-12-04 10:45:10.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN-PARALLEL, task=Lid Pickup, args="Lid"
    2026-12-04 10:45:10.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN-PARALLEL, task=Probe Inject, args="Probe"
    2026-12-04 10:45:10.0100 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=b1, type=GripperOpenSeq, arg={"Mode":"Sync", "Desc":"open gripper"}
    2026-12-04 10:45:10.0100 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=b2, type=MotorMoveAbsFracSeq, arg={"Target":"TroughProbeR", "Args":{"Pos":53.0, "VelFrac":0.2, "AccFrac":0.5}, "Mode":"Sync"}
    2026-12-04 10:45:11.0000 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=b1, type=GripperCloseSeq, arg={"Mode":"Sync", "Desc":"close gripper"}
    2026-12-04 10:45:12.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task COMPLETE, task=Asynchronously Conjoined
    2026-12-04 10:45:12.0000 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec-task RUN, task=Dispense, args={}
    2026-12-04 10:45:12.0000 +07 INFO  [.NET TP Worker] SubTask | sub-task RUN, desc=col=1
    2026-12-04 10:45:12.0100 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=MotorMoveAbsSeq, arg={"Target":"PlateStageX", "Args":{"Pos":19.0, "Vel":50.0}, "Mode":"Sync"}
    2026-12-04 10:45:12.0200 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=TiltActuatorSeq, arg={"Engage":true, "Mode":"Sync"}
    2026-12-04 10:45:12.5000 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=PeristalticDoseSeq, arg={"Target":"Dispenser1", "Args":{"Dose":13, "Direction":"Clockwise"}, "Mode":"Sync"}
    2026-12-04 10:45:13.0000 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=CleanValveSourceSetSeq, arg={"Source":"Source2", "Mode":"Sync"}
    2026-12-04 10:45:13.0100 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=CleanValveSetSeq, arg={"Valves":["Dsp1Clean"], "Mode":"Sync"}
    2026-12-04 10:45:13.0200 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=PumpStateSeq, arg={"Target":"CleanSource2", "Value":true, "Mode":"Sync"}
    2026-12-04 10:45:14.0000 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=c1, type=LedSetRainbowSeq, arg={"Mode":"Sync", "Desc":"indicate complete"}
    2026-12-04 10:45:14.1600 +07 INFO  [.NET TP Worker] ProtocolExecutor | exec END, name=Embedded Sample
    """;

    [Test]
    public void ParsesRealSampleProtocolLog()
    {
        string? path = FindSampleLogPath();
        if( path is null )
            Assert.Ignore( "External sample_protocol_sw.log not found." );

        string logText = File.ReadAllText( path );
        ProtocolScript script = ProtocolLogParser.Parse( logText );

        script.Name.ShouldBe( "Sample Protocol" );
        script.Labware.ShouldBe( "Greiner Microplate 1 Well Rectangular" );
        script.Duration.TotalSeconds.ShouldBe( 176.7338, 0.1 );

        script.Chapters.Count.ShouldBe( 15 );
        script.Chapters.Select( c => c.Name ).ShouldContain( "Lid Pickup + Probe Inject" );
        script.Chapters.Select( c => c.Name ).ShouldNotContain( "Breakpoint" );
        script.Chapters.Select( c => c.Name ).ShouldNotContain( "Asynchronously Conjoined" );

        for( int i = 0; i < script.Chapters.Count; i++ )
        {
            script.Chapters[i].Index.ShouldBe( i );
            script.Chapters[i].FirstStepIndex.ShouldBeGreaterThanOrEqualTo( 0 );
            script.Chapters[i].FirstStepIndex.ShouldBeLessThan( script.Steps.Count );
        }

        script.Steps.Count.ShouldBe( 109 );
        for( int i = 0; i < script.Steps.Count; i++ )
        {
            script.Steps[i].Index.ShouldBe( i );
            script.Steps[i].Actions.Count.ShouldBeGreaterThan( 0 );
            script.Steps[i].Summary.ShouldNotBeNullOrWhiteSpace();
        }

        List<ProtocolAction> allActions = script.Steps.SelectMany( s => s.Actions ).ToList();
        allActions.OfType<MoveAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<HomeAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<TriActuatorAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<TiltAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<GripperAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<LedAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<PumpStateAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<PumpTargetAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<PeristalticAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<ValveAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<CleanSourceAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<StirrerAction>().Count().ShouldBeGreaterThan( 0 );
        allActions.OfType<InfoAction>().Any( a => a.SeqType == "WaitAsynchronousItemsSeq" ).ShouldBeFalse();

        HashSet<string> moveDevices = allActions.OfType<MoveAction>().Select( m => m.Device ).ToHashSet();
        moveDevices.ShouldContain( "plate-stage.hand-x" );
        moveDevices.ShouldContain( "plate-stage.hand-y" );
        moveDevices.ShouldContain( "plate-stage.hand-r" );
        moveDevices.ShouldContain( "delidder.head-z" );
        moveDevices.ShouldContain( "liquid-handler.main-head-z" );
        moveDevices.ShouldContain( "trough-station.probe-z" );
        moveDevices.ShouldContain( "trough-station.probe-r" );

        HashSet<string> triDevices = allActions.OfType<TriActuatorAction>().Select( t => t.Device ).ToHashSet();
        triDevices.ShouldContain( "liquid-handler.aspirator-head-z" );
        triDevices.ShouldContain( "liquid-handler.dispenser-head-z1" );
        triDevices.ShouldContain( "liquid-handler.dispenser-head-z6" );
    }

    [Test]
    public void ParsesEmbeddedSampleLogWithGroupingAndParallelChapters()
    {
        ProtocolScript script = ProtocolLogParser.Parse( EMBEDDED_SAMPLE_LOG );

        script.Name.ShouldBe( "Embedded Sample" );
        script.Labware.ShouldBe( "Test Microplate 96" );
        script.Duration.TotalSeconds.ShouldBe( 5.0, 0.001 );

        script.Chapters.Select( c => c.Name ).ShouldBe(
            new[] { "Protocol Initialization", "Lid Pickup + Probe Inject", "Dispense" } );

        script.Steps.Count.ShouldBe( 8 );
        script.Steps[0].Actions.Count.ShouldBe( 3 );
        script.Steps[0].Actions[0].ShouldBe( new LedAction( "Blue", Rainbow: false ) );
        script.Steps[0].Actions[1].ShouldBe( new StirrerAction( false ) );
        script.Steps[0].Actions[2].ShouldBe( new TriActuatorAction( "liquid-handler.aspirator-head-z", "Mid" ) );

        script.Steps[1].Actions.Single().ShouldBe( new HomeAction( "trough-station.probe-r" ) );

        script.Steps[2].Task.ShouldBe( "Lid Pickup + Probe Inject" );
        script.Steps[2].Actions.Count.ShouldBe( 2 );
        script.Steps[2].Actions[0].ShouldBe( new GripperAction( false ) );
        script.Steps[2].Actions[1].ShouldBe(
            new MoveAction( "trough-station.probe-r", Target: 53.0, VelocityFraction: 0.2, AccelerationFraction: 0.5 ) );

        script.Steps[4].SubTask.ShouldBe( "col=1" );
        script.Steps[4].Actions[0].ShouldBe( new MoveAction( "plate-stage.hand-x", Target: 19.0, Velocity: 50.0 ) );
        script.Steps[4].Actions[1].ShouldBe( new TiltAction( true ) );

        script.Steps[5].Actions.Single().ShouldBe(
            new PeristalticAction( "Dispenser1", Active: true, Direction: "Clockwise", Dose: 13.0, IsTransient: true ) );

        script.Steps[6].Actions[0].ShouldBe( new CleanSourceAction( "Source2" ) );
        ValveAction valve = script.Steps[6].Actions[1].ShouldBeOfType<ValveAction>();
        valve.Open.ShouldBeTrue();
        valve.Valves.ShouldBe( new[] { "Dsp1Clean" } );
        script.Steps[6].Actions[2].ShouldBe( new PumpStateAction( "CleanSource2", Active: true ) );

        script.Steps[7].Actions.Single().ShouldBe( new LedAction( "Rainbow", Rainbow: true ) );
    }

    [Test]
    public void UsesFallbackNameWhenBeginLineIsMissing()
    {
        const string snippet = """
      2026-12-04 10:45:09.1700 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=GripperOpenSeq, arg={"Mode":"Sync"}
      """;

        ProtocolScript script = ProtocolLogParser.Parse( snippet, fallbackName: "Ad-Hoc Run" );

        script.Name.ShouldBe( "Ad-Hoc Run" );
        script.Steps.Count.ShouldBe( 1 );
    }

    [Test]
    public void ThrowsFormatExceptionOnEmptyOrMalformedInput()
    {
        Should.Throw<FormatException>( () => ProtocolLogParser.Parse( string.Empty ) );
        Should.Throw<FormatException>( () => ProtocolLogParser.Parse( "not a valid protocol log\njust random text" ) );

        const string brokenJsonLog = """
      2026-12-04 10:45:09.1700 +07 INFO  [.NET TP Worker] SequenceExecutor | exec ITEM, pid=a1, type=MotorMoveAbsSeq, arg={not valid json}
      """;
        Should.Throw<FormatException>( () => ProtocolLogParser.Parse( brokenJsonLog ) );
    }

    private static string? FindSampleLogPath()
    {
        DirectoryInfo? dir = new( AppContext.BaseDirectory );
        while( dir is not null )
        {
            string candidate = Path.Combine( dir.FullName, "Sample Protocol", "sample_protocol_sw.log" );
            if( File.Exists( candidate ) )
                return candidate;

            dir = dir.Parent;
        }

        return null;
    }
}