# Separate folder trees

Wardrobe and Appearance already filter their design entries independently. This update separates the folder trees as well; search/filter and selection policies are unchanged.

- Each mode owns its folders. Identical folder names can exist in both trees.
- Create, rename, drag/move and delete operate on the active tree and its design kind only.
- Each tree keeps its own expanded folders and scroll context in the open UI.
- Existing appearance-only branches, including empty children, move into the appearance tree. Shared ancestors are retained in both trees. Unused legacy folders stay with wardrobe designs. Original designs, IDs, favourites and assignments are retained.
- The plugin creates `wardrobe-plans.json.pre-separated-trees.bak` before migrating an existing library.

Storage regressions cover migration idempotence, shared-name isolation, rename/move/delete, unchanged designs/favourites/assignments and unchanged Steward item visibility. Native ImGui click checks switch to Appearance and back, asserting that only the correct tree and its selected design are rendered.

[Appearance tree](appearance.png) · [Wardrobe tree](wardrobe.png)

Both renders use 1180 × 730 and the normal 16px font. Compact scaling is retained.
