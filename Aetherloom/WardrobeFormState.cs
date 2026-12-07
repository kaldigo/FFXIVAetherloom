using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeFormState
{
    internal static JObject ForCapabilities(JObject saved,bool native,bool earTips=false)
    {
        var state=(JObject)saved.DeepClone();
        foreach(var property in state.Properties().Where(p=>p.Name=="appearance:ear-tips"?!earTips:!native&&p.Name.StartsWith("appearance:",StringComparison.Ordinal)).ToArray())property.Remove();
        return state;
    }
    internal static JObject GlobalValues(JObject snapshot)=>new(){["Tails"]=snapshot.Value<string>("Tails")??"Off",["Ears"]=snapshot.Value<string>("Ears")??"Off",["ReplacementEars"]=(snapshot.Value<bool?>("ReplacementEars")??true)?"true":"false"};
}
