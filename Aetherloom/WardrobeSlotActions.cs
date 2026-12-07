using Newtonsoft.Json.Linq;

namespace Aetherloom;

internal static class WardrobeSlotActions
{
    internal static uint InvisibleItem(string slot)=>slot switch
    {
        "Head"=>10032,"Body"=>10033,"Hands"=>10034,"Legs"=>10035,"Feet"=>10036,
        "Ears"=>9293,"Neck"=>9292,"Wrists"=>9294,"RFinger" or "LFinger"=>9295,
        _=>0,
    };
    internal static void Remove(JObject slot)
    {
        slot["ItemId"]=0;slot["Stain"]=0;slot["Stain2"]=0;
        slot["Apply"]=false;slot["ApplyStain"]=false;slot["Revert"]=true;
        slot.Remove("Crest");slot.Remove("ApplyCrest");
    }
}
