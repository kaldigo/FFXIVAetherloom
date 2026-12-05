using Lumina.Excel.Sheets;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private WardrobeStyle[] CharacterStyles(byte clan,byte gender,string key)
    {
        if(clan is <1 or >16 || gender>1)return [];
        var field=WardrobeBase.Appearance.FirstOrDefault(f=>f.Key==key);
        if(field.Key==null)return [];
        var row=data.GetExcelSheet<CharaMakeType>().FirstOrDefault(r=>r.Tribe.RowId==clan && r.Gender==gender);
        var menu=row.CharaMakeStruct.FirstOrDefault(m=>m.Customize==field.Index && m.SubMenuNum>0);
        if(menu.SubMenuNum==0)return [];
        if(menu.SubMenuType==1)
            return menu.SubMenuParam.Take(menu.SubMenuNum).Select((value,index)=>
                data.GetExcelSheet<CharaMakeCustomize>().TryGetRow(value,out var option)
                    ?new WardrobeStyle(option.FeatureID,key+" "+option.FeatureID,option.Icon)
                    :new WardrobeStyle((byte)(index+1),key+" "+(index+1),value)).ToArray();
        if(menu.SubMenuType==0)
            return Enumerable.Range(key=="TailShape"?1:0,menu.SubMenuNum).Select(i=>new WardrobeStyle((byte)i,key+" "+i,0)).ToArray();
        return [];
    }
}
