using Aetherloom;
using Newtonsoft.Json.Linq;

internal static class AppearanceDiscoveryChecks
{
    internal static void Run()
    {
        var first=Guid.NewGuid().ToString();
        var plans=new JObject();
        foreach(string id in new[]{first,Guid.NewGuid().ToString()})
            plans[id]=new JObject{["Kind"]="Appearance",["Aetherform"]=new JObject{["customise:preset"]=id,["nail:Finger1"]="#ffffff"}};
        plans["clothes"]=new JObject{["Equipment"]=new JObject(),["GearSettings"]=new JObject{["5"]="ignore"}};
        plans["override"]=new JObject{["Aetherform"]=new JObject{["customise:preset"]="ignored",["nail:Finger1"]="#000000"}};
        plans["linked"]=new JObject{["BaseDesign"]=first,["Aetherform"]=new JObject{["shape:motion:7"]="soft"}};
        var original=plans.DeepClone();
        var inputs=AppearanceDiscovery.Requests(plans).ToList();
        if(inputs.Count!=6||inputs.Any(x=>x.Plan==plans["clothes"]))throw new Exception("Unexpected preparation request.");
        foreach(var (preset,plan) in inputs)
        {
            var settings=AppearanceDiscovery.Settings(preset,plan);
            if(settings.Value<string>("customise:preset")!=preset?["Aetherform"]?.Value<string>("customise:preset"))
                throw new Exception("Outfit replaced the preset morph.");
            if(plan==plans["override"]&&settings.Value<string>("nail:Finger1")!="#000000")throw new Exception("Lost override.");
        }
        if(!JToken.DeepEquals(original,plans))throw new Exception("Library was mutated.");
        Console.WriteLine("Appearance discovery checks passed.");
    }
}
