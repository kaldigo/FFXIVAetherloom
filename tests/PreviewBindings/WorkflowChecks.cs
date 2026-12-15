using Aetherloom;
using Newtonsoft.Json.Linq;

internal static class WorkflowChecks
{
    private static void Check(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
    }
    internal static void Run()
    {
        var queue=new WardrobeApplyQueue();
        var first=new ApplyRequest(11,12,Guid.NewGuid(),Guid.Empty,true,1);
        var second=first with{Design=Guid.NewGuid()};
        const string preparing="Preparing appearance resources…";
        int calls=0;
        string TryApply()=>++calls<3?preparing:"";
        Check(queue.Run(first,0,TryApply,out var error)==ApplyOutcome.Pending&&error==""&&!queue.ShowProgress(100),"Pending escaped to chat");
        Check(queue.Run(first,10,TryApply,out _)==ApplyOutcome.Pending&&calls==1,"Retried too soon");
        Check(queue.Run(first,300,TryApply,out _)==ApplyOutcome.Pending&&queue.ShowProgress(600),"Missing delayed progress");
        Check(queue.Run(first,600,TryApply,out _)==ApplyOutcome.Applied&&calls==3&&queue.Current==null,"One click did not finish");
        queue.Run(first,700,()=>preparing,out _);
        Check(queue.Run(second,701,()=>"",out _)==ApplyOutcome.Applied&&queue.Current==null,"Old application survived supersession");
        Check(!first.Matches(22,12,1)&&!first.Matches(11,13,1)&&!first.Matches(11,12,2),"Stale character, job or mode accepted");
        Check(ApplyRequest.NeedsApply(Guid.Empty,Guid.NewGuid(),false,false)&&!ApplyRequest.NeedsApply(Guid.Empty,Guid.Empty,false,false),"Appearance-only assignment skipped");
        queue.Run(first,1000,()=>preparing,out _);
        Check(queue.Run(first,61000,()=>preparing,out error)==ApplyOutcome.TimedOut&&error.Length>0&&queue.Current==null,"Timeout left a pending request");
        Check(queue.Run(second,62000,()=>"Rejected",out error)==ApplyOutcome.Failed&&error=="Rejected","Permanent error hidden");
        int restored=0;
        Check(GlamourerCommit.Run(()=>0,()=>restored++)==0&&restored==0,"Rolled back successful application");
        Check(GlamourerCommit.Run(()=>5,()=>restored++)==5&&restored==1,"Failed application did not restore");
        try{GlamourerCommit.Run(()=>throw new IOException(),()=>restored++);}catch(IOException){}
        Check(restored==2,"Thrown IPC error did not restore");
        Check(FormReply.VisibleStatus("Preparing appearance resources\u2026")==""&&
            FormReply.VisibleStatus("Provider unavailable.")=="Provider unavailable.","Editor status filtering");
        Console.WriteLine("Quiet retries, supersession, character isolation, appearance-only assignments, timeout and rollback passed.");

        var saves=new WardrobeSaves();
        var doc=new JObject{["v"]=1};
        var published=new List<int>();
        void Publish(JObject snapshot)=>published.Add(snapshot.Value<int>("v"));
        saves.Changed(0);saves.Changed(100);saves.Tick(300,()=>doc,Publish);
        Check(published.Count==0,"Edit debounce failed");
        saves.Tick(400,()=>doc,Publish);
        doc["v"]=2;saves.Changed(401);saves.Flush(()=>doc,Publish);
        Check(published.SequenceEqual([1,2]),"Out-of-order save or shared mutable snapshot");
        saves.Changed(500);saves.Tick(800,()=>doc,_=>throw new IOException());
        doc["v"]=3;saves.Flush(()=>doc,Publish);
        Check(published.SequenceEqual([1,2,3]),"Final flush lost edits after failure");

        var import=new WardrobeImport();
        import.Folders.Add("/Gear");
        for(int i=0;i<100;i++)import.Plates.Add(new(Guid.NewGuid(),"Plate "+i,"/Gear",[],new()));
        var candidate=JObject.Parse("{Plans:{},Folders:[]}");
        Check(ImportBatch.Merge(candidate,import,"[AL] Glamaholic",true).Created==100,"Incomplete batch");
        Check(!ImportBatch.Merge(candidate,import,"[AL] Glamaholic",true).Changed,"Repeated import duplicated plans");
        bool rejected=false;
        try{ImportBatch.Merge(candidate,import,"[AL] Missing",false);}catch(InvalidDataException){rejected=true;}
        Check(rejected,"Missing import target was recreated");
        Console.WriteLine("Debounced save ordering, flush recovery, batch import and duplicate protection passed.");
    }
}
