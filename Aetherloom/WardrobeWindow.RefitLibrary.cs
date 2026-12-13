using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    // Only item IDs and body inputs leave the wardrobe. No design names, paths or assignments.
    internal string RefitLibrary()
    {
        if(!LocalReady || objects.LocalPlayer is not {} player)return "";
        var shapes=new JArray();
        foreach(var plan in Plans.Properties().Select(p=>p.Value).OfType<JObject>().Where(p=>WardrobeAppearance.IsPreset(p)))
        {
            var state=(JObject?)plan["Aetherform"]?.DeepClone()??new JObject();
            WardrobeFormState.RemoveLegacy(state);
            foreach(var (field,index) in new[]{("Race",0),("Gender",1),("Clan",4)})
                state["$"+field.ToLowerInvariant()]=(plan["Customize"]?[field]?.Value<int>("Value")??player.Customize[index]).ToString();
            shapes.Add(state);
        }
        return new JObject {["Items"]=JArray.FromObject(GetDesignItemIds()),["Shapes"]=shapes}.ToString(Newtonsoft.Json.Formatting.None);
    }
}
