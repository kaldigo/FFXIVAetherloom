using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal readonly record struct PlateRequest(int Index,string Slot,ulong Item,byte First,byte Second,bool ApplyItem,bool ApplyDye);
internal readonly record struct PlateSource(int Kind,uint SourceId,uint Item,byte First,byte Second);

internal static class WardrobePlatePlan
{
    internal static readonly string[] Slots=["MainHand","OffHand","Head","Body","Hands","Legs","Feet","Ears","Neck","Wrists","RFinger","LFinger"];
    internal static PlateRequest[] Build(JObject plan,string hand,Func<string,JObject,JObject?> paired)
    {
        var main=WardrobeWeapons.Hands(plan).FirstOrDefault(p=>p.Key==hand).Slot;
        var gear=(JObject?)plan["Equipment"]??new();
        var off=main==null?null:main.Value<bool>("Revert")?new JObject{["Revert"]=true}:paired(hand,main)??(main.Value<bool>("Apply")?WardrobeWeapons.Empty():null);
        return Slots.Select((slot,index)=>(slot,index,entry:slot=="MainHand"?main:slot=="OffHand"?off:gear[slot] as JObject))
            .Where(p=>p.entry!=null && (p.entry.Value<bool>("Apply") || p.entry.Value<bool>("ApplyStain") || p.entry.Value<bool>("Revert")))
            .Select(p=>new PlateRequest(p.index,p.slot,p.entry!.Value<ulong>("ItemId"),p.entry.Value<byte>("Stain"),p.entry.Value<byte>("Stain2"),
                p.entry.Value<bool>("Apply") || p.entry.Value<bool>("Revert"),p.entry.Value<bool>("ApplyStain"))).ToArray();
    }
    internal static uint BaseItem(uint item)=>item%500_000;
    internal static PlateSource? Choose(uint item,byte first,byte second,IEnumerable<PlateSource> sources)
        =>sources.Where(s=>BaseItem(s.Item)==item)
            .OrderByDescending(s=>(Valuable(first) && s.First==first?1:0)+(Valuable(second) && s.Second==second?1:0))
            .ThenByDescending(s=>(first!=0 && s.First==first?1:0)+(second!=0 && s.Second==second?1:0))
            .ThenByDescending(s=>(s.First==first?1:0)+(s.Second==second?1:0))
            .ThenBy(s=>s.Kind).Select(s=>(PlateSource?)s).FirstOrDefault();
    // Match Glamaholic's preservation priority rather than using live market prices.
    private static bool Valuable(byte stain)=>stain is 101 or 102 or 103;
}
