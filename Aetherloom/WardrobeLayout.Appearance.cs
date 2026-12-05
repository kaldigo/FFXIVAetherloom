using System.Numerics;
using AetherglassUI;
using Dalamud.Bindings.ImGui;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    internal Vector2 BasePickerPoint {get;private set;}
    internal Vector2 FormChoicePoint {get;private set;}
    private void DrawAppearanceBase()
    {
        WorkspacePanels.Section("appearance-base","",()=>
        {
            wardrobe.ScanBases(false);
            var options=wardrobe.Bases.Select(d=>new ChoiceOption(d.Id.ToString(),d.Name)).Prepend(new ChoiceOption("","No base appearance")).ToArray();
            var selected=wardrobe.LinkedBase?.ToString()??"";
            WorkspacePanels.Row("base-row","Base appearance",()=>{
                var next=ChoiceControls.Select("##base",selected,options,"Unavailable appearance");
                BasePickerPoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
                if(next!=selected)wardrobe.SetBase(Guid.TryParse(next,out var id)?id:null);
            });
            if(wardrobe.LinkedBase==null)ImGui.TextDisabled("Follows your selected appearance");
            if(ImGui.GetContentRegionAvail().X>520*S)ImGui.SameLine();
            ImGui.TextDisabled("Current: "+wardrobe.AppearanceContext);
        });
    }
    private void DrawCharacterEditor()
    {
        WorkspacePanels.Section("character-fields","Character appearance",()=>
        {
            foreach(var field in wardrobe.CharacterFields)
            {
                if(field.Key=="LipColor" && wardrobe.FurPattern){StyleRow(field.Key,"Fur pattern");continue;}
                if(field.Key.Contains("Color",StringComparison.Ordinal)){AppearanceColor(field.Key,field.Name);continue;}
                if(field.Key is "Hairstyle" or "FacePaint" or "Face" or "TailShape"){StyleRow(field.Key,field.Name);continue;}
                WorkspacePanels.Row(field.Key,field.Name,()=>
                {
                    int value=field.Value;
                    if(field.Key is "Race" or "Gender" or "Clan")
                    {
                        var labels=field.Key=="Race"?new[]{"Hyur","Elezen","Lalafell","Miqo'te","Roegadyn","Au Ra","Hrothgar","Viera"}:field.Key=="Gender"?new[]{"Male","Female"}:new[]{"Midlander","Highlander","Wildwood","Duskwight","Plainsfolk","Dunesfolk","Seeker of the Sun","Keeper of the Moon","Sea Wolf","Hellsguard","Raen","Xaela","Helions","The Lost","Rava","Veena"};
                        var choices=labels.Select((label,i)=>new ChoiceOption((i+(field.Key is "Clan" or "Race"?1:0)).ToString(),label)).ToArray();
                        var next=ChoiceControls.Select("##value",value.ToString(),choices);
                        if(int.TryParse(next,out var selected)&&selected!=value)wardrobe.SetStyle(field.Key,(byte)selected);
                    }
                    else if(field.Key is "Height" or "BustSize" or "MuscleMass")
                    {if(ImGui.SliderInt("##value",ref value,0,100))wardrobe.SetStyle(field.Key,(byte)value);}
                    else if(field.Key is "Highlights" or "SmallIris" or "Lipstick" or "FacePaintReversed" or "LegacyTattoo" || field.Key.StartsWith("FacialFeature",StringComparison.Ordinal))
                    {
                        bool next=Controls.Switch("##value",value!=0);
                        if(next!=(value!=0))
                        {byte mask=field.Key.StartsWith("FacialFeature",StringComparison.Ordinal)?(byte)(1<<(int.Parse(field.Key[^1..])-1)):(byte)128;wardrobe.SetStyle(field.Key,next?mask:(byte)0);}
                    }
                    else
                    {
                        var choices=wardrobe.Styles(field.Key).ToArray();
                        if(choices.Length==0){ImGui.TextDisabled("Unavailable for this appearance");return;}
                        var next=ChoiceControls.Select("##value",value.ToString(),choices.Select(c=>new ChoiceOption(c.Id.ToString(),c.Name)).ToArray());
                        if(byte.TryParse(next,out var selected)&&selected!=value)wardrobe.SetStyle(field.Key,selected);
                    }
                });
            }
        });
    }
    private void DrawFormSettings(bool shape)
    {
        NailPickerOpen=false;

        var settings=wardrobe.AppearanceSettings(shape).Where(s=>wardrobe.AppearanceMode || s.Group!="Body shape").ToArray();
        if(settings.Length==0)
        {ImGui.Spacing();ImGui.TextWrapped(wardrobe.AetherformStatus);return;}
        foreach(var group in settings.GroupBy(s=>!wardrobe.AppearanceMode && s.Group is "Body detail" or "Nails"?"Body detail overrides":s.Group))
            WorkspacePanels.Section("form-"+group.Key,group.Key=="Body detail"?"Body hair":group.Key is "Miqo'te" or "Miqo’te"?"Miqo'te details":group.Key,()=>
            {
                var remaining=group.ToList();
                foreach(var leading in remaining.Where(s=>s.Group!="Nails" || s.Kind=="Choice").ToArray())
                {DrawFormSetting(leading);remaining.Remove(leading);}
                foreach(string side in new[]{"fingers","toes"})
                {
                    string stem=side=="fingers"?"Finger":"Toe";
                    var paint=remaining.FirstOrDefault(s=>s.Key=="paint:"+side);
                    var colors=remaining.Where(s=>s.Key.StartsWith("nail:"+stem,StringComparison.Ordinal)).ToArray();
                    if(paint==null||colors.Length!=2)continue;
                    WorkspacePanels.Row("nails-"+side,paint.Label,()=>
                    {
                        ImGui.BeginDisabled(!paint.Enabled||!paint.Applied);bool enabled=paint.Value=="true";
                        bool next=Controls.Switch("##paint",enabled);if(next!=enabled)wardrobe.SetFormSetting(paint.Key,next?"true":"false");ImGui.EndDisabled();
                        if(!wardrobe.AppearanceMode)foreach(var color in colors){ImGui.SameLine();ImGui.PushID(color.Key);DrawFormColour(color);ImGui.PopID();}
                    },wardrobe.AppearanceMode?null:()=>{bool use=paint.Applied;if(WorkspacePanels.Checkbox("##apply",ref use))wardrobe.SetFormOverride(paint.Key,use);});
                    if(wardrobe.AppearanceMode)WorkspacePanels.Row("colors-"+side,side=="fingers"?"Fingernails":"Toenails",()=>{
                        foreach(var color in colors){if(color!=colors[0])ImGui.SameLine();ImGui.PushID(color.Key);DrawFormColour(color);ImGui.PopID();}
                    });
                    remaining.Remove(paint);foreach(var color in colors)remaining.Remove(color);
                }
                foreach(var setting in remaining)DrawFormSetting(setting);
                if(!wardrobe.AppearanceMode && group.Key=="Body detail overrides"){
                    ImGui.TextDisabled("Unchecked settings follow your base appearance.");
                    if(ImGui.SmallButton("Clear overrides"))wardrobe.ClearFormSettings();
                }
            });
        ImGui.TextDisabled("Options supplied by Aetherform");
        if(ImGui.IsItemHovered())ImGui.SetTooltip(wardrobe.AetherformStatus);
    }
    private void DrawFormSetting(WardrobeSetting setting)
    {
        ImGui.PushID(setting.Key);
        WorkspacePanels.Row("row",setting.Label,()=>
        {
            ImGui.BeginDisabled(!setting.Enabled||!setting.Applied);
            if(setting.Kind=="Toggle")
            {
                bool current=setting.Value=="true";
                var next=Controls.Switch("##value",current);
                if(next!=current)wardrobe.SetFormSetting(setting.Key,next?"true":"false");
            }
            else if(setting.Kind=="Color")DrawFormColour(setting);
            else
            {
                var value=ChoiceControls.Select("##value",setting.Value,setting.Choices.Select(c=>new ChoiceOption(c,c.StartsWith("[AL]",StringComparison.OrdinalIgnoreCase)?c[4..].Trim():c)).ToArray());
                if(setting.Key=="hair")FormChoicePoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
                if(value!=setting.Value)wardrobe.SetFormSetting(setting.Key,value);
            }
            ImGui.EndDisabled();
        },wardrobe.AppearanceMode?null:()=>{
            bool use=setting.Applied;ImGui.BeginDisabled(!setting.Enabled&&!use);
            if(WorkspacePanels.Checkbox("##apply",ref use))wardrobe.SetFormOverride(setting.Key,use);
            ImGui.EndDisabled();
        });
        ImGui.PopID();
    }
    internal bool NailPickerOpen {get;private set;}
    internal Vector2 NailColourPoint {get;private set;}
    private void DrawFormColour(WardrobeSetting setting)
    {
        uint color=0xffffffff;
        if(uint.TryParse(setting.Value.TrimStart('#'),System.Globalization.NumberStyles.HexNumber,null,out var rgb))
            color=0xff000000|(rgb&255)<<16|(rgb&0xff00)|(rgb>>16&255);
        bool colourClicked=WorkspaceControls.Swatch("nail-color",color,setting.Label,false,27);
        if(colourClicked)ImGui.OpenPopup("nail-dyes");
        if(setting.Key=="nail:Finger1")NailColourPoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
        if(!wardrobe.AppearanceMode&&ImGui.BeginPopupContextItem("colour-inheritance"))
        {
            if(ImGui.MenuItem("Use base colour"))wardrobe.SetFormOverride(setting.Key,false);
            ImGui.EndPopup();
        }
        if(!WorkspaceControls.BeginPicker("nail-dyes",296,360))return;
        NailPickerOpen=true;
        WorkspaceControls.PickerHeading(setting.Label);
        for(int f=0;f<Families.Length;f++)
        {if(f>0)ImGui.SameLine(0,7*S);if(WorkspaceControls.Swatch("family-"+f,Families[f],"Colour family",f==family,26,true,f==7))family=f;}
        ImGui.Spacing();int index=0;
        foreach(var dye in wardrobe.Dyes.Where(d=>d.Family==family))
        {
            if(index++%6!=0)ImGui.SameLine(0,3*S);
            if(WorkspaceControls.Swatch("nail-"+dye.Id,dye.Color,dye.Name,dye.Color==color,27,width:40))
            {
                uint c=dye.Color;wardrobe.SetFormSetting(setting.Key,$"#{c&255:X2}{(c>>8)&255:X2}{(c>>16)&255:X2}");ImGui.CloseCurrentPopup();
            }
            if(ImGui.IsItemClicked(ImGuiMouseButton.Right))wardrobe.ToggleFavorite(dye.Id);
        }
        ImGui.Separator();ImGui.TextDisabled("Favourites");index=0;
        foreach(var dye in wardrobe.Dyes.Where(d=>wardrobe.FavoriteDyes.Contains(d.Id)))
        {
            if(index++%6!=0)ImGui.SameLine(0,3*S);
            if(WorkspaceControls.Swatch("fav-"+dye.Id,dye.Color,dye.Name,false,27))
            {uint c=dye.Color;wardrobe.SetFormSetting(setting.Key,$"#{c&255:X2}{(c>>8)&255:X2}{(c>>16)&255:X2}");ImGui.CloseCurrentPopup();}
        }
        ImGui.Separator();ImGui.TextDisabled("Selected colour");
        WorkspaceControls.Swatch("selected-colour",color,setting.Label,false,27);
        ImGui.SameLine();ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(wardrobe.Dyes.FirstOrDefault(d=>d.Color==color)?.Name??setting.Value);
        WorkspaceControls.EndPicker();
    }
}
