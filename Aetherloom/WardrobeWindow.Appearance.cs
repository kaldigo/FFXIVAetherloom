using System.IO;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private WardrobeFormClient? form;
    private WardrobeSetting[] settingsSnapshot=[];
    private ulong formCharacter;
    private long nextFormRefresh;
    private JObject? gearPreview;
    private bool appearanceMigration;
    public bool AppearanceMode
    {
        get=>saved.Value<bool>("AppearanceMode");
        set
        {
            if(value==AppearanceMode)return;
            EndGearPreview();saved[AppearanceMode?"LastAppearance":"LastOutfit"]=Selected.ToString();
            saved["AppearanceMode"]=value;MigrateAppearanceBases();
            var last=WardrobeAppearance.Id(saved[value?"LastAppearance":"LastOutfit"]);
            Select(last is {} id && library.ContainsKey(id)&&IsAppearance(id)==value?id:Designs.OrderBy(d=>d.Name).Select(d=>d.Id).FirstOrDefault());
            ruleNotes.Clear();Write();
        }
    }
    private bool IsAppearance(Guid id)=>WardrobeAppearance.IsPreset(Plans[id.ToString()] as JObject);
    private JObject AppearanceCharacter
    {
        get
        {
            var all=(JObject)(saved["AppearanceCharacters"]??=new JObject());
            return (JObject)(all[ownership.Character.ToString()]??=new JObject());
        }
    }
    private Guid? EffectiveAppearance(JObject? plan)=>WardrobeAppearance.Resolve(plan,AppearanceCharacter,AssignmentMode,
        HasCharacter?locations.Current(client.TerritoryType,client.MapId):[],
        objects.LocalPlayer is {} player?locations.JobChain(player.ClassJob.RowId):[],IsAppearance);
    public string AppearanceContext=>EffectiveAppearance(AppearanceMode?null:design) is {} id
        ?library.GetValueOrDefault(id)?.Name??"Appearance unavailable":"Actual game appearance";
    public bool FurPattern=>AppearanceMode&&CurrentAppearanceRace()==7;
    public string AppearanceSummary=>(new[]{"Unknown","Hyur","Elezen","Lalafell","Miqo'te","Roegadyn","Au Ra","Hrothgar","Viera"}.ElementAtOrDefault(CurrentAppearanceRace())??"Unknown")+" · "+(Style("Gender")==1?"Female":"Male");
    private JObject EffectiveForm(JObject plan)
    {
        var preset=WardrobeAppearance.IsPreset(plan)?plan:EffectiveAppearance(plan) is {} id?Plans[id.ToString()] as JObject:null;
        return ResolveForm(plan,preset);
    }
    private JObject ResolveForm(JObject plan,JObject? preset)
    {
        var result=AppearanceDiscovery.Settings(preset,plan);
        WardrobeFormState.RemoveLegacy(result);
        if(result.Count>0)result["$race"]=((preset?["Customize"]?["Race"]?.Value<int>("Value"))??(plan["Customize"]?["Race"]?.Value<int>("Value"))??VisibleRace()).ToString();
        if(result.Properties().Any(k=>k.Name.StartsWith("shape:",StringComparison.Ordinal)) || preset?["Customize"]?["Gender"]!=null || plan["Customize"]?["Gender"]!=null)
        {
            var visible=CaptureAppearance();
            foreach(var field in new[]{"Gender","Clan"})
                result["$"+field.ToLowerInvariant()]=(preset?["Customize"]?[field]?.Value<int>("Value")??plan["Customize"]?[field]?.Value<int>("Value")??visible[field]?.Value<int>("Value")??-1).ToString();
        }
        if(result.Properties().Any(p=>!p.Name.StartsWith('$'))&&SkinBaking)
            AppearanceDiscovery.SkinInputs(result,preset,plan);
        return result;
    }
    private bool SkinBaking=>(form??=new(plugin)).Capabilities().Value<bool?>("SkinBaking")==true;
    private void IndexAppearanceBases()
    {
        bases.Clear();foreach(var entry in library.Values.Where(d=>IsAppearance(d.Id)))bases[entry.Id]=entry;
    }
    private void MigrateAppearanceBases()
    {
        if(!LocalReady || appearanceMigration)return;
        appearanceMigration=true;
        try
        {
            var candidate=(JObject)Document().DeepClone();
            if(!WardrobeAppearance.MigrateBases(candidate,GlamourerDesign))return;
            if(File.Exists(file) && !File.Exists(file+".pre-appearances.bak"))Aether.IO.AtomicFile.Copy(file,file+".pre-appearances.bak",overwrite:false);
            Commit(candidate);
        }
        finally{appearanceMigration=false;}
    }
    private unsafe JObject CaptureAppearance()
    {
        var result=new JObject();if(objects.LocalPlayer is not {} player)return result;
        var c=CharacterPreview.VisibleCustomize((Character*)player.Address);
        foreach(var (key,index,mask) in WardrobeBase.Appearance)result[key]=new JObject{["Value"]=c.Data[index]&mask,["Apply"]=true};
        return result;
    }
    public string AetherformStatus {get;private set;}="Aetherform integration is unavailable.";
    private JObject FormState=>design["Aetherform"] as JObject??new();
    private void RefreshForm()
    {
        form??=new(plugin);
        CheckCharacter();
        if(Environment.TickCount64<nextFormRefresh)return;
        nextFormRefresh=Environment.TickCount64+1200;
        var effective=EffectiveForm(design);
        var query=(JObject)effective.DeepClone();
        query["$race"]=CurrentAppearanceRace().ToString();
        var visible=CaptureAppearance();
        foreach(var field in new[]{"Gender","Clan"})
            query["$"+field.ToLowerInvariant()]??=((AppearanceMode?Look[field]?.Value<int>("Value"):null)??visible[field]?.Value<int>("Value")??-1).ToString();
        var next=form.Options(query);
        AetherformStatus=FormReply.VisibleStatus(form.Status);
        overlayCatalogue=form.OverlayLists?form.OverlayCatalogue(effective):new();
        overlayDefinitions=overlayCatalogue["Definitions"]?.ToObject<WardrobeOverlayDefinition[]>()??[];
        overlayRows=WardrobeOverlays.Rows(effective,overlayCatalogue["Rows"]?.ToObject<WardrobeOverlayRow[]>()??[],overlayDefinitions);
        settingsSnapshot=next["Settings"]?.ToObject<WardrobeSetting[]>()??[];
    }
    public IEnumerable<WardrobeSetting> AppearanceSettings(bool shape)
    {
        RefreshForm();
        int race=CurrentAppearanceRace();
        var state=FormState;
        return settingsSnapshot.Where(s=>WardrobeAppearance.VisibleSetting(s.Key) && (AppearanceMode||s.Key!=AppearanceDiscovery.Morph) && (shape?s.Group=="Body shape":s.Group!="Body shape") &&
            (s.Race==0 || !AppearanceMode&&LinkedBase==null || race==s.Race)).Select(s=>s with{Applied=AppearanceMode||state.ContainsKey(s.Key)});
    }
    private unsafe int VisibleRace()=>objects.LocalPlayer is {} player?CharacterPreview.VisibleCustomize((Character*)player.Address).Race:0;
    public int AppearanceRace=>CurrentAppearanceRace();
    private int CurrentAppearanceRace()
    {
        JObject? look=AppearanceMode?Look:EffectiveAppearance(design) is {} id?Plans[id.ToString()]?["Customize"] as JObject:null;
        return look?["Race"]?.Value<int>("Value")??(look?["Clan"]?.Value<int>("Value") is {} clan?(clan+1)/2:VisibleRace());
    }
    public IEnumerable<WardrobeSetting> GearSettings(uint item)
    {
        if(WardrobeWeapons.IsEmptyItem(item)){GearConfigurationStatus="Choose an item to see its refit settings.";return [];}
        form??=new(plugin);var options=form.Options(EffectiveForm(design),item);GearConfigurationStatus=FormReply.VisibleStatus(options.Value<string>("Status")??form.Status);
        return options["Settings"]?.ToObject<WardrobeSetting[]>()??[];
    }
    public string GearConfigurationStatus {get;private set;}="Choose an item to see its refit settings.";
    public bool? GearCrest(string slot,uint item)
        =>WardrobeCrests.Bit(slot)!=0 && data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow(item,out var gear) && gear.IsCrestWorthy
            ?Entry(slot).Value<ulong>("ItemId")==item && Entry(slot).Value<bool>("Crest"):null;
    public IReadOnlyDictionary<string,string> SavedGearSettings(uint item)=>design["GearSettings"]?[item.ToString()]?.ToObject<Dictionary<string,string>>()??new();
    public void SetFormOverride(string key,bool applied)
    {
        if(!AppearanceMode&&key==AppearanceDiscovery.Morph)return;
        if(applied)
        {
            var setting=AppearanceSettings(false).Concat(AppearanceSettings(true)).FirstOrDefault(s=>s.Key==key);
            if(setting!=null)SetFormSetting(key,setting.Value);
        }
        else if(design["Aetherform"] is JObject settings){settings.Remove(key);nextFormRefresh=0;Save();}
    }
    public void ClearFormSettings(){design.Remove("Aetherform");nextFormRefresh=0;Save();}
    public void SetFormSetting(string key,string value)
    {
        if(!AppearanceMode&&key==AppearanceDiscovery.Morph)return;
        if(key.StartsWith(WardrobeOverlays.Prefix,StringComparison.Ordinal)&&OverlayListSupported&&!FormState.ContainsKey(WardrobeOverlays.Order))
        {
            var rows=OverlayRows.ToArray();WardrobeOverlays.Snapshot((JObject)(design["Aetherform"]??=new JObject()),rows);
        }
        ((JObject)(design["Aetherform"]??=new JObject()))[key]=value;nextFormRefresh=0;Save();
    }
    private JObject? appliedFormPlan,appliedFormState;
    private string appliedFormSession="";
    private long nextFormReconnect;
    private bool ReconnectLiveForm(out string error)
    {
        error="";
        if(appliedFormPlan==null||Environment.TickCount64<nextFormReconnect)return true;
        nextFormReconnect=Environment.TickCount64+2000;
        form??=new(plugin);
        var session=form.Session;
        if(session.Length==0||session==appliedFormSession)return true;
        if(ApplyFormPlan(appliedFormPlan,out error)){InvalidateLivePreview();return true;}
        if(FormReply.Pending(error))nextFormReconnect=Environment.TickCount64+250;
        return false;
    }
    private bool ApplyFormPlan(JObject plan,out string error)
    {
        form??=new(plugin);
        var state=EffectiveForm(plan);
        bool success=form.Apply("Aetherloom.Live",0,state,plan["GearSettings"] as JObject??new(),out error);
        if(success)RememberForm(plan,state);
        return success;
    }
    private void RememberForm(JObject plan,JObject state)
    {
        appliedFormPlan=(JObject)plan.DeepClone();appliedFormState=state;appliedFormSession=form!.CachedSession;
    }
    private void ReleaseLiveForm()
    {
        appliedFormPlan=appliedFormState=null;appliedFormSession="";
        form?.Release("Aetherloom.Live");
    }
    internal void CloseForm()
    {
        applications.Cancel();
        try
        {
            var detach=plugin.GetIpcSubscriber<object?>("Aetherform.DetachAppearance.V1");
            if(detach.HasAction)detach.InvokeAction();else ReleaseLiveForm();
        }
        catch(Dalamud.Plugin.Ipc.Exceptions.IpcError){ReleaseLiveForm();}
    }
    internal void DisposePreviewCollections()=>previewCollections?.Dispose();
    private int previewBindingActor=-1;
    private nint previewBindingAddress;
    private string previewBindingName="";
    private bool? previewParent;
    private string ConfigurePreviewForm(int actor,JObject outfit)
    {
        try
        {
            if(actor is <200 or >=440 || objects[actor] is not {} obj || !obj.Name.TextValue.StartsWith("Aetherloom Preview",StringComparison.Ordinal))
                return "Refusing to bind an unowned or portrait-only preview actor.";
            var state=outfit["Aetherform"] as JObject??new();var gear=outfit["GearSettings"] as JObject??new();
            form??=new(plugin);
            bool direct=!form.HasWardrobeApi || !form.NativeAppearance && !state.Properties().Any(p=>p.Name!="$race") && !gear.Properties().Any(p=>p.Value is JObject {Count:>0});
            var parentEndpoint=plugin.GetIpcSubscriber<int,int,int>("Penumbra.SetCutsceneParentIndex.V5");
            if(!parentEndpoint.HasFunction)return direct?"":"Penumbra is required for preview-only Aetherform settings.";
            if(previewParent!=direct || previewBindingActor!=actor || previewBindingAddress!=obj.Address)
            {
                form.Release("Aetherloom.Preview");
                previewCollections?.Release();
            }
            // A parent of 0 also aliases this actor to the player in Glamourer.
            // Reassert isolation after native reloads or a Penumbra restart too.
            int code=parentEndpoint.InvokeFunc(actor,-1);
            if(code is not (0 or 1))return "Penumbra preview parent binding failed (code "+code+").";
            previewBindingActor=actor;previewBindingAddress=obj.Address;previewBindingName=obj.Name.TextValue;previewParent=direct;
            if(direct)
            {
                return previewCollections?.Ensure(actor)??"The isolated preview collection is unavailable.";
            }
            form.Apply("Aetherloom.Preview",actor,state,gear,out var error);return error;
        }
        catch(Dalamud.Plugin.Ipc.Exceptions.IpcError ex){return "Penumbra preview binding unavailable: "+ex.Message;}
    }
    private void ReleasePreviewResources()
    {
        previewCollections?.Release();
        form?.Release("Aetherloom.Preview");
        try
        {
            if(previewBindingActor>=200 && objects[previewBindingActor] is {} obj && obj.Address==previewBindingAddress && obj.Name.TextValue==previewBindingName)
            {
                var endpoint=plugin.GetIpcSubscriber<int,int,int>("Penumbra.SetCutsceneParentIndex.V5");
                if(endpoint.HasFunction)endpoint.InvokeFunc(previewBindingActor,-1);
            }
        }
        catch(Dalamud.Plugin.Ipc.Exceptions.IpcError){ }
        previewBindingActor=-1;previewBindingAddress=0;previewBindingName="";previewParent=null;
    }
    private string InspectPreviewResources(int actor,nint model)
    {
        try
        {
            var expected=plugin.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(actor);
            var actual=plugin.GetIpcSubscriber<nint,(nint,(Guid,string))>("Penumbra.GetDrawObjectInfo.V5").InvokeFunc(model);
            return $"actor {actor}, expected collection {expected.Item3.Item1}, rendered collection {actual.Item2.Item1}, match={expected.Item1&&expected.Item3.Item1==actual.Item2.Item1}";
        }
        catch(Dalamud.Plugin.Ipc.Exceptions.IpcError ex){return ex.Message;}
    }
    public void ResetCharacter(){_=RevertAll();projection=null;}
    public void PreviewGear(string slot,uint item,IReadOnlyDictionary<string,string>? options)
    {
        var key=slot+":"+item+":"+(options==null?"":string.Join('|',options.Select(p=>p.Key+"="+p.Value)));
        if(gearPreview?.Value<string>("Key")==key)return;
        gearPreview=new JObject{["Key"]=key,["Slot"]=slot,["Item"]=item,["Options"]=JObject.FromObject(options??new Dictionary<string,string>())};
    }
    public void EndGearPreview(){gearPreview=null;}
    public void CommitGear(string slot,uint item,IReadOnlyDictionary<string,string> options)
    {
        SetItem(slot,item);
        if(GearCrest(slot,item)!=null && options.TryGetValue(WardrobeCrests.Option,out var crest))
        {Entry(slot)["Crest"]=crest=="true";Entry(slot)["ApplyCrest"]=true;}
        var refits=WardrobeCrests.RefitOptions(options);
        var settings=(JObject)(design["GearSettings"]??=new JObject());
        if(refits.Count>0)settings[item.ToString()]=JObject.FromObject(refits);else settings.Remove(item.ToString());
        if(settings.Count==0)design.Remove("GearSettings");Save();EndGearPreview();
    }
    private JObject? browserProjection;
    private JObject? browserSource,browserCandidate;
    private JObject? BrowserProjection()
    {
        if(gearPreview==null || projection==null)return null;
        if(ReferenceEquals(browserSource,projection)&&ReferenceEquals(browserCandidate,gearPreview))return browserProjection;
        browserSource=projection;browserCandidate=gearPreview;browserProjection=(JObject)projection.DeepClone();
        var slot=gearPreview.Value<string>("Slot")!;if(slot.StartsWith("MainHand"))slot="MainHand";if(slot.StartsWith("OffHand"))slot="OffHand";
        browserProjection["Equipment"]![slot]=new JObject{["ItemId"]=gearPreview["Item"]!.DeepClone(),["Apply"]=true};
        var options=gearPreview["Options"]!.ToObject<Dictionary<string,string>>()!;
        if(GearCrest(gearPreview.Value<string>("Slot")!,gearPreview.Value<uint>("Item"))!=null && options.TryGetValue(WardrobeCrests.Option,out var crest))
        {browserProjection["Equipment"]![slot]!["Crest"]=crest=="true";browserProjection["Equipment"]![slot]!["ApplyCrest"]=true;}
        var refits=WardrobeCrests.RefitOptions(options);
        var settings=(JObject)(browserProjection["GearSettings"]??=new JObject());
        if(refits.Count>0)settings[gearPreview["Item"]!.ToString()]=JObject.FromObject(refits);else settings.Remove(gearPreview["Item"]!.ToString());
        return browserProjection;
    }
}
