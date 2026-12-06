using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RE.Engine.Protocol;

public static class ProtocolLogParser
{
    private static readonly string[] TimestampFormats =
    {
      "yyyy-MM-dd HH:mm:ss.ffff",
      "yyyy-MM-dd HH:mm:ss.fff",
      "yyyy-MM-dd HH:mm:ss.fffff",
      "yyyy-MM-dd HH:mm:ss.ffffff",
      "yyyy-MM-dd HH:mm:ss.fffffff",
      "yyyy-MM-dd HH:mm:ss.ff",
      "yyyy-MM-dd HH:mm:ss.f",
      "yyyy-MM-dd HH:mm:ss"
  };

    private static readonly Regex TimestampRegex = new(
        @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}(?:\.\d{1,7})?)",
        RegexOptions.Compiled );

    private static readonly Regex ExecBeginRegex = new(
        @"ProtocolExecutor \| exec BEGIN,\s*name=(.+?)(?:,\s*labware=(.+))?$",
        RegexOptions.Compiled );

    private static readonly Regex ExecTaskRunRegex = new(
        @"ProtocolExecutor \| exec-task RUN,\s*task=([^,]+)",
        RegexOptions.Compiled );

    private static readonly Regex ExecTaskParallelRegex = new(
        @"ProtocolExecutor \| exec-task RUN-PARALLEL,\s*task=([^,]+)",
        RegexOptions.Compiled );

    private static readonly Regex ExecTaskCompleteRegex = new(
        @"ProtocolExecutor \| exec-task COMPLETE,\s*task=([^,]+)",
        RegexOptions.Compiled );

    private static readonly Regex SubTaskRunRegex = new(
        @"SubTask \| sub-task RUN,\s*desc=(.+)$",
        RegexOptions.Compiled );

    private static readonly Regex ExecItemRegex = new(
        @"SequenceExecutor \| exec ITEM,\s*pid=[^,]+,\s*type=([^,]+),\s*arg=(\{.*\})\s*$",
        RegexOptions.Compiled );

    private static readonly Regex ExecEndRegex = new(
        @"ProtocolExecutor \| exec END\b",
        RegexOptions.Compiled );

    public static ProtocolScript Parse( string logText, string? fallbackName = null )
    {
        if( string.IsNullOrWhiteSpace( logText ) )
            throw new FormatException( "Protocol log text is empty." );

        string? protocolName = null;
        string labware = string.Empty;
        DateTime? startTime = null;
        DateTime? endTime = null;
        DateTime? lastEventTime = null;
        string currentTask = string.Empty;
        string? currentSubTask = null;
        List<string> parallelTasks = new();
        List<(string Name, TimeSpan Offset)> rawChapters = new();
        List<SequenceItemMapper.RawItem> rawItems = new();

        using StringReader reader = new( logText );
        string? line;
        while( ( line = reader.ReadLine() ) is not null )
        {
            if( !TryParseTimestamp( line, out DateTime timestamp ) )
                continue;

            Match beginMatch = ExecBeginRegex.Match( line );
            if( beginMatch.Success )
            {
                startTime = timestamp;
                lastEventTime = timestamp;
                protocolName = beginMatch.Groups[1].Value.Trim();
                labware = beginMatch.Groups[2].Success ? beginMatch.Groups[2].Value.Trim() : string.Empty;
                continue;
            }

            Match parallelMatch = ExecTaskParallelRegex.Match( line );
            if( parallelMatch.Success )
            {
                TimeSpan offset = ComputeOffset( timestamp, ref startTime );
                lastEventTime = timestamp;
                string task = parallelMatch.Groups[1].Value.Trim();
                if( !parallelTasks.Contains( task, StringComparer.OrdinalIgnoreCase ) )
                    parallelTasks.Add( task );

                currentTask = string.Join( " + ", parallelTasks );
                currentSubTask = null;
                rawChapters.Add( (task, offset) );
                continue;
            }

            Match taskMatch = ExecTaskRunRegex.Match( line );
            if( taskMatch.Success )
            {
                TimeSpan offset = ComputeOffset( timestamp, ref startTime );
                lastEventTime = timestamp;
                string task = taskMatch.Groups[1].Value.Trim();
                if( string.Equals( task, "Breakpoint", StringComparison.OrdinalIgnoreCase ) )
                    continue;

                if( string.Equals( task, "Asynchronously Conjoined", StringComparison.OrdinalIgnoreCase ) )
                {
                    parallelTasks.Clear();
                    currentSubTask = null;
                    continue;
                }

                parallelTasks.Clear();
                currentTask = task;
                currentSubTask = null;
                rawChapters.Add( (task, offset) );
                continue;
            }

            Match completeMatch = ExecTaskCompleteRegex.Match( line );
            if( completeMatch.Success )
            {
                string task = completeMatch.Groups[1].Value.Trim();
                if( string.Equals( task, "Asynchronously Conjoined", StringComparison.OrdinalIgnoreCase ) )
                    parallelTasks.Clear();

                continue;
            }

            Match subTaskMatch = SubTaskRunRegex.Match( line );
            if( subTaskMatch.Success )
            {
                string desc = subTaskMatch.Groups[1].Value.Trim();
                if( !string.Equals( desc, "Breakpoint", StringComparison.OrdinalIgnoreCase ) )
                    currentSubTask = desc;

                continue;
            }

            Match itemMatch = ExecItemRegex.Match( line );
            if( itemMatch.Success )
            {
                TimeSpan offset = ComputeOffset( timestamp, ref startTime );
                lastEventTime = timestamp;
                string seqType = itemMatch.Groups[1].Value.Trim();
                string argJson = itemMatch.Groups[2].Value;

                JsonDocument doc;
                try
                {
                    doc = JsonDocument.Parse( argJson );
                }
                catch( JsonException ex )
                {
                    throw new FormatException( $"Malformed sequence item JSON for '{seqType}': {ex.Message}", ex );
                }

                using( doc )
                {
                    string? desc = SequenceItemMapper.ExtractDescription( doc.RootElement );
                    ProtocolAction? action = SequenceItemMapper.Map( seqType, doc.RootElement, desc );
                    if( action is not null )
                    {
                        rawItems.Add( new SequenceItemMapper.RawItem(
                            offset,
                            currentTask,
                            currentSubTask,
                            action,
                            desc ) );
                    }
                }

                continue;
            }

            if( ExecEndRegex.IsMatch( line ) )
            {
                endTime = timestamp;
                lastEventTime = timestamp;
            }
        }

        if( rawItems.Count == 0 )
            throw new FormatException( "No valid protocol sequence items were found in the log." );

        string resolvedName = !string.IsNullOrWhiteSpace( protocolName )
            ? protocolName
            : !string.IsNullOrWhiteSpace( fallbackName )
                ? fallbackName
                : "Protocol";

        TimeSpan duration;
        if( endTime.HasValue && startTime.HasValue && endTime.Value >= startTime.Value )
            duration = endTime.Value - startTime.Value;
        else if( lastEventTime.HasValue && startTime.HasValue && lastEventTime.Value >= startTime.Value )
            duration = lastEventTime.Value - startTime.Value;
        else
            duration = rawItems[^1].Offset;

        return SequenceItemMapper.BuildScript( resolvedName, labware, duration, rawChapters, rawItems );
    }

    private static bool TryParseTimestamp( string line, out DateTime timestamp )
    {
        Match match = TimestampRegex.Match( line );
        if( !match.Success )
        {
            timestamp = default;
            return false;
        }

        return DateTime.TryParseExact(
            match.Groups[1].Value,
            TimestampFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out timestamp );
    }

    private static TimeSpan ComputeOffset( DateTime timestamp, ref DateTime? startTime )
    {
        startTime ??= timestamp;
        TimeSpan offset = timestamp - startTime.Value;
        return offset < TimeSpan.Zero ? TimeSpan.Zero : offset;
    }
}