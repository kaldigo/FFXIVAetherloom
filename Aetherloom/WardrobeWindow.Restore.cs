using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    internal bool HasAppliedFields=>CharacterSettings["AppliedFields"] is JObject {Count:>0};
    private readonly record struct EquippedItem(uint ItemId,byte Stain,byte Stain2,bool Crest);
    private EquippedItem[]? followedEquipment,pendingEquipment;
    private static unsafe bool ReadEquipment(Character* player,Span<EquippedItem> snapshot)
    {
        var manager=InventoryManager.Instance();if(manager==null||player==null)return false;
        var bag=manager->GetInventoryContainer(InventoryType.EquippedItems);
        if(bag==null||!bag->IsLoaded)return false;
        byte flags=player->DrawData.FreeCompanyCrestBitfield;
        for(int i=0;i<snapshot.Length;i++)
        {
            var slot=WardrobeApplication.EquippedSlots[i];
            if(slot==""){snapshot[i]=default;continue;}
            if(bag->Size<=i)return false;
            var item=bag->GetInventorySlot(i);if(item==null)return false;
            uint id=item->ItemId==0?0:item->GlamourId!=0?item->GlamourId:item->ItemId;
            snapshot[i]=new(id,item->Stains[0],item->Stains[1],(flags&WardrobeCrests.Bit(slot))!=0);
        }
        return true;
    }
    private unsafe JObject[]? ReadEquipped(out EquippedItem[] snapshot)
    {
        snapshot=new EquippedItem[WardrobeApplication.EquippedSlots.Length];
        if(objects.LocalPlayer is not {} player||!ReadEquipment((Character*)player.Address,snapshot))return null;
        var slots=new JObject[snapshot.Length];
        for(int i=0;i<slots.Length;i++)
        {
            var item=snapshot[i];
            slots[i]=new JObject{["Worn"]=item.ItemId!=0,["ItemId"]=item.ItemId,["Stain"]=item.Stain,["Stain2"]=item.Stain2};
            if(WardrobeCrests.Bit(WardrobeApplication.EquippedSlots[i])!=0)slots[i]["Crest"]=item.Crest;
        }
        if(data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow(snapshot[0].ItemId,out var weapon))
            slots[1]=WardrobeWeapons.EffectiveOffHand(slots[0],slots[1],weapon.ItemUICategory.RowId,weapon.ModelSub!=0);
        return slots;
    }
    internal unsafe bool FollowEquippedSlots(out string result)
    {
        result="";
        if(!HasCharacter)return true;
        if(!ReconnectLiveForm(out result))return false;
        Span<EquippedItem> mask=stackalloc EquippedItem[WardrobeApplication.EquippedSlots.Length];
        if(objects.LocalPlayer is not {} player||!ReadEquipment((Character*)player.Address,mask))return true;
        if(mask.SequenceEqual(followedEquipment)){pendingEquipment=null;return true;}
        if(!mask.SequenceEqual(pendingEquipment)){pendingEquipment=mask.ToArray();return true;}
        var id=Guid.TryParse(CharacterSettings.Value<string>("ActiveDesign"),out var active) && library.ContainsKey(active)?active:Guid.Empty;
        if(id==Guid.Empty && !HasAppliedFields){followedEquipment=pendingEquipment;pendingEquipment=null;return true;}
        return ApplyDesignToCharacter(id,out result,true,true);
    }
}
