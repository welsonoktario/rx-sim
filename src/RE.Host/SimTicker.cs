using Microsoft.AspNetCore.SignalR;
using RE.Engine;

namespace RE.Host;

public sealed class SimTicker( Simulator simulator, IHubContext<SimHub> hub ) : BackgroundService
{
  private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds( 10 );
  private static readonly TimeSpan SnapshotInterval = TimeSpan.FromMilliseconds( 33 );

  protected override async Task ExecuteAsync( CancellationToken stoppingToken )
  {
    using PeriodicTimer timer = new( TickInterval );
    long lastSnapshot = TimeProvider.System.GetTimestamp();

    while( await timer.WaitForNextTickAsync( stoppingToken ) )
    {
      simulator.Tick();
      if( TimeProvider.System.GetElapsedTime( lastSnapshot ) < SnapshotInterval ) continue;

      lastSnapshot = TimeProvider.System.GetTimestamp();
      await hub.Clients.All.SendAsync( "Snapshot", simulator.Snapshot(), stoppingToken );
    }
  }
}
