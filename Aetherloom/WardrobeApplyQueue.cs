namespace Aetherloom;

internal enum ApplyOutcome { Applied, Pending, Failed, TimedOut }

// Translate the V1 string protocol at the boundary. Only a successful reply
// permits the second (Glamourer) half of an application.
internal static class FormReply
{
    internal static bool Pending(string text)=>text.StartsWith("Preparing ",StringComparison.Ordinal)
        ||text.EndsWith("assets are still loading.",StringComparison.Ordinal)
        ||text.StartsWith("Waiting for the background Penumbra",StringComparison.Ordinal)
        ||text=="Waiting for equipped gear.";
    internal static string VisibleStatus(string text)=>Pending(text)?"":text;
    internal static int Delay(long elapsed)=>elapsed<1000?150:elapsed<5000?350:1000;
}

internal readonly record struct ApplyRequest(ulong Character,uint Job,Guid Design,Guid Appearance,bool Manual,int Mode)
{
    internal bool Matches(ulong character,uint? job,int mode)=>Character==character&&Job==job&&Mode==mode;
    internal static bool NeedsApply(Guid outfit,Guid appearance,bool ledger,bool form)=>
        outfit!=Guid.Empty||appearance!=Guid.Empty||ledger||form;
}

internal static class GlamourerCommit
{
    internal static int Run(Func<int> apply,Action? rollback)
    {
        int code;
        try{code=apply();}
        catch{rollback?.Invoke();throw;}
        if(code!=0)rollback?.Invoke();
        return code;
    }
}

internal sealed class WardrobeApplyQueue
{
    internal ApplyRequest? Current {get;private set;}
    private long started,next;
    internal bool ShowProgress(long now)=>Current!=null&&now-started>=500;
    internal void Cancel()=>Current=null;
    internal ApplyOutcome Run(ApplyRequest request,long now,Func<string> attempt,out string error)
    {
        error="";
        if(Current!=request){Current=request;started=now;next=now;}
        if(now-started>=60000)
        {
            Cancel();
            error="Appearance preparation timed out. Check Aetherform’s download status and try again.";
            return ApplyOutcome.TimedOut;
        }
        if(now<next)return ApplyOutcome.Pending;
        try{error=attempt();}
        catch{Cancel();throw;}
        if(FormReply.Pending(error))
        {
            next=now+FormReply.Delay(now-started);
            error="";
            return ApplyOutcome.Pending;
        }
        Cancel();
        return error.Length==0?ApplyOutcome.Applied:ApplyOutcome.Failed;
    }
}
