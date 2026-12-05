using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeFolderTrees
{
    internal static string Key(bool appearance)=>appearance?"AppearanceFolders":"Folders";

    // Preserve every existing folder. Appearance-only branches (including empty children)
    // move to their own tree; shared parents exist in both trees. Ambiguous empty folders
    // retain their legacy wardrobe ownership. Design IDs and contents are unchanged.
    internal static bool Migrate(JObject document)
    {
        if(!WardrobeStore.IsLocal(document) || document["AppearanceFolders"] is JArray)return false;
        var plans=(document["Plans"] as JObject??new()).Properties().Select(p=>p.Value).OfType<JObject>()
            .Select(p=>(Folder:p.Value<string>("Folder")??"",Appearance:WardrobeAppearance.IsPreset(p))).ToArray();
        var paths=(document["Folders"] as JArray??new()).Values<string>().OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach(var plan in plans)
            for(var path=plan.Folder;WardrobeLibrary.Managed(path);path=WardrobeLibrary.Parent(path))paths.Add(path);
        foreach(var path in paths.ToArray())
            for(var parent=WardrobeLibrary.Parent(path);WardrobeLibrary.Managed(parent);parent=WardrobeLibrary.Parent(parent))paths.Add(parent);
        var outfits=new HashSet<string>(StringComparer.Ordinal);var appearances=new HashSet<string>(StringComparer.Ordinal);
        int Usage(string path)=>plans.Where(plan=>WardrobeLibrary.Within(plan.Folder,path)).Aggregate(0,(flags,plan)=>flags|(plan.Appearance?2:1));
        foreach(var path in paths){
            int usage=Usage(path);
            if(usage==0){
                int inherited=0;
                for(var parent=WardrobeLibrary.Parent(path);parent.Length>0 && inherited==0;parent=WardrobeLibrary.Parent(parent))inherited=Usage(parent);
                usage=inherited==2?2:1;
            }
            if((usage&1)!=0)outfits.Add(path);
            if((usage&2)!=0)appearances.Add(path);
        }
        document["Folders"]=new JArray(outfits.Order(StringComparer.Ordinal));
        document["AppearanceFolders"]=new JArray(appearances.Order(StringComparer.Ordinal));
        return true;
    }
}
