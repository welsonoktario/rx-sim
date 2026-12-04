using RE.Engine;
using RE.Engine.Machine;
using RE.Host;

WebApplicationBuilder builder = WebApplication.CreateBuilder( args );

builder.Services.AddSingleton( _ => MachineLoader.Load( File.ReadAllText( Path.Combine( AppContext.BaseDirectory, "machine", "cuscus.json" ) ) ) );
builder.Services.AddSingleton( sp => new Simulator( sp.GetRequiredService<Machine>(), TimeProvider.System ) );
builder.Services.AddHostedService<SimTicker>();
builder.Services.AddSignalR();
builder.Services.AddGrpc();

WebApplication app = builder.Build();

app.MapGet( "/api/health", () => "ok" );
app.MapGet( "/api/machine", ( Machine machine ) => machine );
app.MapHub<SimHub>( "/hub/sim" );
app.MapGrpcService<RxSimService>().RequireHost( "*:50061" );

app.Run();

public partial class Program;
