using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    internal void OpenSettings(){layout.ShowSettings();IsOpen=true;BringToFront();}
    private void LoadRestrictions()
    {
        var settings=saved["OwnershipRestrictions"] as JObject;
        ownership.SetRestrictions(new(settings?.Value<bool?>("Store")??false,settings?.Value<bool?>("Events")??false,
            settings?.Value<bool?>("PvP")??true,settings?.Value<bool?>("Other")??true,
            settings?.Value<bool?>("AllowMarketable")??false,settings?.Value<bool?>("AllowCompletedDuties")??false));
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
