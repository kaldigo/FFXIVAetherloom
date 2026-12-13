using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    internal unsafe bool AssignmentCharacterReady()=>objects.LocalPlayer is {} player &&
        ((Character*)player.Address)->GetCharacterBase()!=null &&
        ((Character*)player.Address)->IsReadyToDraw();

    internal unsafe bool AssignmentWeaponMatches(Guid designId)
    {
        if(designId==Guid.Empty || Plans[designId.ToString()]?["Equipment"]?["Weapon"] is not JObject choice ||
            !choice.Value<bool>("Apply"))return true;
        if(objects.LocalPlayer is not {} player || !AssignmentCharacterReady())return true;
        var character=(Character*)player.Address;
        return character->DrawData.IsWeaponHidden!=choice.Value<bool>("Show");
    }
}
