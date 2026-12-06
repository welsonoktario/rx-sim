using System.Text.Json;
using RE.Engine.Protocol;

namespace RE.Tests;

public class ProtocolTimelineLoaderTests
{
    private const string SAMPLE_TIMELINE_JSON = """
    {
      "name": "Timeline Sample",
      "labware": "Corning 96 Well",
      "durationMs": 6500,
      "chapters": [
        { "name": "Init", "offsetMs": 0 },
        { "name": "Breakpoint", "offsetMs": 1000 },
        { "name": "Asynchronously Conjoined", "offsetMs": 1000 },
        { "name": "Lid Pickup", "offsetMs": 1000 },
        { "name": "Probe Inject", "offsetMs": 1000 },
        { "name": "Clean & Finish", "offsetMs": 4000 }
      ],
      "items": [
        {
          "offsetMs": 0,
          "durationMs": 50,
          "task": "Init",
          "subTask": null,
          "type": "LedSetColorSeq",
          "arg": { "color": "Lime" },
          "desc": "set status led"
        },
        {
          "offsetMs": 20,
          "durationMs": 100,
          "task": "Init",
          "subTask": null,
          "type": "MotorMoveAbsSeq",
          "arg": { "target": "PlateStageX", "args": { "pos": 15.5, "vel": 100, "acc": 500, "jrk": 2000 } },
          "desc": null
        },
        {
          "offsetMs": 30,
          "durationMs": 0,
          "task": "Init",
          "subTask": null,
          "type": "WaitAsynchronousItemsSeq",
          "arg": { "ids": ["m1"] },
          "desc": "wait"
        },
        {
          "offsetMs": 500,
          "durationMs": 100,
          "task": "Init",
          "subTask": null,
          "type": "MotorMoveAbsFracSeq",
          "arg": { "Target": "TroughProbeR", "Args": { "Pos": 3.7, "VelFrac": 0.2, "AccFrac": 0.5, "JrkFrac": 0.8 } },
          "desc": "move probe r"
        },
        {
          "offsetMs": 1000,
          "durationMs": 100,
          "task": "Lid Pickup",
          "subTask": "pickup",
          "type": "GripperOpenSeq",
          "arg": {},
          "desc": "open gripper"
        },
        {
          "offsetMs": 1020,
          "durationMs": 100,
          "task": "Lid Pickup",
          "subTask": "pickup",
          "type": "MotorMoveLimitUpSeq",
          "arg": { "target": "PlateStageY", "args": { "vel": 300 } },
          "desc": null
        },
        {
          "offsetMs": 1500,
          "durationMs": 100,
          "task": "Lid Pickup",
          "subTask": "pickup",
          "type": "GripperCloseSeq",
          "arg": {},
          "desc": "close gripper"
        },
        {
          "offsetMs": 2000,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "TriActuatorSeq",
          "arg": { "target": "Dispenser2", "state": "Max" },
          "desc": null
        },
        {
          "offsetMs": 2010,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "TiltActuatorSeq",
          "arg": { "engage": true },
          "desc": null
        },
        {
          "offsetMs": 2020,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "MotorMoveRelSeq",
          "arg": { "target": "LiquidHandlerZ", "args": { "distance": -5.0, "vel": 10 } },
          "desc": null
        },
        {
          "offsetMs": 2500,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "MotorMoveRelFracSeq",
          "arg": { "target": "LiquidHandlerZ", "args": { "distance": 5.0, "velFrac": 0.05 } },
          "desc": null
        },
        {
          "offsetMs": 3000,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "PeristalticDoseSeq",
          "arg": { "target": "Dispenser2", "args": { "dose": 25, "direction": "Clockwise" } },
          "desc": "dose dispenser 2"
        },
        {
          "offsetMs": 3010,
          "durationMs": 100,
          "task": "Dispense",
          "subTask": "col-1",
          "type": "StirrerSeq",
          "arg": { "activate": true, "vel": 400 },
          "desc": "start stirrer"
        },
        {
          "offsetMs": 4000,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "CleanValveSourceSetSeq",
          "arg": { "source": "Source1" },
          "desc": null
        },
        {
          "offsetMs": 4010,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "ValveSetSeq",
          "arg": { "valves": ["CleanMainWaste"] },
          "desc": null
        },
        {
          "offsetMs": 4020,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "PumpTargetSeq",
          "arg": { "target": "CleanWaste", "value": 80 },
          "desc": null
        },
        {
          "offsetMs": 4030,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "PumpStateSeq",
          "arg": { "target": "CleanWaste", "value": true },
          "desc": null
        },
        {
          "offsetMs": 5000,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "ValveClearSeq",
          "arg": { "valves": ["CleanMainWaste"] },
          "desc": null
        },
        {
          "offsetMs": 5010,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "MotorMoveLimitLowSeq",
          "arg": { "target": "DelidderZ", "args": {} },
          "desc": null
        },
        {
          "offsetMs": 5020,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "MotorHomeSeq",
          "arg": { "target": "TroughProbeR" },
          "desc": null
        },
        {
          "offsetMs": 6000,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "PeristalticSeq",
          "arg": { "target": "Dispenser1", "args": { "activate": false, "direction": "Clockwise" } },
          "desc": null
        },
        {
          "offsetMs": 6010,
          "durationMs": 100,
          "task": "Clean & Finish",
          "subTask": null,
          "type": "LedSetRainbowSeq",
          "arg": {},
          "desc": "done"
        }
      ]
    }
    """;

    [Test]
    public void LoadsJsonTimelineWithAllActionTypesChaptersAndGrouping()
    {
        ProtocolScript script = ProtocolTimelineLoader.LoadJson( SAMPLE_TIMELINE_JSON );

        script.Name.ShouldBe( "Timeline Sample" );
        script.Labware.ShouldBe( "Corning 96 Well" );
        script.Duration.ShouldBe( TimeSpan.FromMilliseconds( 6500 ) );

        script.Chapters.Select( c => c.Name ).ShouldBe(
            new[] { "Init", "Lid Pickup + Probe Inject", "Clean & Finish" } );
        script.Chapters[0].FirstStepIndex.ShouldBe( 0 );
        script.Chapters[1].FirstStepIndex.ShouldBe( 2 );
        script.Chapters[2].FirstStepIndex.ShouldBe( 7 );

        script.Steps.Count.ShouldBe( 10 );

        // Step 0: Led + MotorMoveAbs grouped (WaitAsynchronousItemsSeq skipped)
        script.Steps[0].Actions.Count.ShouldBe( 2 );
        script.Steps[0].Actions[0].ShouldBe( new LedAction( "Lime", Rainbow: false ) );
        script.Steps[0].Actions[1].ShouldBe(
            new MoveAction( "plate-stage.hand-x", Target: 15.5, Velocity: 100, Acceleration: 500, Jerk: 2000 ) );

        // Step 1: MotorMoveAbsFrac
        script.Steps[1].Actions.Single().ShouldBe(
            new MoveAction( "trough-station.probe-r", Target: 3.7, VelocityFraction: 0.2, AccelerationFraction: 0.5, JerkFraction: 0.8 ) );

        // Step 2: GripperOpen + MotorMoveLimitUp
        script.Steps[2].Actions[0].ShouldBe( new GripperAction( false ) );
        script.Steps[2].Actions[1].ShouldBe(
            new MoveAction( "plate-stage.hand-y", Limit: LimitTarget.Upper, Velocity: 300 ) );

        // Step 3: GripperClose
        script.Steps[3].Actions.Single().ShouldBe( new GripperAction( true ) );

        // Step 4: TriActuator + Tilt + MotorMoveRel
        script.Steps[4].SubTask.ShouldBe( "col-1" );
        script.Steps[4].Actions[0].ShouldBe( new TriActuatorAction( "liquid-handler.dispenser-head-z2", "Max" ) );
        script.Steps[4].Actions[1].ShouldBe( new TiltAction( true ) );
        script.Steps[4].Actions[2].ShouldBe(
            new MoveAction( "liquid-handler.main-head-z", RelativeDistance: -5.0, Velocity: 10 ) );

        // Step 5: MotorMoveRelFrac
        script.Steps[5].Actions.Single().ShouldBe(
            new MoveAction( "liquid-handler.main-head-z", RelativeDistance: 5.0, VelocityFraction: 0.05 ) );

        // Step 6: PeristalticDose + Stirrer
        script.Steps[6].Actions[0].ShouldBe(
            new PeristalticAction( "Dispenser2", Active: true, Direction: "Clockwise", Dose: 25, IsTransient: true ) );
        script.Steps[6].Actions[1].ShouldBe( new StirrerAction( true, 400 ) );

        // Step 7: CleanSource + ValveSet + PumpTarget + PumpState
        script.Steps[7].Actions[0].ShouldBe( new CleanSourceAction( "Source1" ) );
        ValveAction openValve = script.Steps[7].Actions[1].ShouldBeOfType<ValveAction>();
        openValve.Open.ShouldBeTrue();
        openValve.Valves.ShouldBe( new[] { "CleanMainWaste" } );
        script.Steps[7].Actions[2].ShouldBe( new PumpTargetAction( "CleanWaste", 80 ) );
        script.Steps[7].Actions[3].ShouldBe( new PumpStateAction( "CleanWaste", Active: true ) );

        // Step 8: ValveClear + MotorMoveLimitLow + MotorHome
        ValveAction closeValve = script.Steps[8].Actions[0].ShouldBeOfType<ValveAction>();
        closeValve.Open.ShouldBeFalse();
        closeValve.Valves.ShouldBe( new[] { "CleanMainWaste" } );
        script.Steps[8].Actions[1].ShouldBe( new MoveAction( "delidder.head-z", Limit: LimitTarget.Lower ) );
        script.Steps[8].Actions[2].ShouldBe( new HomeAction( "trough-station.probe-r" ) );

        // Step 9: PeristalticSeq + LedRainbow
        script.Steps[9].Actions[0].ShouldBe(
            new PeristalticAction( "Dispenser1", Active: false, Direction: "Clockwise", IsTransient: false ) );
        script.Steps[9].Actions[1].ShouldBe( new LedAction( "Rainbow", Rainbow: true ) );
    }

    [Test]
    public void LoadDtoMatchesLoadJson()
    {
        using JsonDocument argDoc = JsonDocument.Parse( """{"Target":"Aspirator","State":"Mid"}""" );
        ProtocolTimelineDto dto = new(
            Name: "Direct DTO",
            Labware: "Plate",
            DurationMs: 250,
            Chapters: new[] { new ProtocolTimelineChapterDto( "Start", 0 ) },
            Items: new[]
            {
            new ProtocolTimelineItemDto( 0, 100, "Start", null, "TriActuatorSeq", argDoc.RootElement.Clone(), "retract aspirator" )
            } );

        ProtocolScript script = ProtocolTimelineLoader.Load( dto );

        script.Name.ShouldBe( "Direct DTO" );
        script.Chapters.Count.ShouldBe( 1 );
        script.Steps.Count.ShouldBe( 1 );
        script.Steps[0].Actions.Single().ShouldBe( new TriActuatorAction( "liquid-handler.aspirator-head-z", "Mid" ) );
        script.Steps[0].Summary.ShouldBe( "retract aspirator" );
    }

    [Test]
    public void ThrowsFormatExceptionOnInvalidOrEmptyInput()
    {
        Should.Throw<FormatException>( () => ProtocolTimelineLoader.LoadJson( string.Empty ) );
        Should.Throw<FormatException>( () => ProtocolTimelineLoader.LoadJson( "{not json" ) );
        Should.Throw<FormatException>( () => ProtocolTimelineLoader.LoadJson( """{"name":"Empty","labware":"","durationMs":0,"chapters":[],"items":[]}""" ) );
        Should.Throw<FormatException>( () => ProtocolTimelineLoader.LoadJson(
            """{"name":"WaitOnly","labware":"","durationMs":0,"chapters":[],"items":[{"offsetMs":0,"durationMs":0,"task":"T","subTask":null,"type":"WaitAsynchronousItemsSeq","arg":{},"desc":null}]}""" ) );

        ProtocolTimelineDto emptyDto = new( "Empty", "", 0, Array.Empty<ProtocolTimelineChapterDto>(), Array.Empty<ProtocolTimelineItemDto>() );
        Should.Throw<FormatException>( () => ProtocolTimelineLoader.Load( emptyDto ) );
    }
}