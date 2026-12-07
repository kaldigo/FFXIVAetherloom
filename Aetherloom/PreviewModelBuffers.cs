using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System.Runtime.InteropServices;

namespace Aetherloom;

internal static unsafe class PreviewModelBuffers
{
    internal static bool Apply(bool owned,ref CharaViewModelData model,nint modelId,nint customize,nint equipment)
    {
        if(!owned||modelId==0||customize==0||equipment==0||*(uint*)modelId!=0)return false;
        model.CustomizeData.Data.CopyTo(new Span<byte>((void*)customize,model.CustomizeData.Data.Length));
        var armor=MemoryMarshal.AsBytes(model.EquipmentModelIds);
        armor.CopyTo(new Span<byte>((void*)equipment,armor.Length));
        return true;
    }
}
