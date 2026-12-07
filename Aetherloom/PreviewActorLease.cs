using System.Text;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace Aetherloom;

// The render target remains portrait slot 7. Its character uses a separate,
// genuinely allocated client object, outside Penumbra's special portrait IDs.
internal sealed unsafe class PreviewActorLease : IDisposable
{
    // Native UI-character setup used by CreateBattleCharacter for portrait actors.
    // Match the whole routine: if the game changes it, fail closed instead of
    // guessing undocumented flag offsets or drawing a world character.
    private const string UiSetupSignature="80 89 90 01 00 00 04 80 89 28 06 00 00 04 C3";
    private readonly nint uiSetup;
    internal PreviewActorLease(ISigScanner scanner)
    {
        if(scanner.TryScanText(UiSetupSignature,out var address))uiSetup=address;
    }
    private ushort clientId;
    internal Character* Character {get;private set;}
    internal int ActorIndex=>Character==null?-1:Character->ObjectIndex;
    internal bool Attach(CharaView* view,Character* source,out string error)
    {
        error="The game's UI-character initializer could not be verified.";
        if(uiSetup==0)return false;
        error="No free client character slot is available for the preview.";
        var manager=ClientObjectManager.Instance();if(manager==null)return false;
        for(ushort id=0;id<40;id++)
        {
            if(manager->GetObjectByIndex(id)!=null)continue;
            uint allocated=manager->CreateBattleCharacter(id);
            if(allocated!=id)continue;
            var actor=manager->GetObjectByIndex(id);
            if(actor==null)continue;
            clientId=id;Character=actor;
            if(actor->ObjectIndex is <200 or >=440)
            {error="Allocated preview character has an unsupported object index: "+actor->ObjectIndex;Dispose();return false;}
            ((delegate* unmanaged<Character*,void>)uiSetup)(actor);
            actor->ObjectKind=(ObjectKind)1; // PC identifier, with a unique preview-only name.
            actor->HomeWorld=source->HomeWorld;
            var random=Guid.NewGuid().ToByteArray();
            string name="Aetherloom Preview"+new string(random.Take(8).Select(b=>(char)('a'+b%26)).ToArray());
            actor->Name.Clear();Encoding.UTF8.GetBytes(name,actor->Name);
            uint previousId=view->ClientObjectId;
            var previous=view->GetCharacter();
            // Initialize may already have allocated the otherwise-free portrait actor.
            if(previous!=null && previous->ObjectIndex==447 && previousId<249 && manager->GetObjectByIndex((ushort)previousId)==previous)
                manager->DeleteObjectByIndex((ushort)previousId,0);
            view->ClientObjectId=id;
            if(view->ClientObjectIndex!=7 || view->GetCharacter()!=actor)
            {error="The native view did not accept its separately owned character.";return false;}
            return true;
        }
        return false;
    }
    internal bool Matches(CharaView* view)=>Character!=null && view->ClientObjectId==clientId && view->GetCharacter()==Character;
    public void Dispose()
    {
        var actor=Character;Character=null;
        var manager=ClientObjectManager.Instance();
        // Release may already have deleted it. Never delete a slot now owned by another actor.
        if(actor!=null && manager!=null && manager->GetObjectByIndex(clientId)==actor)manager->DeleteObjectByIndex(clientId,0);
    }
}
