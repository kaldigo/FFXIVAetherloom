using System.Globalization;
using System.Text.Json;

namespace Aetherloom;

internal sealed record WardrobeRestrictions(bool Store=false,bool Events=false,bool PvP=true,bool Other=true,
    bool AllowMarketable=false,bool AllowCompletedDuties=false,bool AllowPastPvPSeries=false)
{
    internal static Dictionary<uint,int> ReadCatalog(Stream stream)
    {
        using var document=JsonDocument.Parse(stream);
        var items=new Dictionary<uint,int>();
        foreach(var entry in document.RootElement.EnumerateObject())
        {
            // Acquisition data also contains negative synthetic currency IDs, not game items.
            if(!uint.TryParse(entry.Name,NumberStyles.None,CultureInfo.InvariantCulture,out var id) || id==0)continue;
            int mask=entry.Value.ValueKind==JsonValueKind.Number && entry.Value.TryGetInt32(out var value)
                && value is >0 and <=31?value:16;
            items[id]=mask;
        }
        return items;
    }
    internal bool Requires(string source)=>source switch {"Store"=>Store,"Events"=>Events,"PvP"=>PvP,"Other"=>Other,
        "Marketable"=>!AllowMarketable,"CompletedDuties"=>!AllowCompletedDuties,"PastPvPSeries"=>!AllowPastPvPSeries,_=>true};
    internal bool Exempts(int sources,bool marketable,IEnumerable<uint> duties,IReadOnlySet<uint> completed,bool pastPvPSeries=false)=>
        AllowPastPvPSeries && pastPvPSeries || AllowMarketable && marketable || AllowCompletedDuties && duties.Any(completed.Contains) || Exempts(sources);
    internal bool Exempts(int sources)
    {
        int restricted=(Store?1:0)|(Events?2:0)|(PvP?4:0)|(Other?8:0)|16;
        return sources!=0 && (sources&~15)==0 && (sources&restricted)==0;
    }
    internal WardrobeRestrictions With(string source,bool required)=>source switch
    {
        "Store"=>this with{Store=required},"Events"=>this with{Events=required},
        "PvP"=>this with{PvP=required},"Other"=>this with{Other=required},
        "Marketable"=>this with{AllowMarketable=!required},"CompletedDuties"=>this with{AllowCompletedDuties=!required},
        "PastPvPSeries"=>this with{AllowPastPvPSeries=!required},_=>this,
    };
}
