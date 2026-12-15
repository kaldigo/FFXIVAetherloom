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
    private long nextCheck,nextMaintenance;
    private int modeRevision;
    private nint lastActor;
    private uint lastTerritory,lastMap;
    private long settleUntil,visibilityMismatch,verifyUntil;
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
        if(now>=nextMaintenance)
        {
            nextMaintenance=now+100;
            window.AdvanceWork(now);
        }
        if(now<nextCheck)return;
        nextCheck=now+300;
        try
        {
            window.CheckCharacter();
            var actor=objects.LocalPlayer;
            var finalized=Interlocked.Exchange(ref finalizedActor,0);
            var address=actor?.Address??0;
            if(address!=lastActor || client.TerritoryType!=lastTerritory || client.MapId!=lastMap)
            {
                lastActor=address;lastTerritory=client.TerritoryType;lastMap=client.MapId;
                observed=applied=null;visibilityMismatch=0;settleUntil=now+900;verifyUntil=now+15000;
            }
            if(modeRevision!=window.ModeRevision){observed=applied=null;modeRevision=window.ModeRevision;}
            if(actor==null || condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51])
            {observed=applied=null;settleUntil=now+900;verifyUntil=now+15000;visibilityMismatch=0;return;}
            if(!window.AssignmentCharacterReady()){settleUntil=now+900;return;}
            if(now<settleUntil)return;
            if(window.AdvanceManual(now))return;
            if(!window.AssignmentMode)
            {
                window.CancelAssignment();observed=applied=null;
                if(!window.FollowEquippedSlots(out var followError))Retry(followError);
                return;
            }
            if(!window.TryAssignment(actor.ClassJob.RowId,client.TerritoryType,client.MapId,out var target))
            {window.CancelAssignment();observed=applied=null;return;}
            var context=$"{window.AssignmentContext}; job {target.Job}; design {target.Design}";
            if(lastContext!=context){log.Information("Wardrobe assignment resolved: "+context);lastContext=context;}
            if(target!=observed || (finalized!=0 && finalized==actor?.Address))
            {
                // Let the new actor/gearset settle, then resolve again before applying.
                window.CancelAssignment();observed=target;
                applied=null;
                visibilityMismatch=0;
                lastError=null;
                return;
            }
            if(applied==target)
            {
                if(!window.FollowEquippedSlots(out var followError)){Retry(followError);return;}
                if(now>verifyUntil || condition[ConditionFlag.InCombat] || window.AssignmentWeaponMatches(target.Design)){visibilityMismatch=0;return;}
                if(visibilityMismatch==0){visibilityMismatch=now+600;return;}
                if(now<visibilityMismatch)return;
                applied=null;visibilityMismatch=0;
            }
            var assignment=target;
            if(!ApplyRequest.NeedsApply(target.Design,target.Appearance,window.HasAppliedFields,window.HasLiveForm))
            {applied=target;return;}
            var outcome=window.ApplyAssignment(assignment,out var result);
            if(outcome==ApplyOutcome.Pending||outcome==ApplyOutcome.TimedOut&&result.Length==0)return;
            if(outcome==ApplyOutcome.Applied)
            {
                applied=assignment;
                if(verifyUntil<now)verifyUntil=now+5000;
                lastError=null;
                log.Debug($"Applied wardrobe assignment {assignment.Design} (job {assignment.Job}, zone {assignment.Zone}). {result}");
            }
            else Retry(result);
        }
        catch(Exception ex){ Retry(ex.Message); }

        void Retry(string error)
        {
            bool preparing=FormReply.Pending(error);
            nextCheck=now+(preparing?500:2500);
            if(lastError!=error && !preparing && error!="Waiting for equipped gear.")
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
