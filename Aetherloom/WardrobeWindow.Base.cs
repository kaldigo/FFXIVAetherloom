using Newtonsoft.Json.Linq;
using Dalamud.Plugin.Ipc.Exceptions;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    private readonly HashSet<Guid> favourites=[];
    private readonly Dictionary<Guid,LibraryDesign> bases=[];
    private ulong previewCharacter;
    private string? projectionError;
    public IEnumerable<LibraryDesign> Bases=>bases.Values;
    public Guid? LinkedBase=>Guid.TryParse(design.Value<string>("BaseDesign"),out var id)?id:null;
    public void SetBase(Guid? id)
    {
        if(Selected==Guid.Empty || (id.HasValue && !bases.ContainsKey(id.Value)))return;
        if(id.HasValue)design["BaseDesign"]=id.ToString();else design.Remove("BaseDesign");
        Save();
    }
    public bool IsFavourite(Guid id)=>favourites.Contains(id);
    public void ToggleFavouriteDesign()
    {
        if(!library.ContainsKey(Selected))return;
        if(!favourites.Add(Selected))favourites.Remove(Selected);
        Write();
    }
    public bool ScanBases(bool opening){MigrateAppearanceBases();IndexAppearanceBases();return false;}

    private bool ReadBase(JObject plan,out JObject? look,out string error)
    {
        look=null;error="";
        if(WardrobeAppearance.IsPreset(plan)){look=plan["Customize"] as JObject;return true;}
        if(plan["BaseDesign"]!=null)
        {
            if(WardrobeAppearance.Id(plan["BaseDesign"]) is not {} id)
            {error="Choose a valid local base appearance or No base appearance.";return false;}
            var source=IsAppearance(id)?Plans[id.ToString()] as JObject:GlamourerDesign(id);
            if(source?["Customize"] is not JObject appearance || appearance.Value<uint>("ModelId")!=0)
            {error="The linked base is unavailable. Restore its original file or choose a local appearance preset.";return false;}
            look=appearance;return true;
        }
        if(EffectiveAppearance(plan) is {} fallback)look=Plans[fallback.ToString()]?["Customize"] as JObject;
        return true;
    }
    internal Dictionary<Guid,string> ListDesigns(bool onlyFavourites)
    {
        if(!LocalReady)Refresh();
        return library.Values.Where(d=>!IsAppearance(d.Id) && (!onlyFavourites || IsFavourite(d.Id))).ToDictionary(d=>d.Id,d=>d.Name);
    }
    internal bool ApplyById(Guid id)
    {
        Message="";
        Refresh();
        if(!LocalReady || !library.ContainsKey(id)){Message="The wardrobe design is unavailable.";return false;}
        bool applied=ApplyDesignToCharacter(id,out var result,true);
        if(applied)AssignmentMode=false;
        Message=applied?"":result;
        return applied;
    }
    public bool RevertAll()
    {
        if(!HasCharacter || objects.LocalPlayer is not {} player){Message="Your character is unavailable.";return false;}
        try
        {
            // GetState also initializes Glamourer's state on a character with no previous edits.
            var (read,_)=plugin.GetIpcSubscriber<int,uint,(int,JObject?)>("Glamourer.GetState").InvokeFunc(player.ObjectIndex,0);
            if(read!=0){Message=$"Glamourer could not read your character (code {read}).";return false;}
            var code=plugin.GetIpcSubscriber<int,uint,ulong,int>("Glamourer.RevertState").InvokeFunc(player.ObjectIndex,0,6);
            if(code is not (0 or 1)){Message=$"Glamourer could not revert your character (code {code}).";return false;}
            CharacterSettings.Remove("AppliedFields");CharacterSettings.Remove("ActiveDesign");
            AppearanceCharacter.Remove("SelectedAppearance");ReleaseLiveForm();ModeRevision++;InvalidateLivePreview();
            followedEquipment=pendingEquipment=null;
            AssignmentMode=false;projection=null;Write();
            return true;
        }
        catch(IpcError){Message="Glamourer is unavailable.";return false;}
    }
}
