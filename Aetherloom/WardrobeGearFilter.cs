namespace Aetherloom;

internal sealed record WardrobeGearFilter(string Search="",string Job="",string Source="",string Availability="Owned",
    int MinLevel=0,int MaxLevel=100,int MinItemLevel=0,int MaxItemLevel=999,int DyeChannels=-1,bool WearableOnly=false,string DutySearch="")
{
    internal bool Matches(WardrobeItem item,string ownership)=>
        item.Name.Contains(Search,StringComparison.OrdinalIgnoreCase)
        && (Job.StartsWith("role:",StringComparison.Ordinal)?item.Roles.Split('|').Contains(Job[5..],StringComparer.OrdinalIgnoreCase):Job.Length==0 || item.Jobs.Split([' ',',','/'],StringSplitOptions.RemoveEmptyEntries).Contains(Job,StringComparer.OrdinalIgnoreCase))
        && (Source.Length==0 || Source.Split('|').Any(source=>item.Sources.Split('|').Contains(source,StringComparer.Ordinal)))
        && item.Level>=MinLevel && item.Level<=MaxLevel && item.ItemLevel>=MinItemLevel && item.ItemLevel<=MaxItemLevel
        && (DyeChannels<0 || item.Channels==DyeChannels) && (!WearableOnly || item.Wearable)
        && (DutySearch.Length==0 || item.SourceDetail.Contains(DutySearch,StringComparison.OrdinalIgnoreCase))
        && (Availability switch{"Owned"=>ownership is not ("Missing" or "Unconfirmed" or "Source exemption"),
            "Missing"=>ownership=="Missing","Allowed"=>ownership is not ("Missing" or "Unconfirmed"),_=>true});
}
