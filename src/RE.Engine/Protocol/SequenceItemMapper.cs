using System.Globalization;
using System.Text.Json;

namespace RE.Engine.Protocol;

internal static class SequenceItemMapper
{
    private const double GROUP_WINDOW_MS = 50.0;

    private static readonly TimeSpan GroupWindow = TimeSpan.FromMilliseconds( GROUP_WINDOW_MS );

    private static readonly Dictionary<string, string> DeviceMap = new( StringComparer.OrdinalIgnoreCase )
    {
        ["PlateStageX"] = "plate-stage.hand-x",
        ["PlateStageY"] = "plate-stage.hand-y",
        ["PlateStageTilt"] = "plate-stage.hand-r",
        ["DelidderZ"] = "delidder.head-z",
        ["LiquidHandlerZ"] = "liquid-handler.main-head-z",
        ["TroughProbeZ"] = "trough-station.probe-z",
        ["TroughProbeR"] = "trough-station.probe-r",
        ["Aspirator"] = "liquid-handler.aspirator-head-z",
        ["Dispenser1"] = "liquid-handler.dispenser-head-z1",
        ["Dispenser2"] = "liquid-handler.dispenser-head-z2",
        ["Dispenser3"] = "liquid-handler.dispenser-head-z3",
        ["Dispenser4"] = "liquid-handler.dispenser-head-z4",
        ["Dispenser5"] = "liquid-handler.dispenser-head-z5",
        ["Dispenser6"] = "liquid-handler.dispenser-head-z6"
    };

    private static readonly HashSet<string> IgnoredChapters = new( StringComparer.OrdinalIgnoreCase )
  {
      "Breakpoint",
      "Asynchronously Conjoined"
  };

    internal sealed record RawItem(
        TimeSpan Offset,
        string Task,
        string? SubTask,
        ProtocolAction Action,
        string? Description );

    internal static string MapDevice( string target )
    {
        if( string.IsNullOrWhiteSpace( target ) )
            return target;

        return DeviceMap.TryGetValue( target, out string? mapped ) ? mapped : target;
    }

    internal static string? ExtractDescription( JsonElement arg )
    {
        return GetNullableString( arg, "Desc" );
    }

    internal static ProtocolAction? Map( string seqType, JsonElement arg, string? desc )
    {
        if( string.Equals( seqType, "WaitAsynchronousItemsSeq", StringComparison.OrdinalIgnoreCase ) )
            return null;

        string? effectiveDesc = !string.IsNullOrWhiteSpace( desc ) ? desc.Trim() : ExtractDescription( arg );

        switch( seqType )
        {
            case "MotorMoveAbsSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    Target: GetNullableDouble( args, "Pos" ),
                    Velocity: GetNullableDouble( args, "Vel" ),
                    Acceleration: GetNullableDouble( args, "Acc" ),
                    Jerk: GetNullableDouble( args, "Jrk" ) );
            }

            case "MotorMoveAbsFracSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    Target: GetNullableDouble( args, "Pos" ),
                    VelocityFraction: GetNullableDouble( args, "VelFrac" ),
                    AccelerationFraction: GetNullableDouble( args, "AccFrac" ),
                    JerkFraction: GetNullableDouble( args, "JrkFrac" ) );
            }

            case "MotorMoveRelFracSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    RelativeDistance: GetNullableDouble( args, "Distance" ),
                    VelocityFraction: GetNullableDouble( args, "VelFrac" ),
                    AccelerationFraction: GetNullableDouble( args, "AccFrac" ),
                    JerkFraction: GetNullableDouble( args, "JrkFrac" ) );
            }

            case "MotorMoveRelSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    RelativeDistance: GetNullableDouble( args, "Distance" ),
                    Velocity: GetNullableDouble( args, "Vel" ),
                    Acceleration: GetNullableDouble( args, "Acc" ),
                    Jerk: GetNullableDouble( args, "Jrk" ) );
            }

            case "MotorMoveLimitLowSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    Limit: LimitTarget.Lower,
                    Velocity: GetNullableDouble( args, "Vel" ),
                    Acceleration: GetNullableDouble( args, "Acc" ),
                    Jerk: GetNullableDouble( args, "Jrk" ) );
            }

            case "MotorMoveLimitUpSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new MoveAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    Limit: LimitTarget.Upper,
                    Velocity: GetNullableDouble( args, "Vel" ),
                    Acceleration: GetNullableDouble( args, "Acc" ),
                    Jerk: GetNullableDouble( args, "Jrk" ) );
            }

            case "MotorHomeSeq":
                return new HomeAction( MapDevice( GetString( arg, "Target" ) ) );

            case "TriActuatorSeq":
                return new TriActuatorAction(
                    MapDevice( GetString( arg, "Target" ) ),
                    GetString( arg, "State" ) );

            case "TiltActuatorSeq":
                return new TiltAction( GetBool( arg, "Engage" ) );

            case "GripperOpenSeq":
                return new GripperAction( false );

            case "GripperCloseSeq":
                return new GripperAction( true );

            case "LedSetColorSeq":
                return new LedAction( GetString( arg, "Color", "Off" ), Rainbow: false );

            case "LedSetRainbowSeq":
                return new LedAction( "Rainbow", Rainbow: true );

            case "PumpStateSeq":
                return new PumpStateAction( GetString( arg, "Target" ), GetBool( arg, "Value" ) );

            case "PumpTargetSeq":
                return new PumpTargetAction( GetString( arg, "Target" ), GetNullableDouble( arg, "Value" ) ?? 0.0 );

            case "PeristalticSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new PeristalticAction(
                    GetString( arg, "Target" ),
                    GetBool( args, "Activate" ),
                    GetNullableString( args, "Direction" ),
                    IsTransient: false );
            }

            case "PeristalticDoseSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                return new PeristalticAction(
                    GetString( arg, "Target" ),
                    Active: true,
                    GetNullableString( args, "Direction" ),
                    Dose: GetNullableDouble( args, "Dose" ),
                    IsTransient: true );
            }

            case "PeristalticHomeSeq":
            case "PeristalticAbsSeq":
            case "PeristalticRelSeq":
                return new PeristalticAction( GetString( arg, "Target" ), Active: true, IsTransient: true );

            case "ValveSetSeq":
            case "AspValveSetSeq":
            case "CleanValveSetSeq":
                return new ValveAction( GetStringList( arg, "Valves" ), Open: true );

            case "ValveClearSeq":
            case "AspValveClearSeq":
            case "CleanValveClearSeq":
                return new ValveAction( GetStringList( arg, "Valves" ), Open: false );

            case "CleanValveSourceSetSeq":
                return new CleanSourceAction( GetString( arg, "Source" ) );

            case "StirrerSeq":
            {
                JsonElement args = GetArgsOrSelf( arg );
                bool activate = TryGetPropertyIgnoreCase( arg, "Activate", out _ )
                    ? GetBool( arg, "Activate" )
                    : GetBool( args, "Activate" );
                double? velocity = GetNullableDouble( arg, "Vel" )
                    ?? GetNullableDouble( arg, "Velocity" )
                    ?? GetNullableDouble( args, "Vel" )
                    ?? GetNullableDouble( args, "Velocity" );
                return new StirrerAction( activate, velocity );
            }

            case "NoOperationSeq":
            {
                double? durationMs = GetNullableDouble( arg, "DurationMs" );
                string detail = effectiveDesc
                    ?? ( durationMs.HasValue
                        ? string.Create( CultureInfo.InvariantCulture, $"Wait {durationMs.Value:0}ms" )
                        : seqType );
                return new InfoAction( seqType, detail );
            }

            default:
                return new InfoAction( seqType, effectiveDesc ?? seqType );
        }
    }

    internal static ProtocolScript BuildScript(
        string name,
        string labware,
        TimeSpan duration,
        IReadOnlyList<(string Name, TimeSpan Offset)> rawChapters,
        IReadOnlyList<RawItem> rawItems )
    {
        List<ProtocolStepGroup> steps = GroupItems( rawItems );
        List<ProtocolChapter> chapters = BuildChapters( rawChapters, steps );
        return new ProtocolScript( name, labware, duration, chapters, steps );
    }

    private static List<ProtocolStepGroup> GroupItems( IReadOnlyList<RawItem> rawItems )
    {
        List<ProtocolStepGroup> groups = new();
        if( rawItems.Count == 0 )
            return groups;

        List<RawItem> current = new() { rawItems[0] };
        TimeSpan groupOffset = rawItems[0].Offset;
        string groupTask = rawItems[0].Task;

        for( int i = 1; i < rawItems.Count; i++ )
        {
            RawItem item = rawItems[i];
            if( ( item.Offset - groupOffset ) <= GroupWindow && string.Equals( item.Task, groupTask, StringComparison.Ordinal ) )
            {
                current.Add( item );
            }
            else
            {
                groups.Add( CreateStepGroup( groups.Count, groupOffset, groupTask, current ) );
                current = new List<RawItem> { item };
                groupOffset = item.Offset;
                groupTask = item.Task;
            }
        }

        groups.Add( CreateStepGroup( groups.Count, groupOffset, groupTask, current ) );
        return groups;
    }

    private static ProtocolStepGroup CreateStepGroup( int index, TimeSpan offset, string task, List<RawItem> items )
    {
        string? subTask = null;
        foreach( RawItem item in items )
        {
            if( !string.IsNullOrWhiteSpace( item.SubTask ) )
            {
                subTask = item.SubTask;
                break;
            }
        }

        List<ProtocolAction> actions = new( items.Count );
        foreach( RawItem item in items )
            actions.Add( item.Action );

        string summary = BuildSummary( items );
        return new ProtocolStepGroup( index, offset, task, subTask, summary, actions );
    }

    private static List<ProtocolChapter> BuildChapters(
        IReadOnlyList<(string Name, TimeSpan Offset)> rawChapters,
        IReadOnlyList<ProtocolStepGroup> steps )
    {
        List<(List<string> Names, TimeSpan Offset)> merged = new();

        foreach( (string rawName, TimeSpan offset) in rawChapters )
        {
            string trimmed = rawName.Trim();
            if( string.IsNullOrWhiteSpace( trimmed ) || IgnoredChapters.Contains( trimmed ) )
                continue;

            if( merged.Count > 0 && merged[^1].Offset == offset )
            {
                List<string> existingNames = merged[^1].Names;
                if( !existingNames.Contains( trimmed, StringComparer.OrdinalIgnoreCase ) )
                    existingNames.Add( trimmed );
            }
            else
            {
                merged.Add( (new List<string> { trimmed }, offset) );
            }
        }

        List<ProtocolChapter> chapters = new( merged.Count );
        int maxStepIndex = Math.Max( 0, steps.Count - 1 );

        for( int i = 0; i < merged.Count; i++ )
        {
            (List<string> names, TimeSpan offset) = merged[i];
            int firstStepIndex = maxStepIndex;
            for( int s = 0; s < steps.Count; s++ )
            {
                if( steps[s].Offset >= offset )
                {
                    firstStepIndex = s;
                    break;
                }
            }

            chapters.Add( new ProtocolChapter( i, string.Join( " + ", names ), offset, firstStepIndex ) );
        }

        return chapters;
    }

    private static string BuildSummary( List<RawItem> items )
    {
        List<(int Priority, int Order, string Text)> candidates = new( items.Count );
        for( int i = 0; i < items.Count; i++ )
        {
            RawItem item = items[i];
            int priority = GetSummaryPriority( item.Action );
            string text = !string.IsNullOrWhiteSpace( item.Description )
                ? item.Description.Trim()
                : DescribeAction( item.Action );

            if( !string.IsNullOrWhiteSpace( text ) )
                candidates.Add( (priority, i, text) );
        }

        candidates.Sort( static ( a, b ) =>
        {
            int cmp = a.Priority.CompareTo( b.Priority );
            return cmp != 0 ? cmp : a.Order.CompareTo( b.Order );
        } );

        List<string> chosen = new( 2 );
        foreach( (int Priority, int Order, string Text) candidate in candidates )
        {
            if( chosen.Contains( candidate.Text, StringComparer.OrdinalIgnoreCase ) )
                continue;

            chosen.Add( candidate.Text );
            if( chosen.Count == 2 )
                break;
        }

        return chosen.Count > 0 ? string.Join( "; ", chosen ) : string.Empty;
    }

    private static int GetSummaryPriority( ProtocolAction action )
    {
        return action switch
        {
            GripperAction => 0,
            PeristalticAction p when p.Dose.HasValue || p.Active => 0,
            LedAction => 1,
            TiltAction => 1,
            MoveAction => 2,
            HomeAction => 2,
            TriActuatorAction => 3,
            StirrerAction => 4,
            PeristalticAction => 5,
            PumpStateAction => 5,
            PumpTargetAction => 6,
            CleanSourceAction => 6,
            ValveAction => 7,
            _ => 8
        };
    }

    private static string DescribeAction( ProtocolAction action )
    {
        return action switch
        {
            MoveAction m when m.Target.HasValue =>
              string.Create( CultureInfo.InvariantCulture, $"{ShortDevice( m.Device )} -> {m.Target.Value:0.##}" ),
            MoveAction m when m.RelativeDistance.HasValue =>
              string.Create( CultureInfo.InvariantCulture, $"{ShortDevice( m.Device )} {( m.RelativeDistance.Value >= 0 ? "+" : "" )}{m.RelativeDistance.Value:0.##}" ),
            MoveAction m when m.Limit.HasValue =>
              $"{ShortDevice( m.Device )} -> {m.Limit.Value} limit",
            MoveAction m => $"Move {ShortDevice( m.Device )}",
            HomeAction h => $"Home {ShortDevice( h.Device )}",
            TriActuatorAction t => $"{ShortDevice( t.Device )} -> {t.State}",
            TiltAction t => t.Engage ? "Engage tilt" : "Disengage tilt",
            GripperAction g => g.Close ? "Close gripper" : "Open gripper",
            LedAction l => l.Rainbow ? "LED rainbow" : $"LED {l.Color}",
            PumpStateAction p => $"{p.Target} pump {( p.Active ? "on" : "off" )}",
            PumpTargetAction p => string.Create( CultureInfo.InvariantCulture, $"{p.Target} pump {p.Value:0.##}%" ),
            PeristalticAction p when p.Dose.HasValue =>
              string.Create( CultureInfo.InvariantCulture, $"{p.Target} dose {p.Dose.Value:0.##}" ),
            PeristalticAction p => $"{p.Target} {( p.Active ? "run" : "stop" )}",
            ValveAction v => $"{( v.Open ? "Open" : "Close" )} {string.Join( ", ", v.Valves )}",
            CleanSourceAction c => $"Clean source {c.Source}",
            StirrerAction s => s.Activate ? "Start stirrer" : "Stop stirrer",
            InfoAction info => info.Detail,
            _ => action.GetType().Name
        };
    }

    private static string ShortDevice( string device )
    {
        int dot = device.LastIndexOf( '.' );
        return dot >= 0 && dot < device.Length - 1 ? device[( dot + 1 )..] : device;
    }

    private static JsonElement GetArgsOrSelf( JsonElement arg )
    {
        if( TryGetPropertyIgnoreCase( arg, "Args", out JsonElement args ) && args.ValueKind == JsonValueKind.Object )
            return args;

        return arg;
    }

    private static bool TryGetPropertyIgnoreCase( JsonElement element, string name, out JsonElement value )
    {
        if( element.ValueKind != JsonValueKind.Object )
        {
            value = default;
            return false;
        }

        if( element.TryGetProperty( name, out value ) )
            return true;

        foreach( JsonProperty prop in element.EnumerateObject() )
        {
            if( string.Equals( prop.Name, name, StringComparison.OrdinalIgnoreCase ) )
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string GetString( JsonElement element, string name, string fallback = "" )
    {
        return GetNullableString( element, name ) ?? fallback;
    }

    private static string? GetNullableString( JsonElement element, string name )
    {
        if( TryGetPropertyIgnoreCase( element, name, out JsonElement value ) && value.ValueKind == JsonValueKind.String )
            return value.GetString();

        return null;
    }

    private static double? GetNullableDouble( JsonElement element, string name )
    {
        if( TryGetPropertyIgnoreCase( element, name, out JsonElement value ) && value.ValueKind == JsonValueKind.Number )
            return value.GetDouble();

        return null;
    }

    private static bool GetBool( JsonElement element, string name, bool fallback = false )
    {
        if( TryGetPropertyIgnoreCase( element, name, out JsonElement value ) )
        {
            if( value.ValueKind == JsonValueKind.True )
                return true;

            if( value.ValueKind == JsonValueKind.False )
                return false;
        }

        return fallback;
    }

    private static IReadOnlyList<string> GetStringList( JsonElement element, string name )
    {
        if( !TryGetPropertyIgnoreCase( element, name, out JsonElement value ) || value.ValueKind != JsonValueKind.Array )
            return Array.Empty<string>();

        List<string> list = new();
        foreach( JsonElement item in value.EnumerateArray() )
        {
            if( item.ValueKind == JsonValueKind.String )
            {
                string? s = item.GetString();
                if( !string.IsNullOrWhiteSpace( s ) )
                    list.Add( s );
            }
        }

        return list;
    }
}