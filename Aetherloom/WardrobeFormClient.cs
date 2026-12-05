using Dalamud.Plugin;
using Dalamud.Plugin.Ipc.Exceptions;
using Newtonsoft.Json.Linq;

namespace Aetherloom;


internal sealed class WardrobeFormClient(IDalamudPluginInterface plugin)
{
    internal string Status {get;private set;}="Aetherform integration is unavailable.";
    internal JObject Options(JObject state,uint item=0)
    {
        try
        {
            var endpoint=plugin.GetIpcSubscriber<string,uint,string>("Aetherform.GetWardrobeOptions.V1");
            if(!endpoint.HasFunction){Status="Update Aetherform testing to enable its wardrobe API.";return new();}
            var result=JObject.Parse(endpoint.InvokeFunc(state.ToString(Newtonsoft.Json.Formatting.None),item));
            Status=result.Value<string>("Status")??"";return result;
        }
        catch(Exception ex) when(ex is IpcError or Newtonsoft.Json.JsonException){Status="Aetherform options unavailable: "+ex.Message;return new();}
    }
    internal bool Apply(string context,int actor,JObject state,JObject gear,out string error)
    {
        error="";
        try
        {
            var endpoint=plugin.GetIpcSubscriber<string,int,string,string,string>("Aetherform.ApplyWardrobeContext.V1");
            if(!endpoint.HasFunction){if(context=="Aetherloom.Live" && state.Count==0 && gear.Count==0)return true;error=Status="Update Aetherform testing to enable its wardrobe API.";return false;}
            error=endpoint.InvokeFunc(context,actor,state.ToString(Newtonsoft.Json.Formatting.None),gear.ToString(Newtonsoft.Json.Formatting.None));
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
