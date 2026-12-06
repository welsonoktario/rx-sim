using System.Text.Json;

namespace RE.Engine.Protocol;

public sealed record ProtocolTimelineChapterDto( string Name, double OffsetMs );

public sealed record ProtocolTimelineItemDto(
    double OffsetMs,
    double DurationMs,
    string Task,
    string? SubTask,
    string Type,
    JsonElement Arg,
    string? Desc );

public sealed record ProtocolTimelineDto(
    string Name,
    string Labware,
    double DurationMs,
    IReadOnlyList<ProtocolTimelineChapterDto> Chapters,
    IReadOnlyList<ProtocolTimelineItemDto> Items );

public static class ProtocolTimelineLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new( JsonSerializerDefaults.Web );

    public static ProtocolScript LoadJson( string json )
    {
        if( string.IsNullOrWhiteSpace( json ) )
            throw new FormatException( "Protocol timeline JSON is empty." );

        ProtocolTimelineDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ProtocolTimelineDto>( json, JsonOptions );
        }
        catch( JsonException ex )
        {
            throw new FormatException( $"Invalid protocol timeline JSON: {ex.Message}", ex );
        }

        if( dto is null )
            throw new FormatException( "Protocol timeline JSON deserialized to null." );

        return Load( dto );
    }

    public static ProtocolScript Load( ProtocolTimelineDto dto )
    {
        if( dto is null || dto.Items is null || dto.Items.Count == 0 )
            throw new FormatException( "Protocol timeline contains no items." );

        List<SequenceItemMapper.RawItem> rawItems = new( dto.Items.Count );
        foreach( ProtocolTimelineItemDto item in dto.Items )
        {
            if( string.IsNullOrWhiteSpace( item.Type ) )
                continue;

            string? desc = !string.IsNullOrWhiteSpace( item.Desc )
                ? item.Desc
                : SequenceItemMapper.ExtractDescription( item.Arg );

            ProtocolAction? action = SequenceItemMapper.Map( item.Type, item.Arg, desc );
            if( action is null )
                continue;

            TimeSpan offset = TimeSpan.FromMilliseconds( Math.Max( 0.0, item.OffsetMs ) );
            rawItems.Add( new SequenceItemMapper.RawItem(
                offset,
                item.Task ?? string.Empty,
                item.SubTask,
                action,
                desc ) );
        }

        if( rawItems.Count == 0 )
            throw new FormatException( "Protocol timeline contains no executable items." );

        List<(string Name, TimeSpan Offset)> rawChapters = new();
        if( dto.Chapters is not null )
        {
            foreach( ProtocolTimelineChapterDto chapter in dto.Chapters )
            {
                if( !string.IsNullOrWhiteSpace( chapter.Name ) )
                    rawChapters.Add( (chapter.Name, TimeSpan.FromMilliseconds( Math.Max( 0.0, chapter.OffsetMs ) )) );
            }
        }

        string name = !string.IsNullOrWhiteSpace( dto.Name ) ? dto.Name : "Protocol";
        string labware = dto.Labware ?? string.Empty;
        TimeSpan duration = dto.DurationMs > 0.0
            ? TimeSpan.FromMilliseconds( dto.DurationMs )
            : rawItems[^1].Offset;

        return SequenceItemMapper.BuildScript( name, labware, duration, rawChapters, rawItems );
    }
}