using System.Text.Json.Serialization;

namespace RE.Engine.Machine;

public sealed record Machine( int Dispensers, IReadOnlyList<Part> Parts )
{
  [JsonIgnore]
  public IReadOnlyList<Axis> Axes { get; } = Parts.Where( p => p.Axis is not null ).Select( p => p.Axis! ).ToList();
}
