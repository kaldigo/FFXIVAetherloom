using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace Aetherloom;

internal sealed class WardrobeAssignments : IDisposable
{
    private readonly WardrobeWindow window;
    private readonly IFramework framework;
    private readonly IClientState client;
    private readonly IObjectTable objects;
    private readonly ICondition condition;
    private readonly IPluginLog log;
    private readonly IDalamudPluginInterface plugin;
    private WardrobeAssignment? observed, applied;
    private long nextCheck;
    private int modeRevision,appearanceApplyRevision;
    private nint finalizedActor;
    private string? lastError, lastContext;

    // Glamourer's StateFinalized provider registers this label in the current API.
    private const string Finalized="Penumbra.StateFinalized";

    public WardrobeAssignments(WardrobeWindow window,IFramework framework,IClientState client,IObjectTable objects,
        ICondition condition,IPluginLog log,IDalamudPluginInterface plugin)
    {
        (this.window,this.framework,this.client,this.objects,this.condition,this.log,this.plugin)=(window,framework,client,objects,condition,log,plugin);
        plugin.GetIpcSubscriber<nint,int,object?>(Finalized).Subscribe(OnFinalized);
        framework.Update+=Update;
    }

    private void OnFinalized(nint actor,int reason)
    {
        // Revert to automation, reapply automation, or gearset loaded. Ignore our own DesignApplied event.
        if(reason is 6 or 8 or 9 && actor!=0 && actor==objects.LocalPlayer?.Address)
            Interlocked.Exchange(ref finalizedActor,actor);
    }

    private void Update(IFramework _)
    {
        var now=Environment.TickCount64;
        if(now<nextCheck)return;
        nextCheck=now+300;
        try
        {
            var actor=objects.LocalPlayer;
            bool appearanceApplied=appearanceApplyRevision!=window.AppearanceApplyRevision;
            appearanceApplyRevision=window.AppearanceApplyRevision;
            var finalized=Interlocked.Exchange(ref finalizedActor,0);
            if(modeRevision!=window.ModeRevision){observed=applied=null;modeRevision=window.ModeRevision;}
            if(actor==null || condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51])
            {observed=applied=null;return;}
            if(!window.AssignmentMode)
            {
                observed=applied=null;
                if(!window.FollowEquippedSlots(out var followError))Retry(followError);
                return;
            }
            if(!window.TryAssignment(actor.ClassJob.RowId,client.TerritoryType,client.MapId,out var target))
            {observed=applied=null;return;}
            // A manual fallback appearance was already applied without gear. If
            // the outfit assignment is unchanged, acknowledge only that appearance
            // transition instead of immediately reapplying the outfit next tick.
            if(appearanceApplied && applied is {} old && old.SameEquipmentContext(target))
            {observed=applied=target;return;}
            var context=$"{window.AssignmentContext}; job {target.Job}; design {target.Design}";
            if(lastContext!=context){log.Information("Wardrobe assignment resolved: "+context);lastContext=context;}
            if(target!=observed || (finalized!=0 && finalized==actor?.Address))
            {
                // Let the new actor/gearset settle, then resolve again before applying.
                observed=target;
                applied=null;
                lastError=null;
                return;
            }
            if(applied==target)
            {
                if(!window.FollowEquippedSlots(out var followError))Retry(followError);
                return;
            }
            var assignment=target;
            if(target.Design==Guid.Empty && !window.HasAppliedFields){applied=target;return;}
            if(window.ApplyDesignToCharacter(assignment.Design,out var result))
            {
                applied=assignment;
                lastError=null;
                log.Debug($"Applied wardrobe assignment {assignment.Design} (job {assignment.Job}, zone {assignment.Zone}). {result}");
            }
            else Retry(result);
        }
        catch(Exception ex){ Retry(ex.Message); }

        void Retry(string error)
        {
            nextCheck=now+2500;
            if(lastError!=error && error!="Waiting for equipped gear.")
            {log.Warning($"Wardrobe assignment is waiting: {error}");window.ReportError("Could not apply wardrobe assignment: "+error);}
            lastError=error;
        }
    }

    public void Dispose()
    {
        framework.Update-=Update;
        plugin.GetIpcSubscriber<nint,int,object?>(Finalized).Unsubscribe(OnFinalized);
    }
}
