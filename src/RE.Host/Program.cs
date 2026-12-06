using RE.Engine;
using RE.Engine.Machine;
using RE.Engine.Protocol;
using RE.Host;

WebApplicationBuilder builder = WebApplication.CreateBuilder( args );

builder.Services.AddSingleton( _ => MachineLoader.Load( File.ReadAllText( Path.Combine( AppContext.BaseDirectory, "machine", "cuscus.json" ) ) ) );
builder.Services.AddSingleton( sp => new Simulator( sp.GetRequiredService<Machine>(), TimeProvider.System ) );
builder.Services.AddSingleton( sp => new ProtocolPlayer( sp.GetRequiredService<Simulator>(), TimeProvider.System ) );
builder.Services.AddHostedService<SimTicker>();
builder.Services.AddSignalR();
builder.Services.AddGrpc();

string[] allowedOrigins = builder.Configuration.GetSection( "Cors:AllowedOrigins" ).Get<string[]>()
    ?? ["http://localhost:3000", "http://localhost:5000", "http://localhost:5173", "http://localhost:5080"];

builder.Services.AddCors( options =>
{
    options.AddDefaultPolicy( policy =>
        policy.WithOrigins( allowedOrigins )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials() );
} );

WebApplication app = builder.Build();

app.UseCors();

app.MapGet( "/api/health", () => "ok" );
app.MapGet( "/api/machine", ( Machine machine ) => machine );
app.MapProtocolEndpoints();
app.MapHub<SimHub>( "/hub/sim" );
app.MapGrpcService<RxSimService>().RequireHost( "*:50061" );

app.Run();

public partial class Program;