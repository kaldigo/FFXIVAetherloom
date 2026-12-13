using Aetherloom;
using System.Text.Json;

static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
string root=Path.Combine(Path.GetTempPath(),"aetherloom-preview-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var api=new Api();var warnings=new List<string>();
    using(var preview=new PreviewCollection(api,root,warnings.Add))
    {
        Check(preview.Ensure(0).Length>0 && api.Created==0,"Live player accepted as a preview target.");
        Check(preview.Ensure(444).Length>0 && api.Created==0,"Portrait actor accepted as a preview target.");
        Check(preview.Ensure(200)=="","Initial preview failed.");
        var first=api.Assigned;
        Check(first!=api.SourceId && api.Values[first]["Body"].Priority==123 && !api.Values[first]["Disabled"].Enabled,
            "Effective priorities or disabled state were not preserved.");
        Check(api.Values[first]["Body"].Options["Shape"].SequenceEqual(new[]{"Selected"}),"Effective mod options changed.");
        Check(Directory.GetFiles(root,"aetherloom-preview-*.json").Length==1,"Collection ownership was not journalled.");
        Check(preview.Ensure(200)=="" && api.Created==1,"Unchanged preview recreated its collection.");
        api.Options["Body"]=new(true,456,new(){["Shape"]=["Changed"]});
        Check(preview.Ensure(200)=="" && api.Created==2 && api.Deleted.Contains(first),"Updated player settings did not replace and clean the old snapshot.");
        Check(api.Options["Body"].Options["Shape"].Single()=="Changed","Player settings were modified.");
        var second=api.Assigned;api.SourceId=Guid.NewGuid();
        Check(preview.Ensure(202)=="" && api.Deleted.Contains(second),"Character collection switch retained the wrong settings.");
        api.FailDelete=true;preview.Release();
        Check(Directory.GetFiles(root,"aetherloom-preview-*.json").Length==1 && warnings.Count>0,"Failed cleanup lost its recovery journal.");
        int created=api.Created;
        Check(preview.Ensure(200).Length>0 && api.Created==created,"Failed cleanup accumulated more collections.");
        api.FailDelete=false;preview.Release();preview.Release();
        Check(Directory.GetFiles(root,"aetherloom-preview-*.json").Length==0 && api.Values.Count==0,"Close or repeated close leaked resources.");
        api.FailSet=true;
        Check(preview.Ensure(200).Length>0 && api.Values.Count==0 && !Directory.GetFiles(root,"aetherloom-preview-*.json").Any(),"Partial configuration leaked a collection.");
        api.FailSet=false;api.FailAssign=true;
        Check(preview.Ensure(200).Length>0 && api.Values.Count==0,"Assignment failure leaked a collection.");
        api.FailAssign=false;
        Check(preview.Ensure(200)=="","Could not recover after failed configuration.");
        api.Values.Clear(); // Penumbra restarted; collection no longer exists.
        Check(preview.Ensure(200).Length>0 && !Directory.GetFiles(root,"aetherloom-preview-*.json").Any(),"Restart left stale collection ownership behind.");
        Check(preview.Ensure(200)=="","Restart could not create a replacement preview.");
    }
    Check(api.Values.Count==0 && Directory.GetFiles(root).Length==0,"Plugin unload left preview resources behind.");

    // Recover only journalled IDs from exited sessions, never other clients.
    var stale=Guid.NewGuid();api.Values[stale]=new();var owner=Guid.NewGuid();
    string file=Path.Combine(root,$"aetherloom-preview-{owner:N}.json");
    File.WriteAllText(file,JsonSerializer.Serialize(new{ProcessId=int.MaxValue,Started=1L,Owner=owner,Collections=new[]{stale}}));
    using(var preview=new PreviewCollection(api,root,warnings.Add))
        Check(!api.Values.ContainsKey(stale)&&!File.Exists(file),"Crash recovery did not remove its exact owned collection.");
    var other=Guid.NewGuid();api.Values[other]=new();owner=Guid.NewGuid();
    file=Path.Combine(root,$"aetherloom-preview-{owner:N}.json");
    File.WriteAllText(file,JsonSerializer.Serialize(new{ProcessId=int.MaxValue,Started=1L,Owner=owner,Collections=new[]{other}}));
    using(var preview=new PreviewCollection(api,root,warnings.Add,(_,_)=>true))
        Check(api.Values.ContainsKey(other)&&File.Exists(file),"Recovery deleted resources belonging to another active client.");
    api.Values.Clear();File.Delete(file);
    // Failed deletion must also survive plugin reload within the same process.
    var failed=new PreviewCollection(api,root,warnings.Add);Check(failed.Ensure(200)=="","Reload fixture failed.");
    api.FailDelete=true;failed.Dispose();api.FailDelete=false;
    using(var recovered=new PreviewCollection(api,root,warnings.Add))
        Check(api.Values.Count==0 && !Directory.GetFiles(root).Any(),"Same-process reload did not recover a failed cleanup.");
    Console.WriteLine("Preview collection isolation, effective settings, refresh, failure rollback, restart, close, unload and journal recovery checks passed.");
}
finally {Directory.Delete(root,true);}

sealed class Api:IPreviewCollectionApi
{
    public Guid SourceId=Guid.NewGuid(),Assigned;
    public int Created;
    public bool FailDelete,FailSet,FailAssign;
    public HashSet<Guid> Deleted=[];
    public Dictionary<Guid,Dictionary<string,PreviewMod>> Values=[];
    public Dictionary<string,PreviewMod> Options=new()
    {
        ["Body"]=new(true,123,new(){["Shape"]=["Selected"]}),
        ["Disabled"]=new(false,-4,new()),
    };
    public Guid Source()=>SourceId;
    public Dictionary<string,PreviewMod> Settings(Guid id)=>Options;
    public Guid Create(){Created++;var id=Guid.NewGuid();Values[id]=new();return id;}
    public void Set(Guid target,string mod,PreviewMod settings)
    {
        if(target==SourceId)throw new Exception("Player collection was modified.");
        if(FailSet)throw new Exception("Injected set failure.");
        Values[target][mod]=settings;
    }
    public void Assign(Guid target,int actor)
    {
        if(actor is <200 or >=440 || FailAssign || !Values.ContainsKey(target))throw new Exception("Assignment rejected.");
        Assigned=target;
    }
    public int Delete(Guid target)
    {
        if(target==SourceId)throw new Exception("Player collection was deleted.");
        if(FailDelete)return 255;
        Deleted.Add(target);return Values.Remove(target)?0:2;
    }
}
