using System.Text.Json.Serialization;

namespace RE.Engine.Protocol;

[JsonConverter( typeof( JsonStringEnumConverter ) )]
public enum ProtocolPlaybackState
{
    [JsonStringEnumMemberName( "idle" )]
    Idle,

    [JsonStringEnumMemberName( "paused" )]
    Paused,

    [JsonStringEnumMemberName( "playing" )]
    Playing,

    [JsonStringEnumMemberName( "completed" )]
    Completed
}

public sealed record ProtocolStatus(
    ProtocolPlaybackState State,
    string? Name,
    string? Labware,
    double ElapsedMs,
    double DurationMs,
    double Speed,
    int StepIndex,
    int TotalSteps,
    string? CurrentTask,
    string? CurrentSummary );