using Dalamud.Plugin;
using Dalamud.Plugin.Ipc.Exceptions;
using Newtonsoft.Json.Linq;

namespace Aetherloom;


internal sealed class WardrobeFormClient(IDalamudPluginInterface plugin)
{
    internal string Status {get;private set;}="Aetherform integration is unavailable.";
    internal string Session=>SessionKey(Capabilities(true));
    internal string CachedSession=>SessionKey(Capabilities());
    private static string SessionKey(JObject capabilities)
    {
        string session=capabilities.Value<string>("Session")??"";
        return session.Length==0?"":session+"|"+capabilities.Value<string>("Revision");
    }
    internal bool HasWardrobeApi
    {
        get {try{return plugin.GetIpcSubscriber<string,int,string,string,string>("Aetherform.ApplyWardrobeContext.V1").HasFunction;}catch(IpcError){return false;}}
    }
    private JObject? cachedCapabilities;
    private long refreshAt;
    internal JObject Capabilities(bool refresh=false)
    {
        var now=Environment.TickCount64;
        if(!refresh&&cachedCapabilities!=null&&now<refreshAt)return cachedCapabilities;
        try
        {
            var ipc=plugin.GetIpcSubscriber<string>("Aetherform.GetAppearanceCapabilities.V1");
            cachedCapabilities=ipc.HasFunction?JObject.Parse(ipc.InvokeFunc()):new();
        }
        catch(Exception ex)when(ex is IpcError or Newtonsoft.Json.JsonException){cachedCapabilities=new();}
        refreshAt=now+1000;
        return cachedCapabilities;
    }
    internal bool NativeAppearance
    {
        get{var capabilities=Capabilities();return new[]{"Overlays","PerPresetEarTips","GlobalScopes"}.Any(key=>capabilities.Value<bool?>(key)==true);}
    }
    internal JObject GlobalAppearance()
    {
        try{var ipc=plugin.GetIpcSubscriber<string>("Aetherform.GetAppearanceGlobals.V1");return ipc.HasFunction?JObject.Parse(ipc.InvokeFunc()):new();}
        catch(Exception ex)when(ex is IpcError or Newtonsoft.Json.JsonException){Status=ex.Message;return new();}
    }
    internal string ApplyGlobals(string revision,JObject values)
    {
        try{var ipc=plugin.GetIpcSubscriber<string,string,string>("Aetherform.ApplyAppearanceGlobals.V1");return ipc.HasFunction?ipc.InvokeFunc(revision,values.ToString(Newtonsoft.Json.Formatting.None)):"Update Aetherform to change native appearance settings.";}
        catch(IpcError ex){return ex.Message;}
    }
    private JObject SupportedState(JObject state)
    {
        var capabilities=Capabilities();return WardrobeFormState.ForCapabilities(state,capabilities.Value<bool?>("Overlays")==true,capabilities.Value<bool?>("PerPresetEarTips")==true,capabilities.Value<bool?>("MultiColorOverlays")==true,capabilities.Value<bool?>("OverlayLists")==true);
    }
    internal bool OverlayLists=>Capabilities().Value<bool?>("OverlayLists")==true;
    internal JObject OverlayCatalogue(JObject state)
    {
        try
        {
            var ipc=plugin.GetIpcSubscriber<string,string>("Aetherform.GetAppearanceOverlayCatalogue.V1");
            return ipc.HasFunction?JObject.Parse(ipc.InvokeFunc(SupportedState(state).ToString(Newtonsoft.Json.Formatting.None))):new();
        }
        catch(Exception ex)when(ex is IpcError or Newtonsoft.Json.JsonException){return new(){["Status"]="Aetherform overlays unavailable: "+ex.Message};}
    }
    internal JObject Options(JObject state,uint item=0)
    {
        try
        {
            var endpoint=plugin.GetIpcSubscriber<string,uint,string>("Aetherform.GetWardrobeOptions.V1");
            if(!endpoint.HasFunction){Status="Update Aetherform testing to enable its wardrobe API.";return new();}
            var supported=SupportedState(state);
            var result=JObject.Parse(endpoint.InvokeFunc(supported.ToString(Newtonsoft.Json.Formatting.None),item));
            if(result["Settings"] is JArray settings)
                foreach(var setting in settings.OfType<JObject>().Where(s=>WardrobeFormState.LegacyIntegration(s.Value<string>("Key")??"")).ToArray())setting.Remove();
            Status=result.Value<string>("Status")??"";
            if(state.Properties().Any(p=>!WardrobeFormState.LegacyIntegration(p.Name)&&!supported.ContainsKey(p.Name)))Status+=" Unsupported appearance choices are saved; update Aetherform to use them.";
            return result;
        }
        catch(Exception ex) when(ex is IpcError or Newtonsoft.Json.JsonException){Status="Aetherform options unavailable: "+ex.Message;return new();}
    }
    internal bool Apply(string context,int actor,JObject state,JObject gear,out string error)
    {
        error="";
        try
        {
            if(state.ContainsKey(WardrobeOverlays.Order)&&!OverlayLists){error="Update Aetherform to apply this design’s ordered overlay list.";return false;}
            var endpoint=plugin.GetIpcSubscriber<string,int,string,string,string>("Aetherform.ApplyWardrobeContext.V1");
            if(!endpoint.HasFunction){if(context=="Aetherloom.Live" && state.Count==0 && gear.Count==0)return true;error=Status="Update Aetherform testing to enable its wardrobe API.";return false;}
            error=endpoint.InvokeFunc(context,actor,SupportedState(state).ToString(Newtonsoft.Json.Formatting.None),gear.ToString(Newtonsoft.Json.Formatting.None));
            return error.Length==0;
        }
        catch(IpcError ex){error="Aetherform could not apply the appearance: "+ex.Message;return false;}
    }
    internal void Release(string context)
    {
        try{var ipc=plugin.GetIpcSubscriber<string,object?>("Aetherform.ReleaseWardrobeContext.V1");if(ipc.HasAction)ipc.InvokeAction(context);}
        catch(IpcError){ }
    }
}
