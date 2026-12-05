using Lumina.Excel.Sheets;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    public IEnumerable<WardrobeCharacterField> CharacterFields
    {
        get
        {
            byte clan=Style("Clan"),gender=Style("Gender");
            if(clan is <1 or >16 || gender>1)return [];
            // Lumina row/subrow structs must never be read in their default state:
            // missing menu entries have no backing page, rather than zero values.
            var rows=data.GetExcelSheet<CharaMakeType>().Where(r=>r.Tribe.RowId==clan && r.Gender==gender).Take(1).ToArray();
            if(rows.Length==0)return [];
            var row=rows[0];
            var faces=CharacterStyles(clan,gender,"Face");
            int face=Math.Max(0,Array.FindIndex(faces,f=>f.Id==Style("Face")));
            if(face>=row.FacialFeatureOption.Count)face=0;
            if(row.FacialFeatureOption.Count==0)return [];
            var features=row.FacialFeatureOption[face];
            uint[] icons=[(uint)features.Option1,(uint)features.Option2,(uint)features.Option3,(uint)features.Option4,(uint)features.Option5,(uint)features.Option6,(uint)features.Option7,137905];
            return WardrobeBase.Appearance.Where(f=>f.Key!="BodyType").Select(f=>
            {
                var menus=row.CharaMakeStruct.Where(m=>m.Customize==f.Index && m.SubMenuNum>0).Take(1).ToArray();
                int count=menus.Length==0?0:menus[0].SubMenuNum;
                int type=menus.Length==0?-1:menus[0].SubMenuType;
                string name=System.Text.RegularExpressions.Regex.Replace(f.Key,"([a-z])([A-Z])","$1 $2");
                if(count>0 && data.GetExcelSheet<Lobby>().TryGetRow(menus[0].Menu.RowId,out var label))name=label.Text.ExtractText();
                var kind=type switch{1=>CharacterControl.Icons,2 or 3=>CharacterControl.Color,5=>CharacterControl.Percentage,_=>CharacterControl.Dots};
                uint icon=0;
                if(f.Index==12){kind=CharacterControl.Feature;int n=f.Key=="LegacyTattoo"?7:int.Parse(f.Key[^1..])-1;icon=icons[n];name=f.Key=="LegacyTattoo"?"Legacy tattoo":"Facial feature "+(n+1);}
                else if(f.Key is "Race" or "Clan" or "Gender") {kind=CharacterControl.Choice;name=f.Key;}
                else if(f.Key is "Highlights" or "SmallIris" or "Lipstick" or "FacePaintReversed")
                {kind=CharacterControl.Checkmark;name=f.Key switch{"SmallIris"=>"Small iris","Lipstick"=>"Lip colour enabled","FacePaintReversed"=>"Mirror face paint",_=>"Hair highlights"};}
                else if(f.Key is "EyeColorLeft" or "EyeColorRight" or "HighlightsColor" or "FacePaintColor")
                {kind=CharacterControl.Color;name=f.Key switch{"EyeColorLeft"=>"Left eye colour","EyeColorRight"=>"Right eye colour","HighlightsColor"=>"Highlight colour",_=>"Face paint colour"};}
                else if(f.Key is "Hairstyle" or "FacePaint")kind=CharacterControl.Icons;
                bool available=f.Key switch{"MuscleMass" or "TailShape" or "BustSize"=>count>0,"Lipstick"=>clan is not (13 or 14),_=>true};
                return (Field:new WardrobeCharacterField(f.Key,name,Style(f.Key),kind,f.Mask,icon,type==5?count:100),Available:available);
            }).Where(f=>f.Available).Select(f=>f.Field).ToArray();
        }
    }
    private WardrobeStyle[] CharacterStyles(byte clan,byte gender,string key)
    {
        if(clan is <1 or >16 || gender>1)return [];
        var field=WardrobeBase.Appearance.FirstOrDefault(f=>f.Key==key);
        if(field.Key==null)return [];
        var rows=data.GetExcelSheet<CharaMakeType>().Where(r=>r.Tribe.RowId==clan && r.Gender==gender).Take(1).ToArray();
        if(rows.Length==0)return [];
        var menus=rows[0].CharaMakeStruct.Where(m=>m.Customize==field.Index && m.SubMenuNum>0).Take(1).ToArray();
        if(menus.Length==0)return [];
        var menu=menus[0];
        if(menu.SubMenuType==1)
            return menu.SubMenuParam.Take(Math.Min(menu.SubMenuNum,menu.SubMenuParam.Count)).Select((value,index)=>
                data.GetExcelSheet<CharaMakeCustomize>().TryGetRow(value,out var option)
                    ?new WardrobeStyle(option.FeatureID,key+" "+option.FeatureID,option.Icon)
                    :new WardrobeStyle((byte)(index+1),key+" "+(index+1),value)).ToArray();
        if(menu.SubMenuType==0)
            return Enumerable.Range(key=="TailShape"?1:0,menu.SubMenuNum).Select(i=>new WardrobeStyle((byte)i,key+" "+i,0)).ToArray();
        return [];
    }
}
