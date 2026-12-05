using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace Aetherloom;

internal static class WardrobeStyleCatalog
{
    internal readonly record struct Option(byte Id,uint Icon,int Face);
    // HairMakeType's generated menu arrays stop at 100. Read the full schema
    // count/stride, as Glamourer does, including the unlockable tail entries.
    internal static Option[] Read(ExcelSheet<RawRow> sheet,ExcelSheet<CharaMakeCustomize> features,byte tribe,byte sex,bool paint)
    {
        if(tribe is <1 or >16 || sex>1 || !sheet.TryGetRow((uint)((tribe-1)*2+sex),out var row))return [];
        int count=row.ReadUInt8Column(paint?37:30),start=paint?73:66;
        var options=new List<Option>(count);
        for(int i=0;i<count;i++)
        {
            uint id=row.ReadUInt32Column(start+i*9);if(id==uint.MaxValue)continue;
            options.Add(features.TryGetRow(id,out var feature)?new(feature.FeatureID,feature.Icon,feature.Unknown0):new((byte)i,id,0));
        }
        return options.DistinctBy(o=>o.Id).ToArray();
    }
    internal static bool Fits(Option option,byte race,byte face)=>race!=7 || option.Face==0 || option.Face==(face<=4?face+4:face);
}
