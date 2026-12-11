using System.Text.Json;

namespace Aetherloom;

internal static class WardrobePvPSeries
{
    internal static Dictionary<uint,uint[]> Read(Stream stream)
    {
        var rows=JsonSerializer.Deserialize<Dictionary<uint,uint[]>>(stream)
            ?? throw new InvalidDataException("Missing PvP series catalog.");
        if(rows.Any(r=>r.Key==0 || r.Value==null || r.Value.Length==0 || r.Value.Any(id=>id==0)))
            throw new InvalidDataException("Invalid PvP series catalog.");
        return rows;
    }

    // Unknown, current, and future series must not grant an allowance.
    internal static bool IsPast(IEnumerable<uint> series,uint current)=>
        current>0 && series.Any() && series.All(id=>id>0 && id<current);
}
