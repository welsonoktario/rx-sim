using System.Text.Json;

namespace RE.Engine.Machine;

public static class MachineLoader
{
    private const int MAX_DISPENSERS = 6;
    // re-control's defaults, from MotorUnitConvertersProvider.cs
    private const double DEFAULT_ACCELERATION = 1000;
    private const double DEFAULT_JERK = 65000;
    private const string DISPENSER_PREFIX = "liquid-handler.dispenser-head-z";

    private static readonly JsonSerializerOptions JsonOptions = new( JsonSerializerDefaults.Web );

    public static Machine Load( string json )
    {
        MachineFile file = JsonSerializer.Deserialize<MachineFile>( json, JsonOptions )!;
        CheckParents( file.Parts );
        (List<Part> kept, HashSet<string> unfitted) = DropMissingDispensers( file );
        return new Machine( file.Dispensers, kept.Select( FillSpeedDefaults ).ToList(), unfitted );
    }

    private static void CheckParents( IReadOnlyList<Part> parts )
    {
        HashSet<string> ids = parts.Select( p => p.Id ).ToHashSet();
        foreach( Part part in parts )
        {
            if( part.Parent is not null && !ids.Contains( part.Parent ) )
                throw new InvalidDataException( $"Part '{part.Id}' has parent '{part.Parent}', which does not exist." );
        }
    }

    // A speed missing from the file reads as 0
    private static Part FillSpeedDefaults( Part part )
    {
        if( part.Axis is null ) return part;

        Axis axis = part.Axis with
        {
            Acceleration = part.Axis.Acceleration == 0 ? DEFAULT_ACCELERATION : part.Axis.Acceleration,
            Jerk = part.Axis.Jerk == 0 ? DEFAULT_JERK : part.Axis.Jerk,
            Scale = part.Axis.Scale == 0 ? 1 : part.Axis.Scale
        };
        return part with { Axis = axis };
    }

    private static (List<Part> Kept, HashSet<string> Unfitted) DropMissingDispensers( MachineFile file )
    {
        HashSet<string> dropped = Enumerable.Range( file.Dispensers + 1, MAX_DISPENSERS - file.Dispensers )
                                            .Select( n => DISPENSER_PREFIX + n )
                                            .ToHashSet();

        // Parts are not guaranteed parent-first, so repeat until no child of a dropped part is left
        int before;
        do
        {
            before = dropped.Count;
            foreach( Part part in file.Parts.Where( p => p.Parent is not null && dropped.Contains( p.Parent ) ) )
                dropped.Add( part.Id );
        } while( dropped.Count != before );

        HashSet<string> unfitted = file.Parts
            .Where( p => dropped.Contains( p.Id ) && p.Axis is not null )
            .Select( p => p.Axis!.Device )
            .ToHashSet();

        return (file.Parts.Where( p => !dropped.Contains( p.Id ) ).ToList(), unfitted);
    }
}