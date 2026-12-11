using System.Numerics;
using Dalamud.Bindings.ImGui;
using AetherglassUI;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    private readonly Dictionary<string,HashSet<string>> filters=WardrobeMetadata.Filters.ToDictionary(g=>g,_=>new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    private bool onlyAvailable,onlyFavourites;
    private int FilterCount=>filters.Values.Count(set=>set.Count>0)+(onlyAvailable?1:0)+(onlyFavourites?1:0);
    private string optionSearch="";
    private static readonly Dictionary<string,uint> Swatches=new(StringComparer.OrdinalIgnoreCase)
    {
        ["Beige"]=0xffa6d5df,["Black"]=0xff202020,["Blue"]=0xffce754e,["Brown"]=0xff38547e,
        ["Gold"]=0xff41abd6,["Green"]=0xff598953,["Grey"]=0xff969696,["Orange"]=0xff4586de,
        ["Pink"]=0xffb79ae0,["Purple"]=0xffb56597,["Red"]=0xff4944c5,["Silver"]=0xffc1bdb7,
        ["Turquoise"]=0xffb4c347,["White"]=0xffeeeeee,["Yellow"]=0xff54d1e8
    };

    private void SidebarActions()
    {
        float right=ImGui.GetWindowWidth()-18*S;float available=right-ImGui.GetCursorPosX();
        if(wardrobe.AppearanceMode){
            ImGui.AlignTextToFramePadding();ImGui.TextUnformatted("Appearance presets");if(available>ImGui.CalcTextSize("Appearance presets").X+110*S){ImGui.SameLine();ImGui.SetCursorPosX(right-3*28*S-2*10*S);}
        }
        float width=wardrobe.AppearanceMode?28*S:(available-3*8*S)/4;float height=28*S;
        if(WorkspacePanels.IconButton("new-design","plus",new(width,height),"New "+(wardrobe.AppearanceMode?"appearance":"design"))){newName="";ImGui.OpenPopup("new-design");}
        ImGui.SameLine(0,(wardrobe.AppearanceMode?10:8)*S);
        if(WorkspacePanels.IconButton("new-folder","folder",new(width,height),"New folder")){folderName="";ImGui.OpenPopup("new-folder");}
        if(!wardrobe.AppearanceMode){ImGui.SameLine(0,8*S);if(WorkspacePanels.IconButton("import","import",new(width,height),"Import designs"))ImGui.OpenPopup("wardrobe-import");}
        ImGui.SameLine(0,(wardrobe.AppearanceMode?10:8)*S);
        if(WorkspacePanels.IconButton("settings","settings",new(width,height),"Settings"))settingsOpen=true;
        ImGui.Dummy(new Vector2(0,6*S));
    }

    private static bool IconAction(string name,int count=0)
    {
        if(count>0){ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(.12f,.31f,.31f,1));ImGui.PushStyleColor(ImGuiCol.Border,new Vector4(.42f,.87f,.72f,1));}
        bool clicked=ImGui.Button("###action"+name,new Vector2(ImGui.GetFrameHeight()+(count>0?16*S:0),ImGui.GetFrameHeight()));
        if(count>0)ImGui.PopStyleColor(2);
        var p=ImGui.GetItemRectMin()+new Vector2((ImGui.GetFrameHeight()-18*S)/2);
        var dl=ImGui.GetWindowDrawList();uint color=ImGui.GetColorU32(ImGuiCol.Text);
        void Line(float x,float y,float x2,float y2)=>dl.AddLine(p+new Vector2(x,y)*S,p+new Vector2(x2,y2)*S,color,1.4f*S);
        switch(name)
        {
            case "New design":
                Line(5,4,7,2);Line(7,2,9,4);Line(9,4,7,7);Line(7,7,0,13);Line(0,13,13,13);Line(13,13,7,7);
                Line(15,4,15,10);Line(12,7,18,7);break;
            case "New folder":
                Line(1,5,1,14);Line(1,5,6,5);Line(6,5,8,7);Line(8,7,14,7);Line(1,14,10,14);
                Line(15,9,15,16);Line(12,12.5f,18,12.5f);break;
            case "Settings":
                dl.AddCircle(p+new Vector2(9,9)*S,5*S,color,16,1.4f*S);
                dl.AddCircle(p+new Vector2(9,9)*S,2*S,color,12,1.3f*S);
                for(int i=0;i<8;i++)
                {
                    float angle=i*MathF.PI/4;
                    var direction=new Vector2(MathF.Cos(angle),MathF.Sin(angle));
                    dl.AddLine(p+(new Vector2(9)+direction*5)*S,p+(new Vector2(9)+direction*8)*S,color,2*S);
                }
                break;
            case "Import":
                Line(9,1,9,11);Line(5,7,9,11);Line(13,7,9,11);Line(2,11,2,15);Line(2,15,16,15);Line(16,15,16,11);break;
            default:
                Line(1,3,16,3);Line(16,3,10,10);Line(10,10,10,16);Line(10,16,7,14);Line(7,14,7,10);Line(7,10,1,3);
                if(count>0)dl.AddText(p+new Vector2(20,-1)*S,color,count.ToString());
                break;
        }
        if(ImGui.IsItemHovered())ImGui.SetTooltip(name);
        return clicked;
    }

    private LibraryDesign[] SearchAndFilters()
    {
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X-18*S-(ImGui.GetFrameHeight()+(FilterCount>0?16*S:0))-ImGui.GetStyle().ItemSpacing.X);
        WorkspacePanels.Search("##filter",wardrobe.AppearanceMode?"Search presets":"Search designs...",ref filter,128);
        ImGui.SameLine();
        if(IconAction("Wardrobe filters",FilterCount))ImGui.OpenPopup("filters");
        AutoOpen("filters","filters");
        var anchor=ImGui.GetItemRectMax()+new Vector2(-12,8)*S;
        if(!WorkspaceControls.BeginPicker("filters",330,425,anchor))return MatchingDesigns();
        try
        {
            WorkspaceControls.PickerHeading("Wardrobe filters");
            WorkspacePanels.Checkbox("Only available glamours",ref onlyAvailable);
            if(ImGui.IsItemHovered())ImGui.SetTooltip("Show gear wearable by your current Glamourer race and gender, including unowned items.");
            foreach(var group in WardrobeMetadata.Filters)
            {
                if(group=="Classification")ImGui.Separator();
                ImGui.PushID(group);
                try { DrawFilter(group); }
                finally { ImGui.PopID(); }
            }
            ImGui.Separator();
            WorkspacePanels.Checkbox("Favourites only",ref onlyFavourites);
            if(ImGui.SmallButton("Clear filters"))
            {
                onlyAvailable=false;onlyFavourites=false;
                foreach(var chosen in filters.Values)chosen.Clear();
            }
            var result=MatchingDesigns();
            var count=$"{result.Length} matching design{(result.Length==1?"":"s")}";
            ImGui.SameLine();ImGui.SetCursorPosX(ImGui.GetCursorPosX()+Math.Max(0,ImGui.GetContentRegionAvail().X-ImGui.CalcTextSize(count).X));
            ImGui.TextDisabled(count);
            return result;
        }
        finally { WorkspaceControls.EndPicker(); }
    }

    private void DrawFilter(string group)
    {
        ImGui.AlignTextToFramePadding();ImGui.TextUnformatted(group);
        ImGui.SameLine(112*S);
        var chosen=filters[group];
        var summary="Any";
        if(chosen.Count>0)
        {
            var first=chosen.First();
            float available=ImGui.GetContentRegionAvail().X;
            ImGui.PushStyleColor(ImGuiCol.Button,new Vector4(.12f,.31f,.31f,1));
            ImGui.PushStyleColor(ImGuiCol.Border,new Vector4(.42f,.87f,.72f,1));
            if(ImGui.Button(first+"  ×",new Vector2(Math.Min(available*.68f,ImGui.CalcTextSize(first+"  ×").X+16*S),0)))
                chosen.Remove(first);
            ImGui.PopStyleColor(2);
            if(ImGui.IsItemHovered())ImGui.SetTooltip("Remove "+first);
            ImGui.SameLine();
            summary=chosen.Count>1?"+"+(chosen.Count-1):"";
        }
        ImGui.SetNextItemWidth(-1);
        if(ChoiceControls.BeginSelect("##choices",summary))
        {
            try
            {
                SearchOptions();
                if(ImGui.Selectable("Any",chosen.Count==0))chosen.Clear();
                // Selection changes the same set used to build the options.
                foreach(var option in Options(group).Where(x=>WardrobeMetadata.ContainsText(x,optionSearch)).ToArray())
                    if(ImGui.Selectable(option,chosen.Contains(option),ImGuiSelectableFlags.DontClosePopups))
                        {if(!chosen.Add(option))chosen.Remove(option);}
            }
            finally { ImGui.EndCombo(); }
        }
    }

    private LibraryDesign[] MatchingDesigns()
    {
        var words=filter.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        bool filtered=FilterCount>0;
        return wardrobe.Designs.Where(d=>words.All(word=>d.Name.Contains(word,StringComparison.OrdinalIgnoreCase)
            || d.Metadata.Any(t=>WardrobeMetadata.ContainsText(t.Value,word))
            || WardrobeMetadata.ContainsText(WardrobeMetadata.Single(WardrobeMetadata.Intended,d.Metadata),word)
            || WardrobeMetadata.ContainsText(WardrobeMetadata.Single(WardrobeMetadata.Gender,d.Metadata),word)
            || wardrobe.JobTerms(d.Id).Any(term=>term.Contains(word,StringComparison.OrdinalIgnoreCase)))
            && (!filtered || WardrobeMetadata.Matches(d.Metadata,filters,()=>wardrobe.WeaponTerms(d.Id)))
            && (!onlyFavourites || wardrobe.IsFavourite(d.Id)) && (!onlyAvailable || wardrobe.Wearable(d.Id))).ToArray();
    }

    private IEnumerable<string> Options(string group)
    {
        if(group==WardrobeMetadata.Weapon)
            return wardrobe.Designs.SelectMany(d=>wardrobe.WeaponTerms(d.Id)).Where(name=>name.Length>0 && !name.All(char.IsUpper))
                .Concat(filters[group]).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase);
        var existing=wardrobe.KnownTags.Where(WardrobeLibrary.VisibleTag).Select(WardrobeMetadata.Decode).Where(t=>t.Group==group).Select(t=>t.Value);
        return WardrobeMetadata.Defaults[group].Concat(existing).Concat(filters[group])
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private void SearchOptions()
    {
        if(ImGui.IsWindowAppearing()){optionSearch="";ImGui.SetKeyboardFocusHere();}
        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##options","Search options",ref optionSearch,80);
    }

    private void TagSummary()
    {
        var tags=wardrobe.Tags.Where(WardrobeLibrary.VisibleTag).Select(WardrobeMetadata.Decode).ToArray();
        var jobs=wardrobe.Slots(false).Where(slot=>slot.Key.StartsWith("MainHand") && slot.Item.Id!=0)
            .SelectMany(slot=>slot.Item.Jobs.Split(['/',',','|'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
            .Select(job=>WardrobeMetadata.JobAliases.GetValueOrDefault(job,job))
            .Where(job=>WardrobeMetadata.JobAliases.Values.Contains(job,StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        for(int i=0;i<jobs.Length;i++){
            if(i>0 && ImGui.GetContentRegionAvail().X<90*S){WorkspacePanels.Badge("+"+(jobs.Length-i),accent:true);if(ImGui.IsItemHovered())ImGui.SetTooltip(string.Join(" / ",jobs.Skip(i)));ImGui.SameLine(0,12*S);break;}
            WorkspacePanels.Badge(jobs[i],accent:true,icon:wardrobe.JobIcon(jobs[i]));ImGui.SameLine(0,12*S);
        }
        var chips=WardrobeMetadata.Categories.SelectMany(g=>tags.Where(t=>t.Group==g).Select(t=>t.Value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();int shown=0;
        foreach(var chip in chips){if(ImGui.GetContentRegionAvail().X<ImGui.CalcTextSize(chip).X+75*S)break;WorkspacePanels.Badge(chip);shown++;if(shown<chips.Length)ImGui.SameLine(0,10*S);}
        if(shown<chips.Length)WorkspacePanels.Badge("+"+(chips.Length-shown));
    }

    private string audienceSearch="";

    private void AudienceField(string group,WardrobeTag[] tags)
    {
        bool jobs=group==WardrobeMetadata.Intended;
        string current=WardrobeMetadata.Single(group,tags);
        bool inline=ImGui.GetContentRegionAvail().X>230*S;
        ImGui.AlignTextToFramePadding();ImGui.TextUnformatted(group);
        if(inline)ImGui.SameLine();
        var popup="choose-"+group;
        var width=ImGui.GetContentRegionAvail().X;
        if(WorkspacePanels.SelectButton("field-"+group,current,new Vector2(width,ImGui.GetFrameHeight()),ImGui.IsPopupOpen(popup)))
        {
            audienceSearch="";ImGui.OpenPopup(popup);
        }
        var min=ImGui.GetItemRectMin();var max=ImGui.GetItemRectMax();
        AutoOpen(group,popup);
        if(!WorkspaceControls.BeginPicker(popup,Math.Max(width/S,jobs?285:188),jobs?334:202,min+new Vector2(0,max.Y-min.Y+4*S)))return;
        string? chosen=null;
        try
        {
            WorkspaceControls.PickerHeading(group);
            if(jobs)
            {
                if(ImGui.IsWindowAppearing())ImGui.SetKeyboardFocusHere();
                ImGui.SetNextItemWidth(-1);
                bool changed=ImGui.InputTextWithHint("##audience-search","Search roles, jobs or abbreviations",ref audienceSearch,80);
                ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize,8*S);
                bool visible=ImGui.BeginChild("role-list",new Vector2(-1,234*S));
                ImGui.PopStyleVar();
                try
                {
                    if(visible)
                    {
                        if(changed)ImGui.SetScrollY(0);
                        bool any=false;
                        foreach(var (section,values) in WardrobeMetadata.Audience)
                        {
                            var matches=values.Where(v=>WardrobeMetadata.ContainsText(v,audienceSearch.Trim())).ToArray();
                            if(matches.Length==0)continue;
                            if(any)ImGui.Separator();
                            ImGui.TextDisabled(section);
                            foreach(var value in matches)Choice(value);
                            any=true;
                        }
                        if(!any)ImGui.TextDisabled("No matching roles or jobs");
                    }
                }
                finally { ImGui.EndChild(); }
            }
            else foreach(var value in Options(group))Choice(value);
            if(chosen!=null)ImGui.CloseCurrentPopup();
        }
        finally { WorkspaceControls.EndPicker(); }
        if(chosen!=null && !current.Equals(chosen,StringComparison.OrdinalIgnoreCase))
            wardrobe.EditTags(tags.Where(t=>t.Group==group).Select(t=>t.Raw).ToArray(),
                chosen==WardrobeMetadata.Defaults[group][0]?null:WardrobeMetadata.Encode(group,chosen));

        void Choice(string value)
        {
            bool selected=current.Equals(value,StringComparison.OrdinalIgnoreCase);
            var pos=ImGui.GetCursorScreenPos();
            var rowWidth=ImGui.GetContentRegionAvail().X;
            ImGui.PushStyleVar(ImGuiStyleVar.SelectableTextAlign,new Vector2(0,.5f));
            if(ImGui.Selectable(value,selected,ImGuiSelectableFlags.DontClosePopups,new Vector2(0,23*S)))chosen=value;
            ImGui.PopStyleVar();
            var draw=ImGui.GetWindowDrawList();
            if(jobs && WardrobeMetadata.JobAliases.TryGetValue(value,out var abbr))
                draw.AddText(new Vector2(pos.X+rowWidth-ImGui.CalcTextSize(abbr).X-19*S,pos.Y+(23*S-ImGui.GetTextLineHeight())/2),ImGui.GetColorU32(ImGuiCol.TextDisabled),abbr);
            if(selected)
            {
                var tick=pos+new Vector2(rowWidth-10*S,10*S);
                draw.AddLine(tick-new Vector2(4,0)*S,tick+new Vector2(-1,3)*S,WorkspacePanels.Accent,1.6f*S);
                draw.AddLine(tick+new Vector2(-1,3)*S,tick+new Vector2(5,-4)*S,WorkspacePanels.Accent,1.6f*S);
            }
        }
    }

    private void DrawDetails()
    {
        var tags=wardrobe.Tags.Where(WardrobeLibrary.VisibleTag).Select(WardrobeMetadata.Decode).ToArray();
        if(ImGui.BeginTable("audience",2,ImGuiTableFlags.SizingStretchSame))
        {
            try
            {
                ImGui.TableNextColumn();AudienceField(WardrobeMetadata.Gender,tags);
                ImGui.TableNextColumn();AudienceField(WardrobeMetadata.Intended,tags);
            }
            finally { ImGui.EndTable(); }
        }
        foreach(var group in WardrobeMetadata.Categories)
        {
            ImGui.Spacing();ImGui.Separator();ImGui.Spacing();ImGui.PushID(group);
            ImGui.AlignTextToFramePadding();ImGui.TextUnformatted(group);
            float left=ImGui.GetCursorPosX()+101*S;
            ImGui.SameLine();ImGui.SetCursorPosX(left);
            var selected=tags.Where(t=>t.Group==group).GroupBy(t=>t.Value,StringComparer.OrdinalIgnoreCase).ToArray();
            foreach(var set in selected)
            {
                bool dot=group=="Color" && Swatches.ContainsKey(set.Key);
                var label=(dot?"    ":"")+set.Key+"  ×";
                if(ImGui.GetCursorPosX()>left+1 && ImGui.CalcTextSize(label).X+12*S>ImGui.GetContentRegionAvail().X)
                    {ImGui.NewLine();ImGui.SetCursorPosX(left);}
                if(ImGui.Button(label))wardrobe.EditTags(set.Select(t=>t.Raw).ToArray(),null);
                if(dot)ImGui.GetWindowDrawList().AddCircleFilled(ImGui.GetItemRectMin()+new Vector2(10*S,ImGui.GetItemRectSize().Y/2),4*S,Swatches[set.Key]);
                if(ImGui.IsItemHovered())ImGui.SetTooltip("Remove "+set.Key);
                ImGui.SameLine();
            }
            if(ImGui.GetContentRegionAvail().X<22*S){ImGui.NewLine();ImGui.SetCursorPosX(left);}
            if(ImGui.Button("+")){newTag="";ImGui.OpenPopup("add");}
            AutoOpen("tag-"+group,"add");
            if(WorkspaceControls.BeginPicker("add",240,242))
            {
                WorkspaceControls.PickerHeading("Add "+(group==WardrobeMetadata.General?"tag":group.ToLowerInvariant()));
                if(ImGui.IsWindowAppearing())ImGui.SetKeyboardFocusHere();
                ImGui.SetNextItemWidth(-1);
                bool enter=ImGui.InputTextWithHint("##new","Find or create",ref newTag,80,ImGuiInputTextFlags.EnterReturnsTrue);
                var typed=newTag.Trim();
                var choices=Options(group).Where(v=>!selected.Any(t=>t.Key.Equals(v,StringComparison.OrdinalIgnoreCase))
                    && v.Contains(typed,StringComparison.OrdinalIgnoreCase)).OrderByDescending(v=>v.Equals(typed,StringComparison.OrdinalIgnoreCase))
                    .ThenBy(v=>v,StringComparer.OrdinalIgnoreCase).ToArray();
                string? add=null;
                if(ImGui.BeginChild("suggestions",new Vector2(-1,Math.Clamp(choices.Length,1,5)*24*S)))
                {
                    foreach(var value in choices)if(ImGui.Selectable(value,typed.Length>0 && value==choices[0]))add=value;
                    if(choices.Length==0)ImGui.TextDisabled("No matching tags");
                }
                ImGui.EndChild();
                bool canCreate=typed.Length>0 && WardrobeLibrary.VisibleTag(typed) && !selected.Any(t=>t.Key.Equals(typed,StringComparison.OrdinalIgnoreCase));
                if(canCreate && !choices.Contains(typed,StringComparer.OrdinalIgnoreCase) && ImGui.SmallButton($"Create \"{typed}\""))add=typed;
                if(enter)add=choices.FirstOrDefault() ?? (canCreate?typed:null);
                if(add!=null){wardrobe.EditTags([],WardrobeMetadata.Encode(group,add));ImGui.CloseCurrentPopup();}
                WorkspaceControls.EndPicker();
            }
            ImGui.PopID();
        }
        ImGui.Spacing();ImGui.Separator();ImGui.Spacing();
    }

    private bool appearanceSettingsPage;
    private void SettingsNavigation()
    {
        WorkspacePanels.Heading("Settings",18);UiFontHeights["SettingsNavigation"]=ImGui.GetTextLineHeight();
        ImGui.Spacing();ImGui.Separator();ImGui.Spacing();
        if(ImGui.Button("Back to wardrobe",new Vector2(-1,0))){wardrobe.DiscardGlobalAppearance();settingsOpen=false;}
        ImGui.Spacing();
        if(ImGui.Selectable("Ownership and exports",!appearanceSettingsPage)){appearanceSettingsPage=false;wardrobe.DiscardGlobalAppearance();}
        if(ImGui.Selectable("Appearance",appearanceSettingsPage))appearanceSettingsPage=true;
    }
    private void SettingsPage()
    {
        WorkspacePanels.Heading(appearanceSettingsPage?"Appearance":"Ownership and exports",22);UiFontHeights["SettingsFields"]=ImGui.GetTextLineHeight();
        ImGui.Spacing();
        if(appearanceSettingsPage)
        {
          var global=wardrobe.GlobalAppearanceSettings.ToArray();
          if(global.Length==0)ImGui.TextWrapped("Update Aetherform to use native appearance settings.");
          else WorkspacePanels.Section("global-appearance","Global Miqo’te appearance",()=>{
            ImGui.TextWrapped("Select one or more Penumbra collections for each option. Select Off to clear them. Penumbra assignments determine which characters use the appearance.");
            foreach(var setting in global)WorkspacePanels.Row(setting.Key,setting.Label,()=>{
                var next=setting.Value;
                if(setting.Kind=="MultiChoice")
                {
                    var selected=WardrobeFormState.CollectionValues(setting.Value).ToHashSet(StringComparer.Ordinal);
                    string Name(string id)=>setting.ChoiceLabels?.GetValueOrDefault(id)??id;
                    string summary=selected.Count==0?"Off":string.Join(", ",selected.Select(Name));
                    if(ImGui.BeginCombo("##collections",summary))
                    {
                        try
                        {
                            if(ImGui.Selectable("Off",selected.Count==0,ImGuiSelectableFlags.DontClosePopups))selected.Clear();
                            foreach(string id in setting.Choices)
                                if(ImGui.Selectable(Name(id)+"##"+id,selected.Contains(id),ImGuiSelectableFlags.DontClosePopups))
                                {if(!selected.Remove(id))selected.Add(id);}
                            next=Newtonsoft.Json.JsonConvert.SerializeObject(selected.Order(StringComparer.Ordinal));
                        }
                        finally{ImGui.EndCombo();}
                    }
                }
                else next=ChoiceControls.Select("##value",setting.Value,setting.Choices.Select(c=>new ChoiceOption(c,setting.ChoiceLabels?.GetValueOrDefault(c)??c)).ToArray());
                if(next!=setting.Value)wardrobe.SetGlobalAppearance(setting.Key,next);
            });
            ImGui.TextWrapped("Ear-tip colour is saved in each appearance preset. Vanilla-ear tufts and highlight tips are not available yet.");
            ImGui.BeginDisabled(!wardrobe.GlobalAppearanceDirty);
            if(ImGui.Button("Apply##appearance"))wardrobe.ApplyGlobalAppearance();ImGui.SameLine();
            if(ImGui.Button("Discard##appearance"))wardrobe.DiscardGlobalAppearance();ImGui.EndDisabled();
            if(wardrobe.GlobalAppearanceStatus.Length>0)ImGui.TextWrapped(wardrobe.GlobalAppearanceStatus);
          });
          return;
        }
        WorkspacePanels.Section("ownership","Ownership restrictions",()=>{
            ImGui.TextWrapped("Choose which sources require an item in your dresser, armoire, inventory, armoury chest or equipped gear.");
            ImGui.Spacing();
            foreach(var (key,label) in new[]{("Store","Online Store / Mog Station"),("Events","Seasonal events"),("PvP","PvP"),("Other","Other in-game sources")})
                WorkspacePanels.Row(key,label,()=>{
                    bool required=wardrobe.RequireOwnership(key);bool next=Controls.Switch("##required",required);
                    if(next!=required)wardrobe.SetRequireOwnership(key,next);
                });
            ImGui.TextDisabled("Enabled sources require ownership. Changes save automatically.");
        });
        WorkspacePanels.Section("allowances","Additional allowances",()=>{
            WorkspacePanels.Row("marketable","Marketable gear",()=>{
                bool allowed=!wardrobe.RequireOwnership("Marketable"),next=Controls.Switch("##allow",allowed);
                if(next!=allowed)wardrobe.SetRequireOwnership("Marketable",!next);
            });
            WorkspacePanels.Row("duties","Completed duty drops",()=>{
                bool allowed=!wardrobe.RequireOwnership("CompletedDuties"),next=Controls.Switch("##allow",allowed);
                if(next!=allowed)wardrobe.SetRequireOwnership("CompletedDuties",!next);
            });
            WorkspacePanels.Row("past-series","Unavailable past PvP series gear",()=>{
                bool allowed=!wardrobe.RequireOwnership("PastPvPSeries"),next=Controls.Switch("##allow",allowed);
                if(next!=allowed)wardrobe.SetRequireOwnership("PastPvPSeries",!next);
            });
            ImGui.TextWrapped("Past series allows exclusive rewards from previous PvP series only. Current series and rewards available from vendors or other sources still require ownership.");
            ImGui.TextWrapped("Enabled allowances permit unowned items. Duty completion is saved per character and covers direct drops and loot coffers, rather than token purchases or augmented versions.");
            ImGui.TextWrapped("Unknown sources require ownership unless another allowance applies. A design's ownership bypass still takes precedence.");
        });
        WorkspacePanels.Section("exports","Item exports",()=>{
            ImGui.TextWrapped("Copy unique item IDs, names, slots and cached ownership from all designs, including alternate weapons and paired offhands.");
            ImGui.Spacing();float width=Math.Max(1,(ImGui.GetContentRegionAvail().X-ImGui.GetStyle().ItemSpacing.X-12*S)/2);
            ImGui.BeginDisabled(!wardrobe.CanExport || !wardrobe.HasCharacter);
            if(ImGui.Button("Copy missing gear",new Vector2(width,34*S)))wardrobe.ExportGear(true);
            ImGui.EndDisabled();ImGui.SameLine();ImGui.BeginDisabled(!wardrobe.CanExport);
            if(ImGui.Button("Copy all design items",new Vector2(width,34*S)))wardrobe.ExportGear(false);
            ImGui.EndDisabled();ImGui.Spacing();
            ImGui.TextWrapped("Missing gear includes physically unowned store/event items, even when exempt. An incomplete cache is marked Unconfirmed. Log in to export missing gear for your character.");
            if(wardrobe.ExportStatus.Length>0){ImGui.Spacing();ImGui.TextWrapped(wardrobe.ExportStatus);}
        });
    }
}
