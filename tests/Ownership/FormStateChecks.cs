using Newtonsoft.Json.Linq;
using Aetherloom;

internal static class FormStateChecks
{
    internal static void Run()
    {
        var saved=JObject.Parse("""{"appearance:overlay:clan-marks:enabled":"true","appearance:ear-tips":"Highlights","integration:aetherform.integration.aetherstripe":"Moon Muted","nail:Finger1":"#ABCDEF"}""");
        string before=saved.ToString();
        var legacy=WardrobeFormState.ForCapabilities(saved,false);
        if(legacy.Properties().Any(p=>p.Name.StartsWith("appearance:"))||legacy.Value<string>("nail:Finger1")!="#ABCDEF"||!legacy.ContainsKey("integration:aetherform.integration.aetherstripe"))throw new Exception("Old-provider fallback lost supported saved choices.");
        var partial=WardrobeFormState.ForCapabilities(saved,true,false);
        if(partial.ContainsKey("appearance:ear-tips")||!partial.ContainsKey("appearance:overlay:clan-marks:enabled"))throw new Exception("Independent native capabilities were ignored.");
        var native=WardrobeFormState.ForCapabilities(saved,true,true);native["appearance:ear-tips"]="Off";
        if(before!=saved.ToString()||WardrobeFormState.ForCapabilities(saved,true,true).Count!=4)throw new Exception("Capability filtering mutated saved native choices.");
        var snapshot=JObject.Parse("""{"Revision":"original","Tails":"Everyone","Ears":"Self","ReplacementEars":true}""");
        var draft=WardrobeFormState.GlobalValues(snapshot);draft["Tails"]="Off";
        if(snapshot.Value<string>("Tails")!="Everyone"||draft.ContainsKey("appearance:ear-tips")||draft.Count!=3)throw new Exception("Global draft changed live settings or included preset options.");
    }
}
