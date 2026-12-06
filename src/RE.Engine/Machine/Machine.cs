using System.Text.Json.Serialization;

namespace RE.Engine.Machine;

public sealed record Machine( int Dispensers, IReadOnlyList<Part> Parts, [property: JsonIgnore] IReadOnlySet<string>? Unfitted = null )
{
    [JsonIgnore]
    public IReadOnlyList<Axis> Axes { get; } = Parts.Where( p => p.Axis is not null ).Select( p => p.Axis! ).ToList();

    [JsonIgnore]
    public IReadOnlySet<string> UnfittedDevices { get; } = Unfitted ?? new HashSet<string>();
}