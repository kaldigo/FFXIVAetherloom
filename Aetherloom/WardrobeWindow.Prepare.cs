using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private bool preparingOptions;
    private long nextPrepareCheck,nextMigrationCheck;
    private readonly Dictionary<Guid,(int Attempts,long RetryAt)> migrationRetries=[];
    private string? migrationSession;
    private Guid automaticSource;

    // Aetherform owns the migration marker. Wait for both plugins and the
    // local character, independent of whether the editor has been opened.
    private void MigrateAppearances(long now)
    {
        if(now<nextMigrationCheck||preparingOptions||!LocalReady||!HasCharacter)return;
        nextMigrationCheck=now+5000;
        try
        {
            var endpoint=plugin.GetIpcSubscriber<string,string>("Aetherform.PrepareAppearanceOptions.V1");
            if(!endpoint.HasFunction)return;
            var response=JObject.Parse(endpoint.InvokeFunc("migration"));
            if(!response.Value<bool>("ready")||!Guid.TryParse(response.Value<string>("source"),out var id))return;
            var session=response.Value<string>("session");
            if(session!=migrationSession){migrationRetries.Clear();migrationSession=session;}
            if(!response.Value<bool>("needed")){migrationRetries.Remove(id);return;}
            var (attempts,retryAt)=migrationRetries.GetValueOrDefault(id);
            if(attempts>=3||now<retryAt)return;
            automaticSource=id;
            migrationRetries[id]=(attempts+1,now+15000L*(attempts+1));
            PrepareOptions(false,true);
        }
        catch(Exception ex){prepareMessage=ex.GetBaseException().Message;}
    }
    private string prepareMessage="";
    private int ignoredMorphs;
    private long editRevision,preparingRevision;
    public bool PreparingOptions=>preparingOptions;
    public string PrepareMessage=>prepareMessage+(ignoredMorphs>0?$" {ignoredMorphs} legacy outfit morph overrides retained but ignored. Select them in Appearance.":"");
    public void PrepareOptions(bool dry)=>PrepareOptions(dry,false);
    private void PrepareOptions(bool dry,bool automatic)
    {
        try
        {
            if(preparingOptions)
            {
                if(automaticSource!=Guid.Empty)migrationRetries[automaticSource]=(3,long.MaxValue);
                SendPreparation("cancel");return;
            }
            if(!automatic)automaticSource=Guid.Empty;
            if(!LocalReady||!HasCharacter){prepareMessage="Wait for your character and library.";return;}
            if(!dry&&!automatic)saves.Flush(Snapshot,PublishSnapshot);
            preparingRevision=editRevision;
            ignoredMorphs=Plans.Properties().Select(p=>p.Value).OfType<JObject>().Count(p=>
                !WardrobeAppearance.IsPreset(p)&&p["Aetherform"]?[AppearanceDiscovery.Morph]!=null);
            var states=new Dictionary<string,JObject>();
            foreach(var (preset,plan) in AppearanceDiscovery.Requests(Plans,SkinBaking))
            {
                var state=ResolveForm(plan,preset);
                if(!state.Properties().Any(p=>!p.Name.StartsWith('$')))continue;
                var ordered=new JObject(state.Properties().OrderBy(p=>p.Name,StringComparer.Ordinal));
                states.TryAdd(ordered.ToString(Formatting.None),ordered);
            }
            if(states.Count==0)
            {
                if(automatic)migrationRetries[automaticSource]=(3,long.MaxValue);
                else Message=prepareMessage="No Aetherform settings to prepare.";
                return;
            }
            SendPreparation(JsonConvert.SerializeObject(new {dry,states=states.Values}));
        }
        catch(Exception ex){preparingOptions=false;Message=prepareMessage=ex.GetBaseException().Message;}
    }
    private void SendPreparation(string request)
    {
        var endpoint=plugin.GetIpcSubscriber<string,string>("Aetherform.PrepareAppearanceOptions.V1");
        if(!endpoint.HasFunction)
        {
            preparingOptions=false;
            Message=prepareMessage=request=="status"?"Preparation disconnected. Check Aetherform.":"Aetherform preparation unavailable. Local editing and autosave remain available.";
            return;
        }
        var result=JObject.Parse(endpoint.InvokeFunc(request));
        preparingOptions=result.Value<bool>("busy");
        prepareMessage=result.Value<string>("message")??"";
        if(editRevision!=preparingRevision)prepareMessage+=" Newer edits need Save.";
        if(!preparingOptions)Message=PrepareMessage;
    }
    private void PollPreparation(long now)
    {
        if(!preparingOptions||now<nextPrepareCheck)return;
        nextPrepareCheck=now+250;
        try{SendPreparation("status");}
        catch(Exception ex){preparingOptions=false;prepareMessage=ex.GetBaseException().Message;}
    }
}
