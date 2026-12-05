using System.IO;
using Lumina.Excel.Sheets;

namespace Aetherloom;

internal sealed partial class WardrobeWindow
{
    internal const string DesignItemEndpoint = "Aetherloom.GetDesignItemIds";
    internal const string FavouriteDesignItemEndpoint = "Aetherloom.GetFavouriteDesignItemIds";
    private uint[]? referenceIds;
    private uint[]? favouriteReferenceIds;

    internal uint[] GetDesignItemIds() => GetDesignItemIds(false);
    internal uint[] GetFavouriteDesignItemIds() => GetDesignItemIds(true);

    private uint[] GetDesignItemIds(bool onlyFavourites)
    {
        if(!LocalReady)Refresh();
        if(!LocalReady)throw new InvalidDataException("Wardrobe migration is pending. "+Message);
        ref var cached = ref (onlyFavourites ? ref favouriteReferenceIds : ref referenceIds);
        if(cached==null)
        {
            var items=data.GetExcelSheet<Item>();
            cached=WardrobeStore.ItemIds(Plans,Gear.Concat(Accessories),
                id=>items.TryGetRow(id,out var row) && row.EquipSlotCategory.RowId!=0,onlyFavourites?favourites:null);
        }
        return [..cached];
    }

    private void InvalidateDesignItemIds()
    {
        referenceIds=null;
        favouriteReferenceIds=null;
    }
}
