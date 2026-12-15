using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Newtonsoft.Json.Linq;

WorkflowChecks.Run();
string path=Path.GetFullPath(args[0]);
string sdk=Environment.GetEnvironmentVariable("DALAMUD_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XIVLauncher/addon/Hooks/dev");
AssemblyLoadContext.Default.Resolving+=(_,name)=>new[]{Path.GetDirectoryName(path)!,sdk}.Select(p=>Path.Combine(p,name.Name+".dll")).Where(File.Exists).Select(AssemblyLoadContext.Default.LoadFromAssemblyPath).FirstOrDefault();
var assembly=AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
var type=assembly.GetType("Aetherloom.WardrobeWindow",true)!;
var window=RuntimeHelpers.GetUninitializedObject(type);
void Field(string name,object value)=>type.GetField(name,F)!.SetValue(window,value);
object? Call(string method,params object?[] values)=>type.GetMethod(method,F)!.Invoke(window,values);
void Check(bool ok,string message){if(!ok)throw new Exception(message);}
var api=DispatchProxy.Create(type.GetField("plugin",F)!.FieldType,typeof(Api));Field("plugin",api);
Field("objects",DispatchProxy.Create(type.GetField("objects",F)!.FieldType,typeof(Objects)));
string folder=Path.Combine(Path.GetTempPath(),"aetherloom-binding-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
var collectionApi=Activator.CreateInstance(assembly.GetType("Aetherloom.PreviewCollectionApi",true)!,F,null,[api],null)!;
var collection=Activator.CreateInstance(assembly.GetType("Aetherloom.PreviewCollection",true)!,F,null,
    [collectionApi,folder,(Action<string>)(s=>Console.WriteLine(s)),null],null)!;
Field("previewCollections",collection);
try
{
    // The old implementation sent (200,0), making Glamourer resolve the
    // preview as the player. These checks invoke the actual shipped window code.
    var initial=(string)Call("ConfigurePreviewForm",200,new JObject())!;
    Check(initial=="","No-Aetherform preview failed: "+initial);
    Check(Api.Parent==-1 && Api.Target!=Guid.Empty && Api.Target!=Api.Source,"Preview still aliases the player or uses the player's writable collection.");
    Check(Api.SettingsRead && Api.Mods==2,"Effective inherited/temporary settings were not requested and installed.");
    Check(Api.DisabledCopied && Api.OptionsCopied,"Disabled mods, priorities or selected options changed.");
    var first=Api.Target;
    Check((string)Call("ConfigurePreviewForm",200,new JObject())! == "" && Api.Created==1,"Repeated preview failed or recreated its collection.");
    Api.Parent=0; // A native reload or external provider reset the parent map.
    Check((string)Call("ConfigurePreviewForm",200,new JObject())! == "" && Api.Parent==-1,
        "An existing preview did not reassert its isolated identity.");
    Api.Revision=1;
    Check((string)Call("ConfigurePreviewForm",200,new JObject())! == "" && Api.Created==2 && Api.Deleted.Contains(first),"Changed live mod settings were not refreshed.");
    Call("ReleasePreviewResources");
    Check(Api.Target==Guid.Empty && !Directory.GetFiles(folder).Any(),"Closing the window leaked collection or journal.");
    // Saved optional choices must not make preview depend on an absent provider.
    var saved=new JObject{["Aetherform"]=new JObject{["appearance:ear-tips"]="Highlights"}};
    Check((string)Call("ConfigurePreviewForm",200,saved)! == "" && Api.Parent==-1,"Saved optional choices broke the no-provider preview.");
    // Installing Aetherform changes the resource provider, never player identity.
    var prior=Api.Target;Api.Aetherform=true;
    Check((string)Call("ConfigurePreviewForm",200,new JObject())! == "" && Api.FormApplies==1 && Api.Parent==-1
        && Api.Deleted.Contains(prior),"Aetherform transition leaked the fallback collection or parented the actor.");
    Check(Api.Capabilities==1,"Repeated capabilities IPC within one preview configuration.");
    Call("ReleasePreviewResources");
    Api.Penumbra=false;Api.Aetherform=false;
    Check((string)Call("ConfigurePreviewForm",200,new JObject())! == "","Vanilla preview incorrectly required Penumbra.");
    Check((string)Call("ConfigurePreviewForm",0,new JObject())! != "","A live actor was accepted by preview binding.");
    Check(Api.LiveWrites==0,"Preview configuration touched the live player's collection or Glamourer state.");
    Console.WriteLine("Actual window and IPC adapter passed: no Aetherform, isolated identity, exact settings, repeat/refresh, cleanup, optional-provider transition and vanilla fallback.");
}
finally {((IDisposable)collection).Dispose();Directory.Delete(folder,true);}

public class Api:DispatchProxy
{
    public static readonly Guid Source=Guid.NewGuid();
    public static Guid Target;
    public static int Parent=0,Created,Mods,Revision,FormApplies,LiveWrites;
    public static int Capabilities;
    public static bool Aetherform,Penumbra=true,SettingsRead,DisabledCopied,OptionsCopied;
    public static HashSet<Guid> Deleted=[];
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {var gate=DispatchProxy.Create(method!.ReturnType,typeof(Gate));((Gate)gate).Label=(string)args![0]!;return gate;}
}
public class Gate:DispatchProxy
{
    public string Label="";
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        if(method!.Name is "get_HasFunction" or "get_HasAction")return Label.StartsWith("Aetherform.")?Api.Aetherform:Api.Penumbra;
        if(Label.StartsWith("Glamourer.")){Api.LiveWrites++;throw new Exception("Preview touched live Glamourer state.");}
        if(Label=="Aetherform.GetAppearanceCapabilities.V1"){Api.Capabilities++;return "{\"Overlays\":true,\"GlobalScopes\":true}";}
        if(Label=="Aetherform.ReleaseWardrobeContext.V1")return null;
        if(Label=="Aetherform.ApplyWardrobeContext.V1"){Api.FormApplies++;return "";}
        if(Label=="Penumbra.SetCutsceneParentIndex.V5")
        {
            if((int)args![0]!!=200 || (int)args[1]! !=-1){Api.LiveWrites++;throw new Exception("Player parent alias was assigned.");}
            Api.Parent=-1;return 0;
        }
        if(Label=="Penumbra.GetCollectionForObject.V5")return (true,true,((int)args![0]! ==0?Api.Source:Api.Target,"Collection"));
        if(Label=="Penumbra.GetAllModSettings")
        {
            Api.SettingsRead=(Guid)args![0]! ==Api.Source && !(bool)args[1]! && !(bool)args[2]! && (int)args[3]! ==0;
            if(!Api.SettingsRead)throw new Exception("Ignored effective mod settings.");
            return (0,new Dictionary<string,(bool,int,Dictionary<string,List<string>>,bool,bool)>
            {
                ["Body"]=(true,123+Api.Revision,new(){["Shape"]=["Selected"]},true,true),
                ["Disabled"]=(false,-4,new(),true,false),
            });
        }
        if(Label=="Penumbra.CreateTemporaryCollection.V6"){Api.Created++;return (0,Guid.NewGuid());}
        if(Label=="Penumbra.SetTemporaryModSettings.V5")
        {
            if((Guid)args![0]! ==Api.Source){Api.LiveWrites++;throw new Exception("Source collection was modified.");}
            var options=((bool,bool,int,IReadOnlyDictionary<string,IReadOnlyList<string>>))args[3]!;
            Api.Mods++;
            if((string)args[1]! =="Disabled")Api.DisabledCopied=!options.Item1&&!options.Item2&&options.Item3==-4;
            else Api.OptionsCopied=!options.Item1&&options.Item2&&options.Item3==123+Api.Revision&&options.Item4["Shape"].Single()=="Selected";
            return 0;
        }
        if(Label=="Penumbra.AssignTemporaryCollection.V5")
        {
            if((int)args![1]! !=200 || (bool)args[2]!){Api.LiveWrites++;throw new Exception("Unsafe assignment.");}
            Api.Target=(Guid)args[0]!;return 0;
        }
        if(Label=="Penumbra.DeleteTemporaryCollection.V5")
        {var target=(Guid)args![0]!;if(target==Api.Source)throw new Exception("Source collection deleted.");Api.Deleted.Add(target);if(Api.Target==target)Api.Target=Guid.Empty;return 0;}
        throw new NotSupportedException(Label+" / "+method.Name);
    }
}
public class Objects:DispatchProxy
{
    protected override object? Invoke(MethodInfo? method,object?[]? args)=>method!.Name=="get_Item"
        ?DispatchProxy.Create(method.ReturnType,typeof(GameObject)):throw new NotSupportedException(method.Name);
}
public class GameObject:DispatchProxy
{
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        if(method!.Name=="get_Address")return (nint)1234;
        if(method.Name=="get_Name")
        {
            var payload=method.ReturnType.Assembly.GetType("Dalamud.Game.Text.SeStringHandling.Payload",true)!;
            var text=method.ReturnType.Assembly.GetType("Dalamud.Game.Text.SeStringHandling.Payloads.TextPayload",true)!;
            var values=Array.CreateInstance(payload,1);values.SetValue(Activator.CreateInstance(text,["Aetherloom Previewabcdefgh"]),0);
            return Activator.CreateInstance(method.ReturnType,[values]);
        }
        throw new NotSupportedException(method.Name);
    }
}
