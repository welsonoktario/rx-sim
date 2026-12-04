using System.Text.Json.Serialization;

namespace RE.Engine;

[JsonConverter( typeof( JsonStringEnumConverter ) )]
public enum CommandSource
{
  [JsonStringEnumMemberName( "panel" )]
  Panel,

  [JsonStringEnumMemberName( "re-control" )]
  ReControl
}

public readonly record struct MoveResult( bool Ok, string? Error = null );

// A null value means "use the fallback value of the axis from the machine file"
public readonly record struct MoveSpeed( double? Velocity = null, double? Acceleration = null, double? Jerk = null );

public sealed record AxisState( string Device, double Position, bool Moving, bool Homing, bool Homed, CommandSource? LastFrom );
