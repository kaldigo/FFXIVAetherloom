using System.Numerics;
using AetherglassUI;
using Dalamud.Bindings.ImGui;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    private string overlaySearch="";
    internal void OpenOverlayPicker(){overlaySearch="";ImGui.OpenPopup("overlay-picker");}
    private void DrawOverlays()
    {
        if(!wardrobe.OverlayListSupported)
        {
            WorkspacePanels.Note("Update Aetherform for the overlay list editor. Existing saved choices are retained.");
            foreach(var setting in wardrobe.AppearanceSettings(false).Where(s=>s.Key.StartsWith(WardrobeOverlayKeys.Prefix,StringComparison.Ordinal)))DrawFormSetting(setting);
            return;
        }
        var definitions=wardrobe.OverlayDefinitions.ToArray();var rows=wardrobe.OverlayRows.ToArray();
        AutoOpen("overlay-add","overlay-picker");
        bool inherited=wardrobe.OverlaysInherited;
        if(!wardrobe.AppearanceMode)
        {
            WorkspacePanels.Section("overlay-inheritance","Overlay source",()=>{
                ImGui.TextWrapped(inherited?"Using the base appearance’s overlay list. Without a fixed base, this follows the current appearance.":"This outfit supplies its own complete overlay list.");
                if(ImGui.Button(inherited?"Use own overlays":"Use base overlays"))wardrobe.SetOverlayOverride(inherited);
            });
        }
        ImGui.BeginDisabled(inherited||definitions.Length==0||wardrobe.Selected==Guid.Empty);
        if(WorkspacePanels.PrimaryButton("+ Add overlay",new Vector2(136*S,30*S)))OpenOverlayPicker();
        ImGui.EndDisabled();
        if(WorkspaceControls.BeginPicker("overlay-picker",320,340))
        {
            WorkspaceControls.PickerHeading("Add overlay");ImGui.SetNextItemWidth(-1);
            ImGui.InputTextWithHint("##search","Search designs or artist",ref overlaySearch,120);
            ImGui.Spacing();
            if(ImGui.BeginChild("overlay-results",new Vector2(0,250*S)))
            {
                var available=definitions.Where(d=>!rows.Any(r=>r.Id==d.Id)&&(string.IsNullOrWhiteSpace(overlaySearch)||(d.Name+" "+d.Author).Contains(overlaySearch.Trim(),StringComparison.OrdinalIgnoreCase))).ToArray();
                foreach(var definition in available)
                {
                    ImGui.PushID(definition.Id);
                    if(ImGui.Selectable(definition.Name)){wardrobe.AddOverlay(definition.Id);ImGui.CloseCurrentPopup();}
                    if(ImGui.IsItemHovered()&&definition.Author.Length>0)ImGui.SetTooltip("Artwork: "+definition.Author);
                    ImGui.PopID();
                }
                if(available.Length==0)ImGui.TextDisabled("No matching overlays to add.");
            }
            ImGui.EndChild();WorkspaceControls.EndPicker();
        }
        ImGui.Spacing();
        if(rows.Length==0)ImGui.TextWrapped(inherited?"The current base has no overlays.":"Add an overlay to choose its design and colours. An empty list applies no overlays.");
        ImGui.BeginDisabled(inherited);
        for(int index=0;index<rows.Length;index++)
        {
            var row=rows[index];var definition=definitions.FirstOrDefault(d=>d.Id==row.Id);int position=index;
            WorkspacePanels.Section("overlay-"+row.Id,$"{index+1} · "+(definition?.Name??"Unavailable overlay"),()=>{
                WorkspacePanels.Row("design","Design",()=>{
                    if(definition==null){ImGui.TextWrapped(row.Id+" is unavailable in this Aetherform version.");return;}
                    var choices=definitions.Where(d=>d.Id==row.Id||!rows.Any(r=>r.Id==d.Id)).Select(d=>new ChoiceOption(d.Id,d.Name)).ToArray();
                    string next=ChoiceControls.Select("##design",row.Id,choices);
                    if(next!=row.Id)wardrobe.ReplaceOverlay(row.Id,next);
                },height:32);
                WorkspacePanels.Row("layer","Enabled",()=>{
                    ImGui.BeginDisabled(definition==null);
                    bool enabled=row.Enabled,next=Controls.Switch("##enabled",enabled);
                    if(next!=enabled)wardrobe.SetFormSetting(WardrobeOverlayKeys.Key(row.Id,"enabled"),next?"true":"false");
                    ImGui.EndDisabled();ImGui.SameLine(0,12*S);
                    ImGui.BeginDisabled(position==0);if(WorkspacePanels.IconButton("up","arrow-up",new Vector2(26*S),"Move layer up"))wardrobe.MoveOverlay(row.Id,-1);ImGui.EndDisabled();
                    ImGui.SameLine(0,5*S);ImGui.BeginDisabled(position==rows.Length-1);if(WorkspacePanels.IconButton("down","arrow-down",new Vector2(26*S),"Move layer down"))wardrobe.MoveOverlay(row.Id,1);ImGui.EndDisabled();
                    ImGui.SameLine(0,5*S);if(WorkspacePanels.IconButton("remove","trash",new Vector2(26*S),"Remove layer; retain saved colours"))wardrobe.RemoveOverlay(row.Id);
                },height:34);
                if(definition==null)return;
                WorkspacePanels.Row("preset","Colour preset",()=>{
                    string next=ChoiceControls.Select("##preset",row.Color,definition.Colors.Select(c=>new ChoiceOption(c,c)).ToArray());
                    if(next!=row.Color)wardrobe.SetFormSetting(WardrobeOverlayKeys.Key(row.Id,"color"),next);
                },height:32);
                if(row.Color=="Custom"&&definition.SupportsCustom)
                    for(int channel=0;channel<definition.Channels.Length;channel++)
                    {
                        int ink=channel;string key=WardrobeOverlayKeys.Key(row.Id,ink==0?"custom":"custom:"+ink);
                        WorkspacePanels.Row("ink-"+ink,definition.Channels[ink],()=>{
                            ImGui.PushID(key);DrawFormColour(new(key,definition.Name+" · "+definition.Channels[ink],"Overlays","Color",row.CustomColors.ElementAtOrDefault(ink)??"#956556",[]));ImGui.PopID();
                        },height:36);
                    }
                if(definition.Author.Length>0)ImGui.TextDisabled("Artwork: "+definition.Author);
            },8,10);
        }
        ImGui.EndDisabled();
        if(wardrobe.OverlayStatus.Length>0)WorkspacePanels.Note(wardrobe.OverlayStatus);
        ImGui.TextWrapped("Up to four enabled shader layers can overlap on one material. Coverage follows the artwork automatically.");
    }
}
