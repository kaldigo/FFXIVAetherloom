using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace Aetherloom;

internal sealed record PreviewMod(bool Enabled,int Priority,Dictionary<string,List<string>> Options);
internal interface IPreviewCollectionApi
{
    Guid Source();
    Dictionary<string,PreviewMod> Settings(Guid source);
    Guid Create();
    void Set(Guid target,string mod,PreviewMod settings);
    void Assign(Guid target,int actor);
    int Delete(Guid target);
}

// Collection settings only: never copy files, modify the source collection, or
// parent the preview to the player (Glamourer resolves that as the same identity).
internal sealed class PreviewCollection:IDisposable
{
    private static readonly HashSet<Guid> ActiveOwners=[];
    private sealed record Journal(int ProcessId,long Started,Guid Owner,Guid[] Collections);
    private readonly IPreviewCollectionApi api;
    private readonly string directory,journal;
    private readonly Guid owner=Guid.NewGuid();
    private readonly HashSet<Guid> owned=[];
    private readonly Action<string> warn;
    private readonly Func<int,long,bool> alive;
    private readonly int pid=Environment.ProcessId;
    private readonly long started=Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks;
    private Guid active;
    private string signature="";
    private long nextRecovery;

    internal PreviewCollection(IPreviewCollectionApi api,string directory,Action<string> warn,Func<int,long,bool>? alive=null)
    {
        this.api=api;this.directory=directory;this.warn=warn;this.alive=alive??IsAlive;
        journal=Path.Combine(directory,$"aetherloom-preview-{owner:N}.json");
        ActiveOwners.Add(owner);
        Recover();
    }
    private static bool IsAlive(int pid,long started)
    {
        try {using var process=Process.GetProcessById(pid);return process.StartTime.ToUniversalTime().Ticks==started;}
        catch(ArgumentException){return false;}
        catch(InvalidOperationException){return false;}
        catch(System.ComponentModel.Win32Exception){return true;} // Cannot prove that another client exited.
    }
    private void Save()
    {
        if(owned.Count==0){File.Delete(journal);return;}
        Directory.CreateDirectory(directory);
        string staging=journal+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            File.WriteAllText(staging,JsonSerializer.Serialize(new Journal(pid,started,owner,owned.Order().ToArray())));
            File.Move(staging,journal,true);
        }
        finally {if(File.Exists(staging))File.Delete(staging);}
    }
    private bool Delete(Guid id)
    {
        try
        {
            int code=api.Delete(id);
            if(code is 0 or 1 or 2)return true; // Success, unchanged, or already gone after a Penumbra restart.
            warn($"Preview collection {id} cleanup returned {code}; retained for retry.");
        }
        catch(Exception ex){warn($"Preview collection {id} cleanup will retry: {ex.Message}");}
        return false;
    }
    internal void Recover()
    {
        if(Environment.TickCount64<nextRecovery)return;
        nextRecovery=Environment.TickCount64+5000;
        if(!Directory.Exists(directory))return;
        string[] files;
        try{files=Directory.GetFiles(directory,"aetherloom-preview-*.json");}
        catch(Exception ex){warn("Preview recovery could not inspect journals: "+ex.Message);return;}
        foreach(string file in files)
        {
            if(file==journal)continue;
            try
            {
                var saved=JsonSerializer.Deserialize<Journal>(File.ReadAllText(file));
                if(saved==null || saved.Owner==Guid.Empty || Path.GetFileName(file)!=$"aetherloom-preview-{saved.Owner:N}.json"
                    || saved.Collections==null || saved.Collections.Any(id=>id==Guid.Empty))continue;
                if(saved.ProcessId==pid && saved.Started==started ? ActiveOwners.Contains(saved.Owner) : alive(saved.ProcessId,saved.Started))continue;
                // Repeating successful deletes is safe; leave the full journal if any failed.
                bool cleared=true;
                foreach(var id in saved.Collections.Distinct())cleared=Delete(id)&&cleared;
                if(cleared)File.Delete(file);
            }
            catch(Exception ex){warn("Preview recovery retained journal for retry: "+ex.Message);}
        }
    }
    internal void Release()
    {
        active=Guid.Empty;signature="";
        foreach(var id in owned.ToArray())if(Delete(id))owned.Remove(id);
        try{Save();}catch(Exception ex){warn("Could not save preview cleanup journal: "+ex.Message);}
    }
    public void Dispose(){Release();ActiveOwners.Remove(owner);}
    private static string Signature(Guid source,Dictionary<string,PreviewMod> settings)=>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Source=source,
            Mods=settings.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new
            {
                Mod=p.Key,p.Value.Enabled,p.Value.Priority,
                Options=p.Value.Options.OrderBy(o=>o.Key,StringComparer.Ordinal).ToArray(),
            }),
        })));
    internal string Ensure(int actor)
    {
        if(actor is <200 or >=440)return "Refusing a preview collection for a live or portrait actor.";
        try
        {
            Recover();
            var source=api.Source();
            var settings=api.Settings(source);
            var next=Signature(source,settings);
            if(active==Guid.Empty || signature!=next)
            {
                Release();
                if(owned.Count>0)return "Waiting for cleanup of the previous preview collection.";
                var target=api.Create();
                if(target==Guid.Empty || target==source)throw new InvalidDataException("Penumbra returned an unsafe preview collection.");
                owned.Add(target);
                Save(); // Journal ownership before writing settings or assigning the actor.
                foreach(var (mod,value) in settings)api.Set(target,mod,value);
                active=target;signature=next;
            }
            api.Assign(active,actor);
            return "";
        }
        catch(Exception ex)
        {
            Release();
            return "Isolated preview collection unavailable: "+ex.Message;
        }
    }
}
