using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;


namespace Aetherloom;

// The public creation event runs through Penumbra's legacy API dispatcher,
// after the current Glamourer adapter. Our listener is attached per actor. Penumbra
// still resolves the player's collection, but the owned preview's final creation
// buffers come from its design, rather than Glamourer's live player state.
internal sealed unsafe class PreviewModelGuard : IDisposable
{
    private ICallGateSubscriber<nint,Guid,nint,nint,nint,object>? subscription;
    private readonly Action<nint,Guid,nint,nint,nint> creating;
    internal PreviewModelGuard(IDalamudPluginInterface plugin,Func<nint,bool> owns,Func<CharaViewModelData> read,IPluginLog log)
    {
        creating=(actor,_,modelId,customize,equipment)=>
        {
            var model=read();
            if(PreviewModelBuffers.Apply(owns(actor),ref model,modelId,customize,equipment))
                log.Debug("Restored owned preview creation buffers after appearance providers for actor {Actor}.",actor);
        };
        subscription=plugin.GetIpcSubscriber<nint,Guid,nint,nint,nint,object>("Penumbra.CreatingCharacterBase.V5");
        subscription.Subscribe(creating);
    }
    public void Dispose()
    {
        var old=subscription;subscription=null;
        old?.Unsubscribe(creating);
    }
}
