using Dalamud.Plugin;

namespace Aetherloom;

internal sealed class PreviewCollectionApi(IDalamudPluginInterface plugin):IPreviewCollectionApi
{
    private static void Check(int code)
    {if(code is not (0 or 1))throw new InvalidOperationException("Penumbra returned code "+code+".");}
    public Guid Source()
    {
        var (valid,_,collection)=plugin.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(0);
        if(!valid)throw new InvalidOperationException("The player's Penumbra collection is unavailable.");
        return collection.Item1;
    }
    public Dictionary<string,PreviewMod> Settings(Guid source)
    {
        // false means DO NOT ignore inheritance or temporary settings.
        var (code,settings)=plugin.GetIpcSubscriber<Guid,bool,bool,int,(int,Dictionary<string,(bool Enabled,int Priority,Dictionary<string,List<string>> Options,bool Inherited,bool Temporary)>?)>("Penumbra.GetAllModSettings")
            .InvokeFunc(source,false,false,0);
        Check(code);
        if(settings==null)throw new InvalidOperationException("The player's effective mod settings are unavailable.");
        return settings.ToDictionary(p=>p.Key,p=>new PreviewMod(p.Value.Enabled,p.Value.Priority,p.Value.Options));
    }
    public Guid Create()
    {
        var (code,id)=plugin.GetIpcSubscriber<string,string,(int,Guid)>("Penumbra.CreateTemporaryCollection.V6")
            .InvokeFunc("Aetherloom","Aetherloom isolated preview "+Guid.NewGuid().ToString("N"));
        Check(code);return id;
    }
    public void Set(Guid target,string mod,PreviewMod settings)
    {
        IReadOnlyDictionary<string,IReadOnlyList<string>> values=settings.Options.ToDictionary(p=>p.Key,p=>(IReadOnlyList<string>)p.Value);
        Check(plugin.GetIpcSubscriber<Guid,string,string,(bool,bool,int,IReadOnlyDictionary<string,IReadOnlyList<string>>),string,int,int>("Penumbra.SetTemporaryModSettings.V5")
            .InvokeFunc(target,mod,"",(false,settings.Enabled,settings.Priority,values),"Aetherloom preview",0));
    }
    public void Assign(Guid target,int actor)
    {
        var current=plugin.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(actor);
        if(!current.Item1)throw new InvalidOperationException("The preview character is unavailable.");
        if(current.Item3.Item1!=target)
            Check(plugin.GetIpcSubscriber<Guid,int,bool,int>("Penumbra.AssignTemporaryCollection.V5").InvokeFunc(target,actor,false));
        var (valid,_,collection)=plugin.GetIpcSubscriber<int,(bool,bool,(Guid,string))>("Penumbra.GetCollectionForObject.V5").InvokeFunc(actor);
        if(!valid || collection.Item1!=target)throw new InvalidOperationException("The isolated preview collection was not assigned.");
    }
    public int Delete(Guid target)=>plugin.GetIpcSubscriber<Guid,int>("Penumbra.DeleteTemporaryCollection.V5").InvokeFunc(target);
}
