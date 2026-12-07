using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeAppearance
{
    internal static bool MigrateBases(JObject document,Func<Guid,JObject?> read)
    {
        if(document["Plans"] is not JObject plans)return false;
        bool changed=false;
        foreach(var plan in plans.Properties().Select(p=>p.Value).OfType<JObject>().ToArray())
            if(!IsPreset(plan) && Id(plan["BaseDesign"]) is {} id && !plans.ContainsKey(id.ToString())
                && read(id) is {} original && original["Customize"] is JObject look && look.Value<uint>("ModelId")==0)
            {
                plans[id.ToString()]=new JObject{["Kind"]="Appearance",["Name"]=original.Value<string>("Name")??"Imported appearance",["Folder"]="",
                    ["Equipment"]=new JObject(),["Customize"]=look.DeepClone(),["Tags"]=new JArray(),["ImportedGlamourerBase"]=id.ToString()};
                changed=true;
            }
        return changed;
    }
    internal static bool VisibleSetting(string key)=>key is not ("body:Seam Connectors" or "body:Yet Another Skeleton")
        && !key.StartsWith("flag:Seam Connectors:",StringComparison.Ordinal)
        && !key.StartsWith("flag:Yet Another Skeleton:",StringComparison.Ordinal);
    internal static bool IsPreset(JObject? plan)=>plan?.Value<string>("Kind")=="Appearance";
    internal static Guid? Id(JToken? value)=>Guid.TryParse(value?.ToString(),out var id)?id:null;
    internal static Guid? Resolve(JObject? outfit,JObject character,bool assignments,IEnumerable<string> places,
        IEnumerable<string> jobs,Func<Guid,bool> exists)
    {
        if(Id(outfit?["BaseDesign"]) is {} explicitBase && exists(explicitBase))return explicitBase;
        if(assignments && WardrobeAssignment.Winner(WardrobeAssignment.Rules(character),places,jobs,exists) is {} winner)return winner.Design;
        return Id(character["SelectedAppearance"]) is {} selected && exists(selected)?selected:null;
    }
    internal static bool AssignedAppearance(JObject? outfit,JObject character,bool assignments,IEnumerable<string> places,
        IEnumerable<string> jobs,Func<Guid,bool> exists)
        => assignments && (Id(outfit?["BaseDesign"])!=null || WardrobeAssignment.Winner(WardrobeAssignment.Rules(character),places,jobs,exists)!=null);
    internal static JObject Compose(JObject? preset,JObject outfit)
    {
        var look=WardrobeBase.Compose(preset?["Customize"] as JObject,new());
        // Both libraries can store explicit game customization overrides.
        foreach(var (key,_,_) in WardrobeBase.Appearance)
            if(outfit[key] is JObject value && value.Value<bool>("Apply"))look[key]=value.DeepClone();
        return look;
    }
    internal static JObject MergeSettings(JObject? preset,JObject? overrides)
    {
        var result=preset==null?new JObject():(JObject)preset.DeepClone();
        if(overrides?.ContainsKey(WardrobeOverlays.Order)==true)WardrobeOverlays.Inherit(result);
        if(overrides!=null)result.Merge(overrides,new JsonMergeSettings{MergeArrayHandling=MergeArrayHandling.Replace});
        return result;
    }
}
