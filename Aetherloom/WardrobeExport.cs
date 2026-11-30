namespace Aetherloom;

internal sealed record WardrobeExportItem(uint Id,string Name,string Slot,string Ownership);
internal static class WardrobeExport
{
    internal static WardrobeExportItem[] Items(IEnumerable<uint> ids,Func<uint,WardrobeExportItem?> resolve,bool missing)
        =>ids.Distinct().Select(resolve).OfType<WardrobeExportItem>()
            .Where(item=>!missing || item.Ownership is "Missing" or "Unconfirmed")
            .OrderBy(item=>item.Name,StringComparer.OrdinalIgnoreCase).ThenBy(item=>item.Id).ToArray();
    internal static string Text(IEnumerable<WardrobeExportItem> items)
    {
        static string Cell(string value)=>value.Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');
        return "Item ID\tName\tSlot\tOwnership\n"+string.Concat(items.Select(item=>$"{item.Id}\t{Cell(item.Name)}\t{Cell(item.Slot)}\t{Cell(item.Ownership)}\n"));
    }
}
