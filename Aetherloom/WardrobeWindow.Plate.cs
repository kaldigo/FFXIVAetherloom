using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    public bool CanCopyPlate=>HasCharacter && library.ContainsKey(Selected) && plates.Ready && !plates.Busy;
    public string PlateStatus=>plates.Status;
    public void CopyToPlate()
    {
        if(!HasCharacter || !library.ContainsKey(Selected))return;
        var requests=WardrobePlatePlan.Build(design,PreviewHand,(key,main)=>
        {
            var id=main.Value<ulong>("ItemId");
            return id<=uint.MaxValue && data.GetExcelSheet<Lumina.Excel.Sheets.Item>().TryGetRow((uint)id,out var row)
                && WardrobeWeapons.OffCategory(row.ItemUICategory.RowId)!=0?PairedOff(design,key,main):null;
        });
        if(requests.Length==0){Message="This design has no enabled gear or dye slots to copy.";return;}
        Message="Copying to the open glamour plate...";
        plates.Start(requests,message=>Message=message);
    }
}
