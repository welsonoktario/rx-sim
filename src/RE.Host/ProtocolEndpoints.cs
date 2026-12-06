using RE.Engine.Protocol;

namespace RE.Host;

public static class ProtocolEndpoints
{
    public static void MapProtocolEndpoints( this WebApplication app )
    {
        string samplesDir = Path.Combine( AppContext.BaseDirectory, "protocols" );
        RouteGroupBuilder group = app.MapGroup( "/api/protocol" );

        group.MapGet( "/samples", () =>
        {
            if( !Directory.Exists( samplesDir ) ) return Results.Ok( Array.Empty<string>() );
            string[] files = Directory.GetFiles( samplesDir, "*.log" )
            .Select( Path.GetFileName )
            .OfType<string>()
            .Order( StringComparer.OrdinalIgnoreCase )
            .ToArray();
            return Results.Ok( files );
        } );

        group.MapGet( "/script", ( ProtocolPlayer player ) =>
            player.CurrentScript is { } script
                ? Results.Ok( ToScriptInfo( script ) )
                : Results.NoContent() );

        group.MapPost( "/samples/{name}", ( string name, ProtocolPlayer player ) =>
        {
            string fileName = Path.GetFileName( name );
            string fullPath = Path.Combine( samplesDir, fileName );
            if( !File.Exists( fullPath ) )
                return Results.NotFound( $"Sample protocol '{fileName}' not found." );

            try
            {
                ProtocolScript script = ProtocolLogParser.Parse( File.ReadAllText( fullPath ), Path.GetFileNameWithoutExtension( fileName ) );
                player.Load( script );
                return Results.Ok( ToScriptInfo( script ) );
            }
            catch( FormatException ex )
            {
                return Results.BadRequest( ex.Message );
            }
        } );

        group.MapPost( "/load", ( LoadLogRequest request, ProtocolPlayer player ) =>
        {
            if( string.IsNullOrWhiteSpace( request.Content ) )
                return Results.BadRequest( "Protocol log content is empty." );

            try
            {
                ProtocolScript script = ProtocolLogParser.Parse( request.Content, request.Name );
                player.Load( script, request.AutoPlay );
                return Results.Ok( ToScriptInfo( script ) );
            }
            catch( FormatException ex )
            {
                return Results.BadRequest( ex.Message );
            }
        } );

        group.MapPost( "/load-timeline", ( LoadTimelineRequest request, ProtocolPlayer player ) =>
        {
            if( request.Timeline is null )
                return Results.BadRequest( "Protocol timeline payload is required." );

            try
            {
                ProtocolScript script = ProtocolTimelineLoader.Load( request.Timeline );
                player.Load( script, request.AutoPlay );
                return Results.Ok( ToScriptInfo( script ) );
            }
            catch( FormatException ex )
            {
                return Results.BadRequest( ex.Message );
            }
        } );

        group.MapPost( "/play", ( ProtocolPlayer player ) => Results.Ok( player.Play() ) );
        group.MapPost( "/pause", ( ProtocolPlayer player ) => Results.Ok( player.Pause() ) );
        group.MapPost( "/stop", ( ProtocolPlayer player ) => Results.Ok( player.Stop() ) );
        group.MapPost( "/step/next", ( ProtocolPlayer player ) => Results.Ok( player.StepNext() ) );
        group.MapPost( "/step/back", ( ProtocolPlayer player ) => Results.Ok( player.StepBack() ) );

        group.MapPost( "/seek", ( SeekRequest request, ProtocolPlayer player ) =>
        {
            ProtocolStatus status = request.StepIndex is int idx
            ? player.SeekToStep( idx )
            : player.SeekToTime( TimeSpan.FromMilliseconds( request.ElapsedMs ?? 0 ) );
            return Results.Ok( status );
        } );

        group.MapPost( "/speed", ( SpeedRequest request, ProtocolPlayer player ) =>
            Results.Ok( player.SetSpeed( request.Speed ) ) );
    }

    private static ProtocolScriptInfo ToScriptInfo( ProtocolScript script ) => new(
        script.Name,
        script.Labware,
        script.Duration.TotalMilliseconds,
        script.Chapters.Select( c => new ProtocolChapterInfo( c.Index, c.Name, c.Offset.TotalMilliseconds, c.FirstStepIndex ) ).ToList(),
        script.Steps.Select( s => new ProtocolStepInfo( s.Index, s.Offset.TotalMilliseconds, s.Task, s.Summary ) ).ToList() );

    public sealed record LoadLogRequest( string? Name, string Content, bool AutoPlay = false );
    public sealed record LoadTimelineRequest( ProtocolTimelineDto? Timeline, bool AutoPlay = false );
    public sealed record SeekRequest( double? ElapsedMs = null, int? StepIndex = null );
    public sealed record SpeedRequest( double Speed );

    public sealed record ProtocolChapterInfo( int Index, string Name, double OffsetMs, int FirstStepIndex );
    public sealed record ProtocolStepInfo( int Index, double OffsetMs, string Task, string Summary );
    public sealed record ProtocolScriptInfo(
        string Name,
        string Labware,
        double DurationMs,
        IReadOnlyList<ProtocolChapterInfo> Chapters,
        IReadOnlyList<ProtocolStepInfo> Steps );
}