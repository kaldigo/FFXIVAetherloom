using System.Text.Json;

namespace Aetherloom;

internal static class WardrobeDutySources
{
    // IDs are InstanceContent rows, matching UIState.IsInstanceContentCompleted.
    internal static Dictionary<uint,uint[]> Read(Stream stream)
    {
        var rows=JsonSerializer.Deserialize<Dictionary<uint,uint[]>>(stream)
            ?? throw new InvalidDataException("Missing duty source catalog.");
        if(rows.Any(r=>r.Key==0 || r.Value==null || r.Value.Length==0 || r.Value.Any(id=>id==0)))
            throw new InvalidDataException("Invalid duty source catalog.");
        return rows.ToDictionary(r=>r.Key,r=>r.Value.Distinct().Order().ToArray());
    }
}
