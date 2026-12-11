using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeFormState
{
    internal static bool LegacyIntegration(string key)=>key is "integration:aetherform.integration.aetherstripe" or "integration:aetherform.integration.aethertuft";
    internal static void RemoveLegacy(JObject state){foreach(var property in state.Properties().Where(p=>LegacyIntegration(p.Name)).ToArray())property.Remove();}
    internal static JObject ForCapabilities(JObject saved,bool native,bool earTips=false,bool multiColor=false,bool lists=false)
    {
        var state=(JObject)saved.DeepClone();
        RemoveLegacy(state);
        foreach(var property in state.Properties().Where(p=>p.Name=="appearance:ear-tips"?!earTips:!native&&p.Name.StartsWith("appearance:",StringComparison.Ordinal)).ToArray())property.Remove();
        if(!lists)state.Remove(WardrobeOverlays.Order);
        if(!multiColor)foreach(var property in state.Properties().Where(p=>p.Name.StartsWith(WardrobeOverlays.Prefix,StringComparison.Ordinal)&&p.Name.Contains(":custom:",StringComparison.Ordinal)).ToArray())property.Remove();
        return state;
    }
    internal static string[] CollectionValues(string encoded)
    {
        try{return Newtonsoft.Json.JsonConvert.DeserializeObject<string[]>(encoded)??[];}
        catch(Newtonsoft.Json.JsonException){return [];}
    }
    internal static JObject GlobalValues(JObject snapshot)=>new(){["Tails"]=snapshot.Value<string>("Tails")??"[]",["Ears"]=snapshot.Value<string>("Ears")??"[]",["ReplacementEars"]=(snapshot.Value<bool?>("ReplacementEars")??true)?"true":"false"};
}
