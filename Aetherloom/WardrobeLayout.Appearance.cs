using System.Numerics;
using AetherglassUI;
using Dalamud.Bindings.ImGui;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    internal Vector2 BasePickerPoint {get;private set;}
    internal Vector2 FormChoicePoint {get;private set;}
    internal bool RevealCharacterFeatures {get;set;}
    internal Dictionary<string,Vector2> CharacterFeaturePoints {get;}=[];
    internal Dictionary<string,Vector2> CharacterDotEnds {get;}=[];
    private void DrawAppearanceBase()
    {
        WorkspacePanels.Section("appearance-base","",()=>{
            wardrobe.ScanBases(false);float x=ImGui.GetCursorPosX(),width=ImGui.GetContentRegionAvail().X;
            ImGui.AlignTextToFramePadding();ImGui.TextUnformatted("Base appearance");ImGui.SameLine();ImGui.SetCursorPosX(x+width*.49f);ImGui.SetNextItemWidth(-14*S);
            var options=wardrobe.Bases.Select(d=>new ChoiceOption(d.Id.ToString(),d.Name)).Prepend(new ChoiceOption("","No base appearance")).ToArray();string selected=wardrobe.LinkedBase?.ToString()??"";
            string next=ChoiceControls.Select("##base",selected,options,"Unavailable appearance");BasePickerPoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
            if(next!=selected)wardrobe.SetBase(Guid.TryParse(next,out var id)?id:null);
            string context="Current: "+wardrobe.AppearanceContext;ImGui.TextDisabled(wardrobe.LinkedBase==null?"Follows your selected appearance":"Uses the selected base appearance");
            if(width>480*S){ImGui.SameLine();ImGui.SetCursorPosX(x+width-ImGui.CalcTextSize(context).X-14*S);}ImGui.TextDisabled(context);
        });
        ImGui.Dummy(new Vector2(0,6*S));
    }
    private void DrawCharacterEditor()
    {
        WorkspacePanels.Section("character-fields","Character appearance",()=>
        {
            var fields=wardrobe.CharacterFields.ToArray();
            bool featuresDrawn=false;
            foreach(var field in fields)
            {
                if(field.Control==CharacterControl.Feature)
                {
                    if(featuresDrawn)continue;
                    featuresDrawn=true;
                    if(RevealCharacterFeatures){ImGui.SetScrollHereY(0);RevealCharacterFeatures=false;}
                    WorkspacePanels.Row("features","Facial features & tattoos",()=>
                    {
                        var features=fields.Where(f=>f.Control==CharacterControl.Feature).ToArray();
                        int columns=Math.Clamp((int)((ImGui.GetContentRegionAvail().X+6*S)/(44*S)),1,4);
                        for(int i=0;i<features.Length;i++)
                        {
                            if(i%columns!=0)ImGui.SameLine(0,6*S);
                            var feature=features[i];
                            if(WorkspaceControls.Thumbnail(feature.Key,wardrobe.Icon(feature.Icon),feature.Name,feature.Value!=0,38))
                                wardrobe.SetStyle(feature.Key,feature.Value==0?feature.Mask:(byte)0);
                            CharacterFeaturePoints[feature.Key]=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
                        }
                    },height:88);
                    continue;
                }
                if(field.Control==CharacterControl.Color){AppearanceColor(field.Key,field.Name);continue;}
                if(field.Control==CharacterControl.Icons){StyleRow(field.Key,field.Name);continue;}
                WorkspacePanels.Row(field.Key,field.Name,()=>
                {
                    int value=field.Value;
                    if(field.Control==CharacterControl.Choice)
                    {
                        var labels=field.Key=="Race"?new[]{"Hyur","Elezen","Lalafell","Miqo'te","Roegadyn","Au Ra","Hrothgar","Viera"}:field.Key=="Gender"?new[]{"Male","Female"}:new[]{"Midlander","Highlander","Wildwood","Duskwight","Plainsfolk","Dunesfolk","Seeker of the Sun","Keeper of the Moon","Sea Wolf","Hellsguard","Raen","Xaela","Helions","The Lost","Rava","Veena"};
                        var choices=labels.Select((label,i)=>new ChoiceOption((i+(field.Key is "Clan" or "Race"?1:0)).ToString(),label))
                            .Where(c=>field.Key!="Clan" || (int.Parse(c.Id)+1)/2==wardrobe.AppearanceRace).ToArray();
                        var next=ChoiceControls.Select("##value",value.ToString(),choices);
                        if(int.TryParse(next,out var selected)&&selected!=value)wardrobe.SetStyle(field.Key,(byte)selected);
                    }
                    else if(field.Control==CharacterControl.Percentage)
                    {if(ImGui.SliderInt("##value",ref value,0,field.Maximum))wardrobe.SetStyle(field.Key,(byte)value);}
                    else if(field.Control==CharacterControl.Checkmark)
                    {
                        bool enabled=value!=0;
                        if(WorkspacePanels.Checkbox("##value",ref enabled))wardrobe.SetStyle(field.Key,enabled?field.Mask:(byte)0);
                    }
                    else
                    {
                        var choices=wardrobe.Styles(field.Key).ToArray();
                        if(choices.Length==0){ImGui.TextDisabled("Unavailable for this appearance");return;}
                        int index=Array.FindIndex(choices,c=>c.Id==value);
                        if(WorkspaceControls.DotSelector("##value",ref index,choices.Length))wardrobe.SetStyle(field.Key,choices[index].Id);
                        CharacterDotEnds[field.Key]=ImGui.GetItemRectMax()-new Vector2(10,14)*S;
                    }
                });
            }
        });
    }
    private void DrawFormSettings(bool shape)
    {
        NailPickerOpen=false;
        var settings=wardrobe.AppearanceSettings(shape).Where(s=>!s.Key.StartsWith(WardrobeOverlayKeys.Prefix,StringComparison.Ordinal)&&(wardrobe.AppearanceMode || s.Group!="Body shape")).ToArray();
        if(settings.Length==0){WorkspacePanels.Note(wardrobe.AetherformStatus);return;}
        var other=settings.Where(s=>!wardrobe.AppearanceMode && s.Race>0 && s.Race!=wardrobe.AppearanceRace).ToArray();
        DrawGroups(settings.Except(other));
        if(!wardrobe.AppearanceMode && wardrobe.LinkedBase==null && WorkspacePanels.Disclosure("other-races","Other races","All race options available without a fixed base")){
            if(other.Length==0)ImGui.TextDisabled("No additional race-specific options are supplied by Aetherform.");else DrawGroups(other);
        }
        if(wardrobe.AppearanceMode)WorkspacePanels.Note("Options supplied by Aetherform",wardrobe.AetherformStatus,italic:true);
        void DrawGroups(IEnumerable<WardrobeSetting> values)
        {
            foreach(var group in values.GroupBy(s=>s.Section??(!wardrobe.AppearanceMode && s.Group is "Body detail" or "Nails"?"Body detail overrides":s.Group))){
                void Content(){
                    var remaining=group.ToList();
                    foreach(var setting in remaining.Where(s=>s.Group!="Nails" || s.Kind=="Choice").ToArray()){DrawFormSetting(setting);remaining.Remove(setting);}
                    foreach(string side in new[]{"fingers","toes"}){
                        var paint=remaining.FirstOrDefault(s=>s.Key=="paint:"+side);string stem=side=="fingers"?"Finger":"Toe";
                        var colors=remaining.Where(s=>s.Key.StartsWith("nail:"+stem,StringComparison.Ordinal)).ToArray();if(paint==null||colors.Length!=2)continue;
                        void Paint(){ImGui.BeginDisabled(!paint.Enabled||!paint.Applied);bool enabled=paint.Value=="true",next=Controls.Switch("##paint",enabled);if(next!=enabled)wardrobe.SetFormSetting(paint.Key,next?"true":"false");ImGui.EndDisabled();}
                        void Colours(){foreach(var color in colors){if(color!=colors[0])ImGui.SameLine(0,8*S);ImGui.PushID(color.Key);DrawFormColour(color);ImGui.PopID();}}
                        if(wardrobe.AppearanceMode)WorkspacePanels.Row("paint-"+side,paint.Label,Paint,height:32);
                        else WorkspacePanels.PaintRow("paint-"+side,paint.Label,Paint,side=="fingers"?"Fingernail colours":"Toenail colours",Colours,()=>{bool use=paint.Applied;if(WorkspacePanels.Checkbox("##apply",ref use))wardrobe.SetFormOverride(paint.Key,use);});
                        remaining.Remove(paint);foreach(var color in colors)remaining.Remove(color);
                    }
                    if(wardrobe.AppearanceMode)foreach(string side in new[]{"Finger","Toe"}){
                        var colors=group.Where(s=>s.Key.StartsWith("nail:"+side,StringComparison.Ordinal)).ToArray();
                        if(colors.Length>0)WorkspacePanels.Row("colours-"+side,side=="Finger"?"Fingernails":"Toenails",()=>{foreach(var color in colors){if(color!=colors[0])ImGui.SameLine(0,8*S);ImGui.PushID(color.Key);DrawFormColour(color);ImGui.PopID();}},height:32);
                    }
                    foreach(var setting in remaining)DrawFormSetting(setting);
                }
                string title=group.Key=="Body detail"?"Body hair":group.Key=="Miqo'te"&&wardrobe.AppearanceMode?"Miqo'te details":group.Key;
                if(wardrobe.AppearanceMode)WorkspacePanels.Section("form-"+group.Key,title,Content,8,11);
                else WorkspacePanels.Panel("form-"+group.Key,title,Content,contextMenu:()=>{if(ImGui.MenuItem("Clear all Aetherform overrides"))wardrobe.ClearFormSettings();});
            }
        }
    }
    private void DrawFormSetting(WardrobeSetting setting)
    {
        ImGui.PushID(setting.Key);
        WorkspacePanels.Row("row",wardrobe.AppearanceMode&&setting.Group=="Nails"&&setting.Kind=="Choice"?"Shape":setting.Label,()=>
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
                var value=ChoiceControls.Select("##value",setting.Value,setting.Choices.Select(c=>new ChoiceOption(c,setting.ChoiceLabels?.GetValueOrDefault(c)??(c.StartsWith("[AL]",StringComparison.OrdinalIgnoreCase)?c[4..].Trim():c))).ToArray());
                if(setting.Key=="hair")FormChoicePoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;
                if(value!=setting.Value)wardrobe.SetFormSetting(setting.Key,value);
            }
            ImGui.EndDisabled();
        },wardrobe.AppearanceMode?null:()=>{
            bool use=setting.Applied;ImGui.BeginDisabled(!setting.Enabled&&!use);
            if(WorkspacePanels.Checkbox("##apply",ref use))wardrobe.SetFormOverride(setting.Key,use);
            ImGui.EndDisabled();
        },fieldWidth:wardrobe.AppearanceMode?(setting.Race>0?128:0):420,labelFraction:setting.Race>0&&wardrobe.AppearanceMode?.24f:.30f,height:wardrobe.AppearanceMode?32:30);
        ImGui.PopID();
    }
    internal bool NailPickerOpen {get;private set;}
    internal Vector2 NailColourPoint {get;private set;}
    private int nailFamily=-1;
    private void DrawFormColour(WardrobeSetting setting)
    {
        uint color=0xffffffff;if(uint.TryParse(setting.Value.TrimStart('#'),System.Globalization.NumberStyles.HexNumber,null,out var rgb))color=0xff000000|(rgb&255)<<16|(rgb&0xff00)|(rgb>>16&255);
        bool clicked=WorkspaceControls.Swatch("nail-colour",color,setting.Label,ImGui.IsPopupOpen("nail-dyes"),wardrobe.AppearanceMode?34:28);
        var swatchMin=ImGui.GetItemRectMin();var swatchMax=ImGui.GetItemRectMax();var centre=(swatchMin+swatchMax)/2;
        if(setting.Key=="nail:Finger1")NailColourPoint=centre;if(clicked)ImGui.OpenPopup("nail-dyes");
        if(!wardrobe.AppearanceMode && !setting.Key.StartsWith(WardrobeOverlayKeys.Prefix,StringComparison.Ordinal) && ImGui.BeginPopupContextItem("colour-inheritance")){if(ImGui.MenuItem("Use base colour"))wardrobe.SetFormOverride(setting.Key,false);ImGui.EndPopup();}
        var anchor=new Vector2(swatchMax.X+80*S,centre.Y-90*S);
        if(!WorkspaceControls.BeginPicker("nail-dyes",288,390,anchor))return;
        ImGui.SetWindowFontScale(1);UiFontHeights["Palette"]=ImGui.GetTextLineHeight();NailPickerOpen=true;
        var dl=ImGui.GetWindowDrawList();var pos=ImGui.GetWindowPos();var size=ImGui.GetWindowSize();float pointerY=Math.Clamp(centre.Y,pos.Y+45*S,Math.Max(pos.Y+45*S,pos.Y+size.Y-20*S));
        var vp=ImGui.GetMainViewport();dl.PushClipRect(vp.WorkPos,vp.WorkPos+vp.WorkSize,false);uint bg=ImGui.GetColorU32(ImGuiCol.PopupBg),border=ImGui.GetColorU32(ImGuiCol.Border);
        var tip=new Vector2(pos.X-10*S,pointerY);dl.AddTriangleFilled(tip,new(pos.X+1,pointerY-10*S),new(pos.X+1,pointerY+10*S),bg);dl.AddLine(tip,new(pos.X,pointerY-10*S),border);dl.AddLine(tip,new(pos.X,pointerY+10*S),border);dl.PopClipRect();
        WorkspaceControls.PickerHeading(setting.Label);float gap=Math.Max(1,(ImGui.GetContentRegionAvail().X-9*20*S)/8);
        string[] names=["White / black","Red","Brown","Yellow","Green","Blue","Purple","Special"];
        for(int f=-1;f<8;f++){if(f>-1)ImGui.SameLine(0,gap);if(WorkspaceControls.Swatch("family-"+f,f<0?0xffffffff:Families[f],f<0?"All colours":names[f],nailFamily==f,20,true,f<0))nailFamily=f;}
        ImGui.Spacing();
        float paletteCell=Math.Min(28,(ImGui.GetContentRegionAvail().X-8*S-7*4*S)/8/S);
        if(ImGui.BeginChild("nail-palette",new Vector2(0,128*S),false)){
            int index=0;foreach(var dye in wardrobe.Dyes.Where(d=>nailFamily<0||d.Family==nailFamily)){
                if(index++%8!=0)ImGui.SameLine(0,4*S);
                if(WorkspaceControls.Swatch("dye-"+dye.Id,dye.Color,dye.Name,dye.Color==color,paletteCell)){Set(dye);ImGui.CloseCurrentPopup();}
                if(ImGui.IsItemClicked(ImGuiMouseButton.Right))wardrobe.ToggleFavorite(dye.Id);
            }
        }ImGui.EndChild();ImGui.Separator();
        WorkspacePanels.Glyph(dl,ImGui.GetCursorScreenPos()+new Vector2(8,8)*S,15*S,"star",0xffe5ded1);ImGui.SetCursorPosX(ImGui.GetCursorPosX()+23*S);ImGui.TextUnformatted("Favourites");
        int fav=0;foreach(var dye in wardrobe.Dyes.Where(d=>wardrobe.FavoriteDyes.Contains(d.Id))){if(fav++%8!=0)ImGui.SameLine(0,4*S);if(WorkspaceControls.Swatch("fav-"+dye.Id,dye.Color,dye.Name,false,24)){Set(dye);ImGui.CloseCurrentPopup();}}
        if(fav%8!=0)ImGui.SameLine(0,4*S);var selected=wardrobe.Dyes.FirstOrDefault(d=>d.Color==color);ImGui.BeginDisabled(selected==null);
        if(WorkspacePanels.IconButton("save-favourite","plus",new Vector2(24*S),"Save selected dye as a favourite")&&selected!=null&&!wardrobe.FavoriteDyes.Contains(selected.Id))wardrobe.ToggleFavorite(selected.Id);ImGui.EndDisabled();
        ImGui.Separator();ImGui.TextDisabled("Selected colour");WorkspaceControls.Swatch("selected",color,setting.Value,false,26);ImGui.SameLine();ImGui.AlignTextToFramePadding();ImGui.TextUnformatted(selected?.Name??"Custom colour");
        if(ImGui.IsItemHovered())ImGui.SetTooltip(setting.Value);WorkspaceControls.EndPicker();
        void Set(WardrobeDye dye){uint c=dye.Color;wardrobe.SetFormSetting(setting.Key,$"#{c&255:X2}{(c>>8)&255:X2}{(c>>16)&255:X2}");}
    }
}
