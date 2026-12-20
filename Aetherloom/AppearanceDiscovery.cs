using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class AppearanceDiscovery
{
    internal const string Morph="customise:preset";
    internal static JObject Settings(JObject? preset,JObject plan)
    {
        var changes=(JObject?)plan["Aetherform"]?.DeepClone()??new();
        if(!WardrobeAppearance.IsPreset(plan))changes.Remove(Morph);
        return WardrobeAppearance.MergeSettings(preset?["Aetherform"] as JObject,changes);
    }

    // A linked appearance is fixed. Unlinked overrides must work with manual
    // selection, any assignment winner and the no-base case.
    internal static void SkinInputs(JObject result,JObject? preset,JObject plan)
    {
        var effective=WardrobeBase.Compose(preset?["Customize"] as JObject,plan["Customize"] as JObject??new());
        foreach(var (field,key) in new[]{("SkinColor","$skin"),("HairColor","$hair"),
            ("Highlights","$highlights"),("HighlightsColor","$highlight"),("Gender","$gender"),("Clan","$clan"),("Race","$race")})
            if(effective[field]?["Value"] is JValue value)result[key]=value.ToString();
    }

    internal static IEnumerable<(JObject? Base,JObject Plan)> Requests(JObject plans,bool bake=false)
    {
        var all=plans.Properties().Where(p=>p.Value is JObject).ToArray();
        var presets=all.Where(p=>WardrobeAppearance.IsPreset((JObject)p.Value)).ToArray();
        foreach(var p in presets)yield return ((JObject)p.Value,(JObject)p.Value);
        foreach(var entry in all)
        {
            var plan=(JObject)entry.Value;
            if(WardrobeAppearance.IsPreset(plan))continue;
            bool layout=plan["Customize"] is JObject look&&new[]{"Race","Gender","Clan"}.Any(k=>look[k]?["Apply"]?.Value<bool>()==true);
            bool settings=plan["Aetherform"] is JObject state&&state.Properties().Any(p=>p.Name!=Morph);
            bool linkedColour=bake&&plan["Customize"] is JObject edits&&new[]{"HairColor","Highlights","HighlightsColor"}
                .Any(k=>edits[k]?.Value<bool>("Apply")==true);
            if(!settings&&!layout&&!linkedColour)continue;
            if(WardrobeAppearance.Id(plan["BaseDesign"]) is {} id&&plans[id.ToString()] is JObject linked&&WardrobeAppearance.IsPreset(linked))
                yield return (linked,plan);
            else
            {
                yield return (null,plan);
                foreach(var p in presets)yield return ((JObject)p.Value,plan);
            }
        }
    }
}
