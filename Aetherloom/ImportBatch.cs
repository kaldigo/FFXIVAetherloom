using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class ImportBatch
{
    internal static (int Created,Guid First,bool Changed) Merge(JObject candidate,WardrobeImport batch,string destination,bool library)
    {
        var folders=(JArray)(candidate["Folders"]??=new JArray());
        var known=folders.Values<string>().OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var plans=(JObject)candidate["Plans"]!;
        int created=0,initial=folders.Count;
        Guid first=Guid.Empty;
        void AddFolder(string path)
        {
            if(path==""||known.Contains(path))return;
            var parent=WardrobeLibrary.Parent(path);
            if(!library||!WardrobeLibrary.Managed(path)||parent!=""&&!known.Contains(parent)
                ||string.IsNullOrWhiteSpace(WardrobeLibrary.Label(path)))
                throw new InvalidDataException("The import destination is invalid or was removed.");
            folders.Add(path);known.Add(path);
        }
        if(batch.Folders.Count+batch.Plates.Count>0)AddFolder(destination);
        foreach(var folder in batch.Folders)AddFolder(destination+folder);
        foreach(var plate in batch.Plates)
        {
            if(plate.Id==Guid.Empty||string.IsNullOrWhiteSpace(plate.Name))throw new InvalidDataException("Invalid imported design.");
            if(first==Guid.Empty)first=plate.Id;
            if(plans.ContainsKey(plate.Id.ToString()))continue;
            string folder=destination+plate.Folder;
            AddFolder(folder);
            var tags=plate.Tags.Where(WardrobeLibrary.VisibleTag).Append(WardrobeLibrary.Tag).Distinct(StringComparer.OrdinalIgnoreCase);
            var gear=new JObject();
            foreach(var (slot,item) in plate.Items)
                gear[slot]=new JObject{["ItemId"]=item.Id,["Stain"]=item.First,["Stain2"]=item.Second,["Apply"]=true,["ApplyStain"]=true};
            plans[plate.Id.ToString()]=new JObject{["Name"]=plate.Name.Trim(),["Folder"]=folder,["Equipment"]=gear,["Customize"]=new JObject(),["Tags"]=new JArray(tags)};
            created++;
        }
        return (created,first,created!=0||initial!=folders.Count);
    }
}
