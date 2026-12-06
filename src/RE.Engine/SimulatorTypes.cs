using System.Text.Json.Serialization;

namespace RE.Engine;

[JsonConverter( typeof( JsonStringEnumConverter ) )]
public enum CommandSource
{
    [JsonStringEnumMemberName( "panel" )]
    Panel,

    [JsonStringEnumMemberName( "re-control" )]
    ReControl,

    [JsonStringEnumMemberName( "replay" )]
    Replay
}

public readonly record struct MoveResult( bool Ok, string? Error = null );

// A null value means "use the fallback value of the axis from the machine file"
public readonly record struct MoveSpeed( double? Velocity = null, double? Acceleration = null, double? Jerk = null );

public sealed record AxisState( string Device, double Position, bool Moving, bool Homing, bool Homed, CommandSource? LastFrom );

public sealed record LedState( string Color, bool Rainbow );

public sealed record PumpState( bool Active, double Target, string? Direction = null, double? Dose = null );

public sealed record DeviceState(
    LedState Led,
    bool GripperClosed,
    bool LidHeld,
    bool StirrerActive,
    double StirrerVelocity,
    IReadOnlyList<string> OpenValves,
    string? CleanSource,
    IReadOnlyDictionary<string, PumpState> Pumps )
{
    public static DeviceState Initial { get; } = new(
        new LedState( "Off", Rainbow: false ),
        GripperClosed: false,
        LidHeld: false,
        StirrerActive: false,
        StirrerVelocity: 0,
        OpenValves: [],
        CleanSource: null,
        Pumps: new Dictionary<string, PumpState>() );
}

public sealed record SimulatorKeyframe(
    IReadOnlyDictionary<string, double> Positions,
    IReadOnlySet<string> HomedDevices,
    DeviceState Devices );