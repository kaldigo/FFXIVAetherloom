namespace Aetherloom;

internal static class WardrobeCrests
{
    internal const string Option="aetherloom:fc-emblem";
    // Native crest flags: shield, head, body. Other equipment is unsupported.
    internal static byte Bit(string slot)=>slot.Split('/')[0] switch{"OffHand"=>1,"Head"=>2,"Body"=>4,_=>0};
    internal static byte Set(byte flags,string slot,bool visible)
    {
        byte bit=Bit(slot);return (byte)(visible?flags|bit:flags&~bit);
    }
    internal static Dictionary<string,string> RefitOptions(IReadOnlyDictionary<string,string> options)
        =>options.Where(p=>p.Key!=Option).ToDictionary(p=>p.Key,p=>p.Value);
}
