using System.Numerics;
using AetherglassUI;
using Dalamud.Bindings.ImGui;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    internal bool BrowserFitsViewport {get;private set;}=true;
    private WardrobeSlot? browserSlot;
    private Guid browserOwner;
    private WardrobeGearFilter browserFilter=new();
    private WardrobeItem? browserItem;
    private WardrobeItem[] browserResults=[];
    private bool browserDirty;
    private long browserOptionsAt;
    private string browserJobSearch="";
    private object? browserOwnership;
    private string browserSort="Name";
    private WardrobeSetting[] browserSettings=[];
    private Dictionary<string,string> browserOptions=[];
    private void OpenGearBrowser(WardrobeSlot slot)
    {
        browserOwner=wardrobe.Selected;browserSlot=slot;browserItem=slot.Item;browserFilter=new(Search:search,Job:slot.Key.StartsWith("MainHand")?gearJob:"",Availability:itemFilter);
        browserDirty=true;browserOwnership=null;SelectBrowserItem(slot.Item);
    }
    private void SelectBrowserItem(WardrobeItem item)
    {
        browserItem=item;browserSettings=wardrobe.GearSettings(item.Id).ToArray();
        browserOptions=wardrobe.SavedGearSettings(item.Id).ToDictionary(p=>p.Key,p=>p.Value);
        foreach(var setting in browserSettings)browserOptions.TryAdd(setting.Key,setting.Value);
        browserOptionsAt=Environment.TickCount64+1200;
    }
    private void CloseGearBrowser(){browserSlot=null;browserItem=null;wardrobe.EndGearPreview();}
    private void ExpandedGearBrowser()
    {
        if(browserSlot==null)return;
        if(browserOwner!=wardrobe.Selected || wardrobe.AppearanceMode){CloseGearBrowser();return;}
        var vp=ImGui.GetMainViewport();var size=Vector2.Min(new Vector2(1560,960)*S,vp.WorkSize-new Vector2(24*S));
        ImGui.SetNextWindowSize(size,ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowPos(vp.WorkPos+(vp.WorkSize-size)/2,ImGuiCond.Appearing);
        ImGui.PushStyleColor(ImGuiCol.WindowBg,new Vector4(25/255f,32/255f,46/255f,1));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,new Vector2(12*S));
        ImGui.SetNextWindowSizeConstraints(Vector2.Min(new Vector2(950,600)*S,vp.WorkSize-new Vector2(24*S)),vp.WorkSize);
        bool open=true;
        bool visible=ImGui.Begin("Select "+browserSlot.Label.ToLowerInvariant()+" gear###expanded-gear",ref open,ImGuiWindowFlags.NoCollapse|ImGuiWindowFlags.NoTitleBar);
        try
        {
            if(!visible)return;
            var browserPos=ImGui.GetWindowPos();var browserEnd=browserPos+ImGui.GetWindowSize();
            BrowserFitsViewport=browserPos.X>=vp.WorkPos.X-1 && browserPos.Y>=vp.WorkPos.Y-1 && browserEnd.X<=vp.WorkPos.X+vp.WorkSize.X+1 && browserEnd.Y<=vp.WorkPos.Y+vp.WorkSize.Y+1;
            if(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)&&ImGui.IsKeyPressed(ImGuiKey.Escape))open=false;
            ImGui.SetWindowFontScale(1.6f);ImGui.TextUnformatted("Select "+browserSlot.Label.ToLowerInvariant()+" gear");ImGui.SetWindowFontScale(1.15f);
            ImGui.SameLine();ImGui.SetCursorPosX(ImGui.GetWindowWidth()-40*S);if(WorkspaceControls.CloseButton("close-browser",26*S,"Close gear browser"))open=false;
            ImGui.Separator();
            WorkspacePanels.Footer("gear-browser",48,()=>WorkspaceControls.SplitInset("browser-panes",8,
                new("filters",Math.Min(280,ImGui.GetContentRegionAvail().X/S*.22f),BrowserFilters,true,false,1.15f),new("results",1,BrowserResults,false,false,1.15f),new("item-preview",Math.Min(390,ImGui.GetContentRegionAvail().X/S*.30f),BrowserPreview,true,false,1.15f)),()=>
            {
                if(ImGui.Button("Empty slot")){wardrobe.RemoveItem(browserSlot.Key);CloseGearBrowser();return;}
                ImGui.SameLine();ImGui.BeginDisabled(wardrobe.InvisibleItem(browserSlot.Key)==0);
                if(ImGui.Button("Invisible")){wardrobe.SetInvisible(browserSlot.Key);CloseGearBrowser();ImGui.EndDisabled();return;}
                ImGui.EndDisabled();ImGui.SameLine();
                ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(),ImGui.GetWindowWidth()-240*S));
                if(ImGui.Button("Cancel",new Vector2(100*S,32*S))){CloseGearBrowser();return;}
                ImGui.SameLine();ImGui.BeginDisabled(browserItem==null);
                if(WorkspacePanels.PrimaryButton("Use item",new Vector2(100*S,32*S)) && browserItem is {} item)
                {wardrobe.CommitGear(browserSlot.Key,item.Id,browserOptions);CloseGearBrowser();}
                ImGui.EndDisabled();
            },1.15f);
        }
        finally{ImGui.End();ImGui.PopStyleVar();ImGui.PopStyleColor();if(!open)CloseGearBrowser();}
    }
    private void BrowserFilters()
    {
        ImGui.TextUnformatted("Filters");ImGui.SameLine();
        if(ImGui.SmallButton("Clear")){browserFilter=new(Availability:browserFilter.Availability);browserDirty=true;}
        ImGui.Separator();
        var mode=WorkspacePanels.Segments("availability",browserFilter.Availability,["Owned","All","Missing"]);
        if(mode!=browserFilter.Availability){browserFilter=browserFilter with{Availability=mode};browserDirty=true;}
        ImGui.Spacing();ImGui.TextUnformatted("Job / role");
        var roles=new[]{"Tanks","Healers","Melee","Ranged","Casters","Crafters","Gatherers"}.Select(role=>new ChoiceOption("role:"+role,role));
        var jobs=roles.Concat(wardrobe.WeaponJobs.OrderBy(j=>j.Name).Select(j=>new ChoiceOption(j.Key,j.Name+" ("+j.Key+")"))).Prepend(new ChoiceOption("","All jobs / roles")).ToArray();
        ImGui.SetNextItemWidth(-1);ImGui.InputTextWithHint("##job-search","Job name or abbreviation",ref browserJobSearch,80);
        ImGui.SetNextItemWidth(-1);
        var job=ChoiceControls.Select("##browser-job",browserFilter.Job,jobs.Where(j=>j.Id.Length==0||j.Id==browserFilter.Job||j.Id.Contains(browserJobSearch,StringComparison.OrdinalIgnoreCase)||j.Label.Contains(browserJobSearch,StringComparison.OrdinalIgnoreCase)).ToArray());
        if(job!=browserFilter.Job){browserFilter=browserFilter with{Job=job};browserDirty=true;}
        ImGui.Spacing();ImGui.Separator();ImGui.Spacing();
        if(ImGui.TreeNodeEx("Source",ImGuiTreeNodeFlags.DefaultOpen|ImGuiTreeNodeFlags.NoTreePushOnOpen))
            foreach(var route in new[]{"Crafting","Gil vendors","Dungeons","Trials","Raids","Tomestones","Scrips","Hunts","Quests","PvP","Seasonal events","Online Store","Unknown"})
            {
                var selected=browserFilter.Source.Split('|',StringSplitOptions.RemoveEmptyEntries).ToHashSet();bool active=selected.Contains(route);
                if(WorkspacePanels.Checkbox(route,ref active)){if(active)selected.Add(route);else selected.Remove(route);browserFilter=browserFilter with{Source=string.Join('|',selected.Order())};browserDirty=true;}
            }
        if(browserFilter.Source.Split('|').Any(s=>s is "Dungeons" or "Trials" or "Raids"))
        {
            string duty=browserFilter.DutySearch;ImGui.SetNextItemWidth(-1);
            if(ImGui.InputTextWithHint("##duty-source","Dungeon, trial or raid name",ref duty,100)){browserFilter=browserFilter with{DutySearch=duty};browserDirty=true;}
        }
        ImGui.Spacing();
        void Range(string label,int low,int high,int max,Action<int,int> set)
        {
            ImGui.PushID(label);bool inline=ImGui.GetContentRegionAvail().X>=240*S;
            ImGui.AlignTextToFramePadding();ImGui.TextUnformatted(label);if(inline)ImGui.SameLine(100*S);
            float fieldWidth=inline?56*S:Math.Max(1,(ImGui.GetContentRegionAvail().X-ImGui.CalcTextSize("-").X-2*ImGui.GetStyle().ItemSpacing.X)/2);
            ImGui.SetNextItemWidth(fieldWidth);bool changed=ImGui.InputInt("##min",ref low,0);
            ImGui.SameLine();ImGui.AlignTextToFramePadding();ImGui.TextUnformatted("-");ImGui.SameLine();ImGui.SetNextItemWidth(fieldWidth);
            changed|=ImGui.InputInt("##max",ref high,0);if(changed){set(Math.Clamp(low,0,max),Math.Clamp(high,0,max));browserDirty=true;}ImGui.PopID();
        }
        Range("Equip level",browserFilter.MinLevel,browserFilter.MaxLevel,100,(a,b)=>browserFilter=browserFilter with{MinLevel=a,MaxLevel=b});
        Range("Item level",browserFilter.MinItemLevel,browserFilter.MaxItemLevel,999,(a,b)=>browserFilter=browserFilter with{MinItemLevel=a,MaxItemLevel=b});
        ImGui.Spacing();ImGui.TextUnformatted("Dye channels");
        string dye=WorkspacePanels.Segments("channels",browserFilter.DyeChannels switch{-1=>"Any",0=>"None",1=>"1",_=>"2"},["Any","None","1","2"]);
        if(dye=="Any")dye="-1";else if(dye=="None")dye="0";
        if(int.TryParse(dye,out int channels)&&channels!=browserFilter.DyeChannels){browserFilter=browserFilter with{DyeChannels=channels};browserDirty=true;}
        bool wearable=browserFilter.WearableOnly;
        if(WorkspacePanels.Checkbox("Wearable by current appearance",ref wearable)){browserFilter=browserFilter with{WearableOnly=wearable};browserDirty=true;}
    }
    private void BrowserResults()
    {
        var query=browserFilter.Search;ImGui.SetNextItemWidth(-135*S);
        if(ImGui.InputTextWithHint("##browser-search","Search item names",ref query,150)){browserFilter=browserFilter with{Search=query};browserDirty=true;}
        ImGui.SameLine();ImGui.SetNextItemWidth(122*S);
        var sort=ChoiceControls.Select("##sort",browserSort,new[]{"Name","Equip level","Item level"}.Select(v=>new ChoiceOption(v,v)).ToArray());
        if(sort!=browserSort){browserSort=sort;browserDirty=true;}
        if(browserDirty || !ReferenceEquals(browserOwnership,wardrobe.OwnershipSnapshot))
        {
            var items=wardrobe.Catalog(browserSlot!.Key).Where(i=>browserFilter.Matches(i,wardrobe.Availability(i.Id)));
            browserResults=(browserSort switch{"Equip level"=>items.OrderByDescending(i=>i.Level).ThenBy(i=>i.Name),"Item level"=>items.OrderByDescending(i=>i.ItemLevel).ThenBy(i=>i.Name),_=>items.OrderBy(i=>i.Name)}).ToArray();
            browserOwnership=wardrobe.OwnershipSnapshot;browserDirty=false;
        }
        ImGui.TextDisabled($"{browserResults.Length} items");
        float stride=80*S+ImGui.GetStyle().ItemSpacing.Y,height=ImGui.GetContentRegionAvail().Y;
        ImGui.SetNextWindowContentSize(new Vector2(0,browserResults.Length*stride));
        if(ImGui.BeginChild("gear-results",Vector2.Zero,false))
        {
            int first=Math.Clamp((int)(ImGui.GetScrollY()/stride)-1,0,browserResults.Length);
            int last=Math.Min(browserResults.Length,first+(int)(height/stride)+3);
            ImGui.SetCursorPosY(ImGui.GetCursorPosY()+first*stride);
            for(int i=first;i<last;i++)
            {
                var item=browserResults[i];string status=wardrobe.Availability(item.Id);
                if(status is "Inventory" or "Armoury Chest" or "Equipped" or "Glamour Dresser" or "Armoire")status="Owned";
                else if(status=="Source exemption")status="Exempt";
                string detail=item.SourceDetail.Length>0?item.SourceDetail:item.Sources.Replace('|',',');
                if(WorkspacePanels.ItemCard("gear-"+item.Id,item.Name,detail,$"{item.Jobs}   Lv. {item.Level}   IL {item.ItemLevel}",status,wardrobe.Icon(item.Icon),browserItem?.Id==item.Id))SelectBrowserItem(item);
            }
            if(browserResults.Length==0)ImGui.TextWrapped("No matching gear. Try All availability or clear a filter.");
        }
        ImGui.EndChild();
    }
    private void BrowserPreview()
    {
        if(browserItem is not {} item)return;
        if(Environment.TickCount64>=browserOptionsAt)
        {
            browserSettings=wardrobe.GearSettings(item.Id).ToArray();browserOptionsAt=Environment.TickCount64+1200;
            foreach(var setting in browserSettings)browserOptions.TryAdd(setting.Key,setting.Value);
        }
        wardrobe.PreviewGear(browserSlot!.Key,item.Id,browserOptions);
        float height=Math.Max(160*S,ImGui.GetContentRegionAvail().Y-(browserSettings.Length*42+155)*S);
        if(ImGui.BeginChild("browser-character",new Vector2(0,height),false,ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse))wardrobe.DrawPreview();
        ImGui.EndChild();
        WorkspacePanels.CameraToolbar("browser-camera",wardrobe.AdjustCamera,wardrobe.ResetCamera);
        ImGui.Spacing();
        ImGui.TextWrapped(item.Name);ImGui.TextDisabled(item.SourceDetail);ImGui.Spacing();
        WorkspacePanels.Section("gear-config","Gear configuration",()=>{
        foreach(var setting in browserSettings)
        {
            ImGui.PushID(setting.Key);WorkspacePanels.Row("setting",setting.Label,()=>
            {
                string current=browserOptions.GetValueOrDefault(setting.Key,setting.Value);
                if(setting.Kind=="Toggle")
                {bool next=Controls.Switch("##toggle",current=="true");browserOptions[setting.Key]=next?"true":"false";}
                else browserOptions[setting.Key]=ChoiceControls.Select("##choice",current,setting.Choices.Select(v=>new ChoiceOption(v,v.StartsWith("[AL]",StringComparison.OrdinalIgnoreCase)?v[4..].Trim():v)).ToArray());
            });ImGui.PopID();
        }
        ImGui.Spacing();ImGui.TextWrapped(wardrobe.GearConfigurationStatus);
        });
    }
}
