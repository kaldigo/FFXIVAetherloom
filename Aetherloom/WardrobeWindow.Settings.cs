using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private JObject? globalAppearanceSnapshot,globalAppearanceDraft;
    public string GlobalAppearanceStatus {get;private set;}="";
    public bool GlobalAppearanceDirty=>globalAppearanceDraft!=null&&globalAppearanceSnapshot!=null&&!JToken.DeepEquals(globalAppearanceDraft,WardrobeFormState.GlobalValues(globalAppearanceSnapshot));
    public IEnumerable<WardrobeSetting> GlobalAppearanceSettings
    {
        get
        {
            form??=new(plugin);
            if(globalAppearanceDraft==null)
            {
                globalAppearanceSnapshot=form.GlobalAppearance();
                if(globalAppearanceSnapshot.Count==0)return [];
                if(globalAppearanceSnapshot.Value<bool?>("CollectionTargets")!=true){GlobalAppearanceStatus="Update Aetherform to select appearance collections.";return [];}
                globalAppearanceDraft=WardrobeFormState.GlobalValues(globalAppearanceSnapshot);
            }
            var labels=(globalAppearanceSnapshot?["Collections"] as JArray??new()).OfType<JObject>().Where(c=>c.Value<string>("Id") is {Length:>0}).ToDictionary(c=>c.Value<string>("Id")!,c=>c.Value<string>("Name")??c.Value<string>("Id")!);
            foreach(string id in new[]{"Tails","Ears"}.SelectMany(key=>WardrobeFormState.CollectionValues(globalAppearanceDraft.Value<string>(key)??"[]")))
                labels.TryAdd(id,"Unavailable collection ("+id[..Math.Min(8,id.Length)]+")");
            return new[]{("Tails","Better Miqo’te tails"),("Ears","Replacement ears")}.Select(pair=>new WardrobeSetting(pair.Item1,pair.Item2,"Global appearance","MultiChoice",globalAppearanceDraft.Value<string>(pair.Item1)??"[]",labels.Keys.ToArray(),ChoiceLabels:labels));
        }
    }
    public void SetGlobalAppearance(string key,string value)
    {
        if(globalAppearanceDraft==null||key is not ("Tails" or "Ears" or "ReplacementEars"))return;
        globalAppearanceDraft[key]=key=="ReplacementEars"?(value=="Replacement"?"true":"false"):value;
        if(key=="Ears")globalAppearanceDraft["ReplacementEars"]="true";
    }
    public void ApplyGlobalAppearance()
    {
        if(globalAppearanceDraft==null||globalAppearanceSnapshot==null||form==null)return;
        GlobalAppearanceStatus=form.ApplyGlobals(globalAppearanceSnapshot.Value<string>("Revision")??"",globalAppearanceDraft);
        if(GlobalAppearanceStatus.Length>0)return;
        DiscardGlobalAppearance();formKey="";projection=null;
        if(appliedFormPlan!=null&&!ApplyFormPlan(appliedFormPlan,out var error))GlobalAppearanceStatus=error;
    }
    public void DiscardGlobalAppearance(){globalAppearanceSnapshot=globalAppearanceDraft=null;GlobalAppearanceStatus="";}
    internal void OpenSettings(){layout.ShowSettings();IsOpen=true;BringToFront();}
    private void LoadRestrictions()
    {
        var settings=saved["OwnershipRestrictions"] as JObject;
        ownership.SetRestrictions(new(settings?.Value<bool?>("Store")??false,settings?.Value<bool?>("Events")??false,
            settings?.Value<bool?>("PvP")??true,settings?.Value<bool?>("Other")??true,
            settings?.Value<bool?>("AllowMarketable")??false,settings?.Value<bool?>("AllowCompletedDuties")??false,
            settings?.Value<bool?>("AllowPastPvPSeries")??false));
    }
    public bool RequireOwnership(string source)=>ownership.Restrictions.Requires(source);
    public void SetRequireOwnership(string source,bool required)
    {
        var updated=ownership.Restrictions.With(source,required);
        if(updated==ownership.Restrictions)return;
        if(!EditLibrary(doc=>doc["OwnershipRestrictions"]=JObject.FromObject(updated)))return;
        ownership.SetRestrictions(updated);
        ModeRevision++;followedEquipment=pendingEquipment=null;
    }
    public bool CanExport=>LocalReady;
    public string ExportStatus {get;private set;}="";
    public void ExportGear(bool missing)
    {
        try
        {
            if(missing && !HasCharacter){Message="Log in to export missing gear for your character.";return;}
            var sheet=data.GetExcelSheet<Item>();
            var items=WardrobeExport.Items(GetDesignItemIds(),id=>
            {
                if(!sheet.TryGetRow(id,out var item))return null;
                var slot=Gear.Concat(Accessories).FirstOrDefault(key=>WardrobeImportData.Fits(item.EquipSlotCategory.Value,key))??"Gear";
                return new(id,item.Name.ExtractText(),Labels.GetValueOrDefault(slot,slot),ownership.PhysicalAvailability(id));
            },missing);
            ImGui.SetClipboardText(WardrobeExport.Text(items));
            int unknown=items.Count(item=>item.Ownership=="Unconfirmed");
            ExportStatus=$"Copied {items.Length} unique items to the clipboard."+(unknown>0?$" {unknown} have unconfirmed ownership in the cache.":"");
        }
        catch(Exception ex){Message="Could not export wardrobe items: "+ex.Message;}
    }
}
