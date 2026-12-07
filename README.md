# Aetherloom

Open `/aetherloom` to create, organize and apply outfits. Aetherloom stores its designs and folders in `wardrobe-plans.json`. Glamourer handles character state and supplies linked appearance bases.

On the first wardrobe access after updating, enable Glamourer so Aetherloom can read the existing library using its public design IPC. It copies tagged designs, uses existing Aetherloom plans for outfit contents, and preserves wardrobe folders (including empty ones), tags, design IDs, favourites, assignments and linked bases. Tagged designs outside wardrobe folders appear at the root. Aetherloom saves a pre-migration copy of the existing file as `wardrobe-plans.json.pre-local.bak`. If a required design is unavailable, migration retries and Steward treats the source as unavailable until the complete library is saved.

After migration, creation, imports, edits and deletions operate locally. Existing Glamourer designs and folders stay in Glamourer. Steward reads the local wardrobe, including alternate main hands, even when the editor is closed.

Each character has their own inventory, Armoury Chest, equipped gear, glamour dresser and armoire snapshots. The plugin counts the actual item even if it has another glamour applied. It retains the last complete snapshot for each source across sessions and can seed dresser and armoire data from the earlier Glamourer fork. Open both storage windows once if a piece shows **Unconfirmed**. Source restrictions are configurable in Settings; an overlapping restricted source normally requires ownership.

Settings also offers **Allow marketable gear without ownership** and **Allow gear from completed duties**, both off by default. Either independently permits unowned gear: the first checks whether the item can be sold on the marketboard, and the second checks the current character's completion of any exact source dungeon, trial or raid. Direct drops and loot-coffer contents qualify; currency exchanges, crafting ingredients, augmentation and shared appearances are not inferred. Positive duty completion evidence is retained per character between sessions and refreshed in bounded batches while logged in. Missing-gear exports continue to report physical ownership regardless of allowances.

Select a design to preview it on a copy of your character. Drag with the left mouse button to rotate, drag with the right button to pan, and scroll over the preview to zoom. The preview pauses during zoning and party portraits, then resumes when the character and slot are available.

Use the global Manual / Assignments switch to control Aetherloom outfit automation.

## Importing designs

Open **Import** in the wardrobe sidebar. Paste an Eorzea Collection glamour URL to import its gear and both dye channels into the selected folder. The result lists any item or dye names the game could not match.

**Import saved library** reads Glamaholic from the current Dalamud profile and copies plates, tags and nested folders into **Glamaholic** at the wardrobe root. Slashes in names use a full-width slash so they stay part of the name. Both importers skip designs already copied, preserving subsequent edits.

## Favourites and linked appearances

Star a design beside its title and use **Favourites only** in the sidebar. To share an appearance, tag a player-character design outside the wardrobe with `aetherloom-base` in Glamourer, then choose it under **Details / Base design** in Aetherloom. Preview, manual application and assignments layer the enabled character customization fields under the outfit. Switching outfits releases the old base. **Only available glamours** checks against your currently displayed race and gender.

## Dalamud IPC

Call these synchronous endpoints on the framework thread. Both lists map stable design GUIDs to display names and support duplicate names.

| Endpoint | Input | Result |
| --- | --- | --- |
| `Aetherloom.GetDesigns` | None | `Dictionary<Guid,string>` of wardrobe designs |
| `Aetherloom.GetFavouriteDesigns` | None | Same mapping restricted to favourites |
| `Aetherloom.GetAssignmentMode` | None | Boolean, true for Assignments |
| `Aetherloom.SetAssignmentMode` | Boolean | Resulting global mode |
| `Aetherloom.ToggleAssignmentMode` | None | Resulting global mode |
| `Aetherloom.ApplyDesign` | Guid | True on success. Applies to the local player and enters Manual. |
| `Aetherloom.RevertAll` | None | True on success. Restores actual gear and appearance and enters Manual. |

## Development

Build with `dotnet build Aetherloom/Aetherloom.csproj -c Release` using Dalamud API 15 development references. Add the generated `Aetherloom/bin/Release/Aetherloom.dll` to Dalamud's dev plugin locations and enable Glamourer. Run the inventory and cache checks with `dotnet run --project tests/Ownership` and the acquisition tests with `python -m unittest discover -s tests`.

## Appearance workspace and expanded browser

The feature branch adds a Wardrobe / Appearance library switch, local full character presets, Aetherform body shape/detail controls, local appearance bases and separate appearance assignments governed by the same global Manual / Assignments switch. Appearance selection persists per character. An outfit's explicit base wins over the current appearance assignment, then the saved manual appearance, then actual game appearance. Outfit-level overrides are layered last. Reset character restores game gear/appearance and enters Manual without deleting either library.

Legacy linked bases are copied into local appearance presets once their source files are available. A pre-appearance migration backup is retained. Original Glamourer files are never changed or removed; unavailable originals retain their existing links until they can be imported.

The existing quick gear picker remains available. Its Expand action opens a separate browser carrying the target slot, search and availability filter. The browser adds source, job/role, duty-name, level/item-level, wearability and dye-channel filters, sorting, candidate preview and refit settings. Browsing is temporary; Use item commits the selection and settings, while Cancel/Escape, closing, switching designs or switching modes discards the candidate. Settings remain saved even when no finished refit exists. Physically owned gear and source-exempt/allowed gear remain separate filters.

Aetherform integration requires the testing-derived Wardrobe API v1 implementation. Game customization continues to use upstream Glamourer's public IPC. Existing source data has incomplete acquisition coverage, so unknown sources remain explicit. Actual native refit rendering and cross-race customization still need in-game acceptance testing; the standalone preview uses fixture art.
