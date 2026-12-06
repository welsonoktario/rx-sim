using Microsoft.AspNetCore.SignalR;
using RE.Engine;
using RE.Engine.Protocol;

namespace RE.Host;

public sealed class SimTicker( Simulator simulator, ProtocolPlayer player, IHubContext<SimHub> hub ) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds( 10 );
    private static readonly TimeSpan SnapshotInterval = TimeSpan.FromMilliseconds( 33 );

    protected override async Task ExecuteAsync( CancellationToken stoppingToken )
    {
        using PeriodicTimer timer = new( TickInterval );
        long lastSnapshot = TimeProvider.System.GetTimestamp();

        while( await timer.WaitForNextTickAsync( stoppingToken ) )
        {
            player.Tick();
            simulator.Tick();
            if( TimeProvider.System.GetElapsedTime( lastSnapshot ) < SnapshotInterval ) continue;

            lastSnapshot = TimeProvider.System.GetTimestamp();
            await hub.Clients.All.SendAsync( "Snapshot", simulator.Snapshot(), stoppingToken );
            await hub.Clients.All.SendAsync( "Devices", simulator.DeviceSnapshot(), stoppingToken );
            await hub.Clients.All.SendAsync( "Protocol", player.Snapshot(), stoppingToken );
        }
    }
}