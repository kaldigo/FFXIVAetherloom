using FFXIVClientStructs.FFXIV.Client.Game;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    internal bool HasAppliedFields=>CharacterSettings["AppliedFields"] is JObject {Count:>0};
    private static unsafe JObject? Equipped(int index)
    {
        var manager=InventoryManager.Instance();if(manager==null)return null;
        var bag=manager->GetInventoryContainer(InventoryType.EquippedItems);
        if(bag==null || !bag->IsLoaded || bag->Size<=index)return null;
        var item=bag->GetInventorySlot(index);if(item==null)return null;
        return new JObject{["Worn"]=item->ItemId!=0,["ItemId"]=item->ItemId==0?0:item->GlamourId!=0?item->GlamourId:item->ItemId,["Stain"]=item->Stains[0],["Stain2"]=item->Stains[1]};
    }

    private string? followedEquipment, pendingEquipment;
    private ulong equipmentCharacter;
    private JObject[]? ReadEquipped()
    {
        var slots=new JObject[WardrobeApplication.EquippedSlots.Length];
        for(int i=0;i<slots.Length;i++)
        {
            if(WardrobeApplication.EquippedSlots[i]==""){slots[i]=new();continue;}
            if(Equipped(i) is not {} item)return null;
            slots[i]=item;
        }
        var main=slots[0].Value<uint>("ItemId");
        if(data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow(main,out var weapon))
            slots[1]=WardrobeWeapons.EffectiveOffHand(slots[0],slots[1],weapon.ItemUICategory.RowId,weapon.ModelSub!=0);
        return slots;
    }
    private static string EquipmentSignature(JObject[] items)
        =>string.Join(";",items.Select(item=>$"{item.Value<bool>("Worn")}:{item.Value<uint>("ItemId")}:{item.Value<byte>("Stain")}:{item.Value<byte>("Stain2")}"));
    internal bool FollowEquippedSlots(out string result)
    {
        result="";
        if(!HasCharacter)return true;
        if(equipmentCharacter!=ownership.Character)
        {equipmentCharacter=ownership.Character;followedEquipment=pendingEquipment=null;}
        var items=ReadEquipped();
        if(items==null)return true; // A partially loaded inventory is not an empty outfit.
        var mask=EquipmentSignature(items);
        if(followedEquipment==mask){pendingEquipment=null;return true;}
        if(pendingEquipment!=mask){pendingEquipment=mask;return true;}
        var id=Guid.TryParse(CharacterSettings.Value<string>("ActiveDesign"),out var active) && library.ContainsKey(active)?active:Guid.Empty;
        if(id==Guid.Empty && !HasAppliedFields){followedEquipment=mask;pendingEquipment=null;return true;}
        return ApplyDesignToCharacter(id,out result,true,true);
    }
}
