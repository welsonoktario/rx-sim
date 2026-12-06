using Microsoft.AspNetCore.SignalR;
using RE.Engine;
using RE.Engine.Protocol;

namespace RE.Host;

public sealed class SimHub( Simulator simulator, ProtocolPlayer player ) : Hub
{
    public Task Move( string device, double position )
    {
        // CancellationToken.None: closing the browser tab must not stop a move
        Task<MoveResult> pending = simulator.MoveAsync( device, position, null, CommandSource.Panel, CancellationToken.None );
        return ReportIfRefused( pending );
    }

    public Task Home( string device )
    {
        return ReportIfRefused( simulator.HomeAsync( device, CommandSource.Panel, CancellationToken.None ) );
    }

    public Task Stop( string device )
    {
        return ReportIfRefused( Task.FromResult( simulator.Stop( device, CommandSource.Panel ) ) );
    }

    public Task StopAll()
    {
        player.Pause();
        simulator.StopAll( CommandSource.Panel );
        return Task.CompletedTask;
    }

    public async Task HomeAll()
    {
        foreach( Task<MoveResult> pending in simulator.HomeAll( CommandSource.Panel ) )
            await ReportIfRefused( pending );
    }

    // A refusal is already answered when the call returns; a running move is not awaited
    private async Task ReportIfRefused( Task<MoveResult> pending )
    {
        if( !pending.IsCompleted ) return;

        MoveResult result = await pending;
        if( !result.Ok ) await Clients.Caller.SendAsync( "Error", result.Error );
    }
}