using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

string pluginPath=Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving+=(_,name)=>new[]{Path.GetDirectoryName(pluginPath)!,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XIVLauncher/addon/Hooks/dev")}.Select(p=>Path.Combine(p,name.Name+".dll")).Where(File.Exists).Select(AssemblyLoadContext.Default.LoadFromAssemblyPath).FirstOrDefault();
var assembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(pluginPath);
const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
var windowType=assembly.GetType("Aetherloom.WardrobeWindow",true)!;
var window=RuntimeHelpers.GetUninitializedObject(windowType);
void Field(string name,object value)=>windowType.GetField(name,flags)!.SetValue(window,value);
var api=DispatchProxy.Create(windowType.GetField("plugin",flags)!.FieldType,typeof(Api));
Field("plugin",api);
var jsonType=Assembly.Load("Newtonsoft.Json").GetType("Newtonsoft.Json.Linq.JObject",true)!;
object Json(string text)=>jsonType.GetMethod("Parse",[typeof(string)])!.Invoke(null,[text])!;
Field("appliedFormPlan",Json("""{"Kind":"Appearance","Aetherform":{"customise:preset":"template:test"},"Customize":{"Race":{"Value":4}}}"""));
Field("appliedFormSession","original|");
bool Reconnect(){Field("nextFormReconnect",0L);object?[] values=[null];return (bool)windowType.GetMethod("ReconnectLiveForm",flags)!.Invoke(window,values)!;}
void Check(bool condition,string message){if(!condition)throw new Exception(message);}
Api.Session="original";Check(Reconnect()&&Api.Applies==0,"Unchanged session reapplied the design.");
Api.Session="";Check(Reconnect()&&Api.Applies==0,"Unavailable/older Aetherform lost the saved design.");
Api.Session="updated";Api.Error="Still loading";Check(!Reconnect()&&Api.Applies==1,"Failed reconnect was reported as applied.");
Api.Error="";Check(Reconnect()&&Api.Applies==2,"New Aetherform did not receive the saved design.");
Check(Reconnect()&&Api.Applies==2,"Successful reconnect kept reapplying.");
Api.Session="penumbra-reloaded";Check(Reconnect()&&Api.Applies==3,"Penumbra reset did not restore the design.");
Api.Revision="changed-body-or-morph";Check(Reconnect()&&Api.Applies==4,"Changed AF body or morph did not refresh the live override.");
Check(Reconnect()&&Api.Applies==4,"Unchanged AF preset revision kept reapplying.");
Check(Api.Payload.Contains("customise:preset"),"Reconnect dropped the Customise+ selection.");
var layoutType=assembly.GetType("Aetherloom.WardrobeLayout",true)!;
var layout=RuntimeHelpers.GetUninitializedObject(layoutType);
foreach(uint empty in new[]{0u,uint.MaxValue-130,uint.MaxValue-384-37})
{
    var settings=(System.Collections.IEnumerable)windowType.GetMethod("GearSettings",flags)!.Invoke(window,[empty])!;
    Check(!settings.Cast<object>().Any(),"An empty gear slot returned body/appearance settings.");
    var browser=(Array)layoutType.GetMethod("BrowserSettings",flags)!.Invoke(layout,[empty])!;
    Check(browser.Length==0,"An empty browser selection requested gear settings.");
}
Console.WriteLine("Actual wardrobe reconnect passed: unchanged, unavailable, failed retry, plugin update, Penumbra reset and preserved morph selection.");
Console.WriteLine("Empty and unequipped gear sentinels return no configuration controls or IPC requests.");

// Invoke actual wardrobe persistence and ownership save without a game session.
string storageRoot=Path.Combine(Path.GetTempPath(),"al-save-check-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(storageRoot);
try
{
    string savedFile=Path.Combine(storageRoot,"wardrobe.json");Field("file",savedFile);
    object document=Json("{\"Plans\":{}}");
    void Persist(object value)=>windowType.GetMethod("Persist",flags)!.Invoke(window,[value]);
    Persist(document);var stamp=File.GetLastWriteTimeUtc(savedFile);
    using(var active=new FileStream(savedFile,FileMode.Open,FileAccess.Read,FileShare.Read))Persist(document);
    Check(stamp==File.GetLastWriteTimeUtc(savedFile),"Wardrobe save replaced an identical in-use file.");
    using(var active=new FileStream(savedFile,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
    {
        Persist(Json("{\"Plans\":{\"changed\":true}}"));
        using var old=new StreamReader(active);Check(!old.ReadToEnd().Contains("changed")&&File.ReadAllText(savedFile).Contains("changed"),"Wardrobe edit truncated an open reader.");
    }
    var ownershipType=assembly.GetType("Aetherloom.WardrobeOwnership",true)!;var ownership=RuntimeHelpers.GetUninitializedObject(ownershipType);
    void OwnershipField(string name,object value)=>ownershipType.GetField(name,flags)!.SetValue(ownership,value);
    OwnershipField("_directory",storageRoot);OwnershipField("_character",1UL);
    OwnershipField("_snapshot",assembly.GetType("Aetherloom.OwnershipSnapshot",true)!.GetConstructors(flags).Single(c=>c.GetParameters().Length==6).Invoke(new object?[6]));
    OwnershipField("_log",DispatchProxy.Create(ownershipType.GetField("_log",flags)!.FieldType,typeof(StorageLog)));
    void SaveOwnership(){OwnershipField("_dirty",true);ownershipType.GetMethod("Save",flags)!.Invoke(ownership,null);Check(!(bool)ownershipType.GetField("_dirty",flags)!.GetValue(ownership)!,"Ownership save failed or retained dirty state.");}
    SaveOwnership();string cache=Path.Combine(storageRoot,"wardrobe-0000000000000001.json");stamp=File.GetLastWriteTimeUtc(cache);
    using(var active=new FileStream(cache,FileMode.Open,FileAccess.Read,FileShare.Read))SaveOwnership();
    Check(stamp==File.GetLastWriteTimeUtc(cache),"Ownership save replaced identical in-use cache bytes.");
    Check(!Directory.EnumerateFiles(storageRoot,"*.tmp").Any(),"Actual wardrobe/ownership save leaked staging files.");
    Console.WriteLine("Actual wardrobe and ownership persistence passed active-reader reuse, atomic edit and staging-cleanup checks.");
}
finally
{
    if(!Path.GetFullPath(storageRoot).StartsWith(Path.GetFullPath(Path.GetTempPath())+"al-save-check-",StringComparison.OrdinalIgnoreCase))throw new Exception("Unexpected save test directory.");
    Directory.Delete(storageRoot,true);
}

public class StorageLog:DispatchProxy
{
    protected override object? Invoke(MethodInfo? method,object?[]? args)=>null;
}

public class Api:DispatchProxy
{
    public static string Session="",Revision="",Error="",Payload="";public static int Applies;
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {var gate=DispatchProxy.Create(method!.ReturnType,typeof(Gate));((Gate)gate).Label=(string)args![0]!;return gate;}
}
public class Gate:DispatchProxy
{
    public string Label="";
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        if(method!.Name=="get_HasFunction")return true;
        if(Label=="Aetherform.GetAppearanceCapabilities.V1")return "{\"Session\":\""+Api.Session+"\",\"Revision\":\""+Api.Revision+"\",\"Overlays\":true,\"OverlayLists\":true}";
        if(Label=="Aetherform.ApplyWardrobeContext.V1"){Api.Applies++;Api.Payload=(string)args![2]!;return Api.Error;}
        throw new NotSupportedException(Label);
    }
}
