using System.Numerics;
using AetherglassUI;
using Dalamud.Bindings.ImGui;

namespace Aetherloom;

internal sealed partial class WardrobeLayout
{
    internal bool BrowserFitsViewport {get;private set;}=true;
    internal Vector2? CrestTogglePoint {get;private set;}
    private WardrobeSlot? browserSlot;
    private Guid browserOwner;
    private WardrobeGearFilter browserFilter=new();
    private WardrobeItem? browserItem;
    private WardrobeItem[] browserResults=[];
    private bool browserDirty;
    private long browserOptionsAt;
    private string browserJobSearch="",browserDutyQuery="";
    private string[] browserDuties=[];
    private object? browserOwnership;
    private string browserSort="Name";
    private WardrobeSetting[] browserSettings=[];
    private Dictionary<string,string> browserOptions=[];
    private void OpenGearBrowser(WardrobeSlot slot)
    {
        browserOwner=wardrobe.Selected;browserSlot=slot;browserItem=slot.Item;browserFilter=new(Search:search,Job:slot.Key.StartsWith("MainHand")?gearJob:"",Availability:itemFilter);
        browserDuties=wardrobe.Catalog(slot.Key).Where(i=>i.Sources.Split('|').Any(s=>s is "Dungeons" or "Trials" or "Raids")).Select(i=>i.SourceDetail).Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        browserDirty=true;browserOwnership=null;SelectBrowserItem(slot.Item);
    }
    private void SelectBrowserItem(WardrobeItem item)
    {
        browserItem=item;browserSettings=BrowserSettings(item.Id);
        browserOptions=wardrobe.SavedGearSettings(item.Id).ToDictionary(p=>p.Key,p=>p.Value);
        foreach(var setting in browserSettings)browserOptions.TryAdd(setting.Key,setting.Value);
        browserOptionsAt=Environment.TickCount64+1200;
    }
    private WardrobeSetting[] BrowserSettings(uint item)
    {
        if(WardrobeWeapons.IsEmptyItem(item))return [];
        var settings=wardrobe.GearSettings(item);
        if(wardrobe.GearCrest(browserSlot!.Key,item) is {} crest)
            settings=settings.Prepend(new(WardrobeCrests.Option,"FC emblem","Game","Toggle",crest?"true":"false",[]));
        return settings.ToArray();
    }
    private void CloseGearBrowser(){browserSlot=null;browserItem=null;wardrobe.EndGearPreview();}
    private void ExpandedGearBrowser()
    {
        if(browserSlot==null)return;
        if(browserOwner!=wardrobe.Selected || wardrobe.AppearanceMode){CloseGearBrowser();return;}
        var vp=ImGui.GetMainViewport();var size=ImGui.GetContentRegionAvail()-new Vector2(20,8)*S;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX()+10*S);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,new Vector2(12*S));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding,8*S);
        bool open=true;
        bool visible=ImGui.BeginChild("expanded-gear",size,true,ImGuiWindowFlags.AlwaysUseWindowPadding|ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse);
        try
        {
            if(!visible)return;
            WorkspacePanels.Surface(ImGui.GetWindowPos(),ImGui.GetWindowSize());
            var browserPos=ImGui.GetWindowPos();var browserEnd=browserPos+ImGui.GetWindowSize();
            BrowserFitsViewport=browserPos.X>=vp.WorkPos.X-1 && browserPos.Y>=vp.WorkPos.Y-1 && browserEnd.X<=vp.WorkPos.X+vp.WorkSize.X+1 && browserEnd.Y<=vp.WorkPos.Y+vp.WorkSize.Y+1;
            if(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)&&ImGui.IsKeyPressed(ImGuiKey.Escape))open=false;
            ImGui.SetWindowFontScale(1);WorkspacePanels.Heading("Select "+browserSlot.Label.ToLowerInvariant()+" gear",20);
            ImGui.SameLine();ImGui.SetCursorPosX(ImGui.GetWindowWidth()-40*S);if(WorkspaceControls.CloseButton("close-browser",26*S,"Close gear browser"))open=false;
            ImGui.Separator();
            WorkspacePanels.Footer("gear-browser",48,()=>WorkspaceControls.SplitInset("browser-panes",8,
                new("filters",Math.Min(286,ImGui.GetContentRegionAvail().X/S*.22f),BrowserFilters,true,false,1,4),new("results",1,BrowserResults,false,false,1,4),new("item-preview",Math.Min(390,ImGui.GetContentRegionAvail().X/S*.30f),BrowserPreview,true,false,1,4)),()=>
            {
                if(WorkspacePanels.TextAction("empty","Empty slot","clothing")){wardrobe.RemoveItem(browserSlot.Key);CloseGearBrowser();return;}
                ImGui.SameLine();ImGui.BeginDisabled(wardrobe.InvisibleItem(browserSlot.Key)==0);
                if(WorkspacePanels.TextAction("invisible","Invisible","invisible")){wardrobe.SetInvisible(browserSlot.Key);CloseGearBrowser();ImGui.EndDisabled();return;}
                ImGui.EndDisabled();ImGui.SameLine();
                ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(),ImGui.GetWindowWidth()-240*S));
                if(ImGui.Button("Cancel",new Vector2(100*S,32*S))){CloseGearBrowser();return;}
                ImGui.SameLine();ImGui.BeginDisabled(browserItem==null);
                if(WorkspacePanels.PrimaryButton("Use item",new Vector2(100*S,32*S)) && browserItem is {} item)
                {wardrobe.CommitGear(browserSlot.Key,item.Id,browserOptions);CloseGearBrowser();}
                ImGui.EndDisabled();
            },1f);
        }
        finally{ImGui.EndChild();ImGui.PopStyleVar(2);if(!open)CloseGearBrowser();}
    }
    private void BrowserFilters()
    {
        UiFontHeights["BrowserFilters"]=ImGui.GetTextLineHeight();
        WorkspacePanels.Heading("Filters",16);ImGui.SameLine();ImGui.SetCursorPosX(ImGui.GetWindowWidth()-65*S);
        if(WorkspacePanels.TextAction("clear","Clear")){browserFilter=new(Availability:browserFilter.Availability);browserDirty=true;}ImGui.Separator();
        if(WorkspacePanels.FilterHeading("availability-heading","Availability")){
            string mode=WorkspacePanels.Segments("availability",browserFilter.Availability,["Owned","All","Missing"]);
            if(mode!=browserFilter.Availability){browserFilter=browserFilter with{Availability=mode};browserDirty=true;}
        }
        Gap();
        if(WorkspacePanels.FilterHeading("jobs-heading","Job / role")){
            var roles=new[]{"Tanks","Healers","Melee","Ranged","Casters","Crafters","Gatherers"}.Select(role=>new ChoiceOption("role:"+role,role));
            var jobs=roles.Concat(wardrobe.WeaponJobs.OrderBy(j=>j.Name).Select(j=>new ChoiceOption(j.Key,j.Name+" ("+j.Key+")"))).Prepend(new ChoiceOption("","All jobs")).ToArray();
            ImGui.SetNextItemWidth(-1);var job=ChoiceControls.Select("##browser-job",browserFilter.Job,jobs.Where(j=>j.Id.Length==0||j.Id==browserFilter.Job||j.Id.Contains(browserJobSearch,StringComparison.OrdinalIgnoreCase)||j.Label.Contains(browserJobSearch,StringComparison.OrdinalIgnoreCase)).ToArray());
            if(job!=browserFilter.Job){browserFilter=browserFilter with{Job=job};browserDirty=true;}
            ImGui.SetNextItemWidth(-1);WorkspacePanels.Search("##job-search","Job name or abbreviation",ref browserJobSearch,80);
        }
        Gap();
        if(WorkspacePanels.FilterHeading("source-heading","Source")){
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new Vector2(6,4)*S);
            foreach(var route in new[]{"Crafting","Gil vendors","Dungeons","Trials","Raids","Tomestones","Scrips","Hunts","Quests","PvP","Seasonal events","Online Store","Unknown"}){
                var selected=browserFilter.Source.Split('|',StringSplitOptions.RemoveEmptyEntries).ToHashSet();bool active=selected.Contains(route);
                if(WorkspacePanels.Checkbox(route,ref active)){if(active)selected.Add(route);else selected.Remove(route);browserFilter=browserFilter with{Source=string.Join('|',selected.Order())};browserDirty=true;}
            }ImGui.PopStyleVar();
            if(browserFilter.Source.Split('|').Any(s=>s is "Dungeons" or "Trials" or "Raids")){
                ImGui.SetNextItemWidth(-1);if(ChoiceControls.BeginSelect("##source-duty",browserFilter.DutySearch.Length>0?browserFilter.DutySearch:"Any source duty")){
                    ImGui.SetNextItemWidth(-1);WorkspacePanels.Search("##find-duty","Search source duties",ref browserDutyQuery,100);
                    if(ImGui.Selectable("Any source duty",browserFilter.DutySearch.Length==0)){browserFilter=browserFilter with{DutySearch=""};browserDirty=true;}
                    if(ImGui.BeginChild("duties",new Vector2(260*S,160*S)))foreach(var duty in browserDuties.Where(d=>d.Contains(browserDutyQuery,StringComparison.OrdinalIgnoreCase)))
                        if(ImGui.Selectable(duty,browserFilter.DutySearch==duty)){browserFilter=browserFilter with{DutySearch=duty};browserDirty=true;ImGui.CloseCurrentPopup();}
                    ImGui.EndChild();ImGui.EndCombo();
                }
            }
        }
        Gap();Range("Equip level",browserFilter.MinLevel,browserFilter.MaxLevel,100,(a,b)=>browserFilter=browserFilter with{MinLevel=a,MaxLevel=b});
        Gap();Range("Item level",browserFilter.MinItemLevel,browserFilter.MaxItemLevel,999,(a,b)=>browserFilter=browserFilter with{MinItemLevel=a,MaxItemLevel=b});
        Gap();if(WorkspacePanels.FilterHeading("dye-heading","Dye channels")){
            string dye=WorkspacePanels.Segments("channels",browserFilter.DyeChannels switch{-1=>"Any",0=>"None",1=>"1",_=>"2"},["Any","None","1","2"]);
            if(dye=="Any")dye="-1";else if(dye=="None")dye="0";
            if(int.TryParse(dye,out int channels)&&channels!=browserFilter.DyeChannels){browserFilter=browserFilter with{DyeChannels=channels};browserDirty=true;}
        }
        Gap();WorkspacePanels.Row("wearability","Wearable by current appearance",()=>{bool next=Controls.Switch("##wearable",browserFilter.WearableOnly);if(next!=browserFilter.WearableOnly){browserFilter=browserFilter with{WearableOnly=next};browserDirty=true;}},labelFraction:.75f,fieldWidth:40,right:true);
        void Gap(){ImGui.Dummy(new Vector2(0,3*S));ImGui.Separator();ImGui.Dummy(new Vector2(0,2*S));}
        void Range(string label,int low,int high,int max,Action<int,int> set){
            ImGui.PushID(label);bool wide=ImGui.GetContentRegionAvail().X>218*S;bool open=WorkspacePanels.FilterHeading("range",label);
            if(open){if(wide)ImGui.SameLine(112*S);
                float field=wide?Math.Max(34*S,(ImGui.GetContentRegionAvail().X-25*S)/2):Math.Max(1,(ImGui.GetContentRegionAvail().X-25*S)/2);
                ImGui.SetNextItemWidth(field);bool changed=ImGui.InputInt("##low",ref low,0);ImGui.SameLine(0,4*S);ImGui.TextUnformatted("-");ImGui.SameLine(0,4*S);ImGui.SetNextItemWidth(field);changed|=ImGui.InputInt("##high",ref high,0);
                if(changed){set(Math.Clamp(low,0,max),Math.Clamp(high,0,max));browserDirty=true;}
            }ImGui.PopID();
        }
    }
    private void BrowserResults()
    {
        var query=browserFilter.Search;ImGui.SetNextItemWidth(-230*S);
        if(WorkspacePanels.Search("##browser-search","Search item names",ref query,150)){browserFilter=browserFilter with{Search=query};browserDirty=true;}
        ImGui.SameLine();ImGui.SetNextItemWidth(140*S);
        var sort=ChoiceControls.Select("##sort",browserSort,new[]{"Name","Equip level","Item level"}.Select(v=>new ChoiceOption(v,v)).ToArray());
        if(sort!=browserSort){browserSort=sort;browserDirty=true;}
        if(browserDirty || !ReferenceEquals(browserOwnership,wardrobe.OwnershipSnapshot))
        {
            var items=wardrobe.Catalog(browserSlot!.Key).Where(i=>browserFilter.Matches(i,wardrobe.Availability(i.Id)));
            browserResults=(browserSort switch{"Equip level"=>items.OrderByDescending(i=>i.Level).ThenBy(i=>i.Name),"Item level"=>items.OrderByDescending(i=>i.ItemLevel).ThenBy(i=>i.Name),_=>items.OrderBy(i=>i.Name)}).ToArray();
            browserOwnership=wardrobe.OwnershipSnapshot;browserDirty=false;
        }
        ImGui.SameLine();ImGui.AlignTextToFramePadding();ImGui.TextDisabled($"{browserResults.Length} items");
        float stride=66*S+ImGui.GetStyle().ItemSpacing.Y,height=ImGui.GetContentRegionAvail().Y;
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
                if(WorkspacePanels.ItemCard("gear-"+item.Id,item.Name,detail,$"{item.Jobs}   Lv. {item.Level}   IL {item.ItemLevel}",status,wardrobe.Icon(item.Icon),browserItem?.Id==item.Id,browserItem?.Id==item.Id&&browserSettings.Length>0||wardrobe.SavedGearSettings(item.Id).Count>0))SelectBrowserItem(item);
            }
            if(browserResults.Length==0)ImGui.TextWrapped("No matching gear. Try All availability or clear a filter.");
        }
        ImGui.EndChild();
    }
    private void BrowserPreview()
    {
        CrestTogglePoint=null;
        UiFontHeights["BrowserPreview"]=ImGui.GetTextLineHeight();
        if(browserItem is not {} item)return;
        if(Environment.TickCount64>=browserOptionsAt)
        {
            browserSettings=BrowserSettings(item.Id);browserOptionsAt=Environment.TickCount64+1200;
            foreach(var setting in browserSettings)browserOptions.TryAdd(setting.Key,setting.Value);
        }
        wardrobe.PreviewGear(browserSlot!.Key,item.Id,browserOptions);
        float height=Math.Max(160*S,ImGui.GetContentRegionAvail().Y-(browserSettings.Length*38+185)*S);
        if(ImGui.BeginChild("browser-character",new Vector2(0,height),false,ImGuiWindowFlags.NoScrollbar|ImGuiWindowFlags.NoScrollWithMouse))wardrobe.DrawPreview();
        ImGui.EndChild();
        WorkspacePanels.CameraToolbar("browser-camera",wardrobe.AdjustCamera,wardrobe.ResetCamera);
        ImGui.Spacing();
        WorkspacePanels.Heading(item.Name,19);ImGui.TextDisabled(item.SourceDetail);ImGui.Spacing();
        ImGui.SetWindowFontScale(1);
        if(WardrobeWeapons.IsEmptyItem(item.Id))return;
        WorkspacePanels.Panel("gear-config","Gear configuration",()=>{
        foreach(var setting in browserSettings)
        {
            ImGui.PushID(setting.Key);WorkspacePanels.Row("setting",setting.Label,()=>
            {
                string current=browserOptions.GetValueOrDefault(setting.Key,setting.Value);
                if(setting.Kind=="Toggle")
                {bool next=Controls.Switch("##toggle",current=="true");browserOptions[setting.Key]=next?"true":"false";
                    if(setting.Key==WardrobeCrests.Option)CrestTogglePoint=(ImGui.GetItemRectMin()+ImGui.GetItemRectMax())/2;}
                else browserOptions[setting.Key]=ChoiceControls.Select("##choice",current,setting.Choices.Select(v=>new ChoiceOption(v,v.StartsWith("[AL]",StringComparison.OrdinalIgnoreCase)?v[4..].Trim():v)).ToArray());
            },fieldWidth:setting.Kind=="Toggle"?40:0,right:true);ImGui.PopID();
        }
        ImGui.Separator();bool pending=wardrobe.GearConfigurationStatus.Contains("pending",StringComparison.OrdinalIgnoreCase);
        WorkspacePanels.Note(wardrobe.GearConfigurationStatus);if(pending)ImGui.TextDisabled("Showing available model");
        },false,browserSettings.Any(s=>s.Group=="Game")?"Game / Aetherform":"Aetherform",accentHeader:false);
    }
}
