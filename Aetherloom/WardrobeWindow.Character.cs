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
            var row=data.GetExcelSheet<CharaMakeType>().FirstOrDefault(r=>r.Tribe.RowId==clan && r.Gender==gender);
            var faces=CharacterStyles(clan,gender,"Face");
            int face=Math.Max(0,Array.FindIndex(faces,f=>f.Id==Style("Face")));
            var features=row.FacialFeatureOption[face];
            uint[] icons=[(uint)features.Option1,(uint)features.Option2,(uint)features.Option3,(uint)features.Option4,(uint)features.Option5,(uint)features.Option6,(uint)features.Option7,137905];
            return WardrobeBase.Appearance.Where(f=>f.Key!="BodyType").Select(f=>
            {
                var menu=row.CharaMakeStruct.FirstOrDefault(m=>m.Customize==f.Index && m.SubMenuNum>0);
                string name=System.Text.RegularExpressions.Regex.Replace(f.Key,"([a-z])([A-Z])","$1 $2");
                if(menu.SubMenuNum>0 && data.GetExcelSheet<Lobby>().TryGetRow(menu.Menu.RowId,out var label))name=label.Text.ExtractText();
                var kind=menu.SubMenuType switch{1=>CharacterControl.Icons,2 or 3=>CharacterControl.Color,5=>CharacterControl.Percentage,_=>CharacterControl.Dots};
                uint icon=0;
                if(f.Index==12){kind=CharacterControl.Feature;int n=f.Key=="LegacyTattoo"?7:int.Parse(f.Key[^1..])-1;icon=icons[n];name=f.Key=="LegacyTattoo"?"Legacy tattoo":"Facial feature "+(n+1);}
                else if(f.Key is "Race" or "Clan" or "Gender") {kind=CharacterControl.Choice;name=f.Key;}
                else if(f.Key is "Highlights" or "SmallIris" or "Lipstick" or "FacePaintReversed")
                {kind=CharacterControl.Checkmark;name=f.Key switch{"SmallIris"=>"Small iris","Lipstick"=>"Lip colour enabled","FacePaintReversed"=>"Mirror face paint",_=>"Hair highlights"};}
                else if(f.Key is "EyeColorLeft" or "EyeColorRight" or "HighlightsColor" or "FacePaintColor")
                {kind=CharacterControl.Color;name=f.Key switch{"EyeColorLeft"=>"Left eye colour","EyeColorRight"=>"Right eye colour","HighlightsColor"=>"Highlight colour",_=>"Face paint colour"};}
                else if(f.Key is "Hairstyle" or "FacePaint")kind=CharacterControl.Icons;
                bool available=f.Key switch{"MuscleMass" or "TailShape" or "BustSize"=>menu.SubMenuNum>0,"Lipstick"=>clan is not (13 or 14),_=>true};
                return (Field:new WardrobeCharacterField(f.Key,name,Style(f.Key),kind,f.Mask,icon,menu.SubMenuType==5?menu.SubMenuNum:100),Available:available);
            }).Where(f=>f.Available).Select(f=>f.Field).ToArray();
        }
    }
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
