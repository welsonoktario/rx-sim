namespace RE.Engine.Protocol;

public sealed record ProtocolScript(
    string Name,
    string Labware,
    TimeSpan Duration,
    IReadOnlyList<ProtocolChapter> Chapters,
    IReadOnlyList<ProtocolStepGroup> Steps );

public sealed record ProtocolChapter(
    int Index,
    string Name,
    TimeSpan Offset,
    int FirstStepIndex );

public sealed record ProtocolStepGroup(
    int Index,
    TimeSpan Offset,
    string Task,
    string? SubTask,
    string Summary,
    IReadOnlyList<ProtocolAction> Actions );

public enum LimitTarget
{
    Lower,
    Upper
}

public abstract record ProtocolAction;

public sealed record MoveAction(
    string Device,
    double? Target = null,
    double? RelativeDistance = null,
    LimitTarget? Limit = null,
    double? Velocity = null,
    double? Acceleration = null,
    double? Jerk = null,
    double? VelocityFraction = null,
    double? AccelerationFraction = null,
    double? JerkFraction = null ) : ProtocolAction;

public sealed record HomeAction( string Device ) : ProtocolAction;

public sealed record TriActuatorAction( string Device, string State ) : ProtocolAction;

public sealed record TiltAction( bool Engage ) : ProtocolAction;

public sealed record GripperAction( bool Close ) : ProtocolAction;

public sealed record LedAction( string Color, bool Rainbow ) : ProtocolAction;

public sealed record PumpStateAction( string Target, bool Active ) : ProtocolAction;

public sealed record PumpTargetAction( string Target, double Value ) : ProtocolAction;

public sealed record PeristalticAction(
    string Target,
    bool Active,
    string? Direction = null,
    double? Dose = null,
    bool IsTransient = false ) : ProtocolAction;

public sealed record ValveAction( IReadOnlyList<string> Valves, bool Open ) : ProtocolAction;

public sealed record CleanSourceAction( string Source ) : ProtocolAction;

public sealed record StirrerAction( bool Activate, double? Velocity = null ) : ProtocolAction;

public sealed record InfoAction( string SeqType, string Detail ) : ProtocolAction;