# Aetherloom UI and feature plan

Updated 5 December 2026. This is the agreed feature plan. The implementation is on coordinated feature branches; see [implementation review](wardrobe/next-features/implemented/README.md) for actual UI captures, checks and remaining native acceptance. No plugin release is implied by this document. The mockups illustrate layout; exact Aetherform choices come from its testing API/catalogue rather than hardcoded lists in Aetherloom.

## Current foundation

Aetherloom owns the wardrobe, folders, design metadata, favourites, imports and assignments locally. Glamourer remains the application backend for game appearance and equipment. Designs are no longer mirrored into Glamourer. The present editor uses a folder sidebar, central tabbed editor and full-height character preview. Keep that foundation and the Aetherglass design language.

This revision supersedes the earlier companion/fork, mirrored-design and basic job/zone proposals. Existing outfit functionality must be preserved, including alternate main hands and paired offhands, ownership rules, exports, imports, Steward item discovery, glamour plate transfer and equipment display controls.

## Two library modes

Place a clearly labelled Wardrobe / Appearance mode toggle at the top of the sidebar. This is distinct from the single global Manual / Assignments application switch. Browsing another mode or another entry must not itself apply it.

Both modes reuse the same basic window layout:

| Area | Wardrobe | Appearance |
| --- | --- | --- |
| Left | Existing folders, designs, search, filters, favourites and compact actions | Named appearance preset library, using the same sidebar presentation |
| Centre | Gear, Accessories, Appearance, Details and Assignments | Standard character appearance, Body shape, Body detail and Assignments; exact tab grouping is a visual proposal |
| Right | Outfit preview | Appearance preview |

The sidebar controls stay fixed while its library scrolls. Keep its narrow padding and thin scrollbar. The right preview is full height, fixed width and fixed aspect ratio; only the central editor absorbs window-width changes. Blend the preview backdrop into the window, with no inset border gap. Preserve camera position across edits; reset the camera only on reopening or its camera-reset action. Keep left-drag rotate, right-drag pan and wheel zoom.

## Local appearance presets

Create, edit, name, select and assign appearance presets inside Aetherloom. They combine Glamourer character customization with additional Aetherform settings. Users should not need to open Glamourer's UI or maintain tagged base designs there.

Gear designs select an Aetherloom appearance preset as their explicit base, or choose **No base appearance**. The latter follows the underlying selected/resolved appearance instead of binding the outfit to a race-specific preset. The manually selected appearance is retained per character across restarts. An outfit's explicit base must never overwrite that saved selection.

Preserve existing linked Glamourer bases during migration. Proposed migration: copy each referenced base's appearance into a local preset, keep shared references shared, and retain the original link until a complete, validated local copy exists. Do not modify or delete the original Glamourer designs. The migration details require implementation review.

## Appearance controls

| Control | Appearance mode | Gear design Appearance tab |
| --- | --- | --- |
| Glamourer character appearance | Full preset editing, including race, clan, gender and their dependent customization | Expand the current outfit-level appearance controls; save overrides above the base |
| Aetherform body shape | Yes | No |
| Aetherform body detail | Yes | No, apart from the shared controls below |
| Body hair | Single-select | Single-select |
| Nail shape | Yes | Yes |
| Painted fingernails / painted toenails | Separate toggles | Separate toggles |
| Nail colours | Existing dye colour picker; expose the channels supplied by Aetherform | Same |
| Aetherstripe selection | Relevant Miqo'te base | Relevant Miqo'te base |
| Aethertuft tips | Relevant Miqo'te base | Relevant Miqo'te base |

With an explicit base, show controls relevant to that base's race. With **No base appearance**, expose all race-specific option groups so a design can contain overrides for different appearances. The actual preview/application uses the currently effective appearance and its compatible options. Do not infer a race from worn gear.

Aetherform describes its available settings, valid choices and capabilities. Aetherloom renders those controls and stores the selected values/references with its presets and designs; Aetherform validates and applies its own settings. This plan is based on Aetherform **testing**, not main. Testing already contains body configuration, named presets, nail settings and appearance integrations; build on that system rather than duplicating its catalogue. The IPC contract and ownership of referenced Aetherform preset data remain implementation design work.

## Appearance assignments and restoration

Appearance presets have their own assignments, using the same supported location types, job/role conditions, priorities and duplicate checks as outfit assignments. Outfit and appearance rules are separate: the same location/job condition may legitimately have one winner in each library. Reject duplicate/conflicting rules within each library without using display names as unique IDs.

The existing global **Manual / Assignments** switch governs both libraries. Resolve the effective appearance in this order:

1. The active outfit's explicit base appearance, if assigned.
2. The winning appearance assignment, while in Assignments mode.
3. The manually selected appearance saved for this character.
4. Actual game appearance if no appearance is selected.

Apply the outfit's own enabled appearance overrides last. Clear previous outfit and base contributions before composing the new effective result. A design with **No base appearance** leaves the underlying appearance choice intact.

When an outfit is removed or replaced, or the current job/location changes, resolve the chain again. Do not restore a stale snapshot taken before entering the old outfit. For example, an explicit Miqo'te outfit base temporarily overrides a regional appearance assignment; when that outfit stops winning, restore whichever appearance assignment now wins for the current location/job.

Reuse current location specificity and job/role priority: the more specific location wins first, with the more specific job condition at that location winning within it. Include the existing parent-location fallback, region inheritance inside inns and properties, and duplicate-safe assignment editing. Show the next applicable appearance rule underneath a proposed assignment, as the outfit editor does.

## Reset and manual state

Add a clearly labelled **Reset character** action accessible from either mode. It restores actual game gear and appearance and sets the global switch to **Manual**. Release Aetherloom-applied outfit/base overrides and restore Aetherform-managed settings appropriately. Keep saved designs, presets, configuration and assignments.

Reset must also stop the current selected appearance from immediately reapplying; proposal: clear the active manual appearance selection to **Actual game appearance**, without deleting its preset. Persist that reset state. Reset is distinct from the existing preview camera-reset button, which only resets the camera and leaves weapon draw state unchanged.

## Expanded gear selection window — primary UI priority

Provide a substantially larger gear browser, owned and laid out by Aetherloom. The smaller picker can lead into it; exact launch behaviour is still a layout decision. It must support browsing enough results to find an item, with scrollable results and fixed filter/selection actions.

Proposed layout:

- Left: filter panel with collapsible groups and a clear-all action.
- Centre: searchable, scrollable item results with icons, names, source/ownership information, selected item and sorting.
- Right: character/item preview, selected-item information and Aetherform gear configuration. Keep a useful preview area rather than squeezing it below the result list.
- Bottom: **Empty slot**, **Invisible**, **Cancel**, and **Use item**, with the active target slot clear in the title. Browsing previews the candidate; confirmation commits it to the outfit.

Job and source filters are required. Proposed additional gear-attribute filters for the mockup: ownership/allowance status (default **Owned**), slot, role/job, equip level, item level, race/gender wearability and dye-channel count. These are gear filters, distinct from outfit Classification, Style, Theme, Color and arbitrary Tags. Keep main-hand eligibility and existing paired-offhand rules.

Source filters should distinguish useful acquisition routes such as crafting, gil vendors, dungeons, trials, raids, tomestones, scrips, Hunts, quests, PvP, seasonal events and Online Store. Preserve overlaps. A filter describes acquisition routes, not how the character acquired an item. Keep the discovered event-vendor classification issue visible as a source-data concern; this UI plan does not silently change exemption policy.

Source detail can expose a specific dungeon/trial/raid when available. Marketability and completed-duty allowances should be visible in availability information while retaining physical ownership as a distinct fact. Source-filter completeness depends on the acquisition catalogue; unknown provenance must not be misrepresented as unavailable gear.

## Gear configuration from refits

Aetherform supplies additional item/refit settings, including the existing prefixed controls for enabling/disabling shape changes or hiding parts. Present friendly names and grouped controls rather than leaking internal prefixes. These are separate from Aetherloom's Empty slot and Invisible actions.

Expose and save known settings **before the refit completes**. Read the setting definitions from Aetherform's source/refit metadata, not only a finished generated mod. Pending configuration stays attached to the intended item/refit identity and is validated when the refit becomes available. Show a compact **Refit pending — settings saved** state; never claim the visual result is fitted before it is available. Exact API identity and schema-revision handling need agreement with Aetherform.

## Refits in both previews

Both the main Aetherloom character preview and the expanded gear-browser preview must resolve existing Aetherform refits and the selected appearance/body configuration, including gear not currently worn by the live character. Use the selected candidate's gear options in the browser preview.

Aetherloom owns preview actors and requests the appropriate configuration through the Aetherform integration. Aetherform owns refit generation, compatibility, activation and conflict resolution. Do not make Aetherloom independently enable every installed refit or duplicate Aetherform's activation policy. Whether compatible refits remain enabled in ordinary collections is an Aetherform concern.

Proposed technical approach: an isolated preview collection/context with the intended body, compatible existing refits and preview settings. Prototype collection assignment and resource resolution on the current CharaView actor before committing to that approach. Previewing or cancelling must not change the live character, collection settings or saved design. Missing Aetherform or unavailable refits should leave basic wardrobe controls usable and clearly identify which optional preview capability is unavailable.

## Visual proposals

Generated concepts live in [the next-feature mockup folder](wardrobe/next-features/README.md). They use the existing Aetherglass navy/slate palette, teal selection, compact controls, text/tree sidebar and full-height right preview. They are design references, not screenshots of implemented features.

1. Appearance mode: the new mode switch, preset sidebar, Body detail controls, appearance resolution context and character preview.
2. Outfit Appearance tab: **No base appearance**, the underlying selected appearance and shared appearance controls, with all-race groups accessible.
3. Expanded gear browser: prominent source/job filters, searchable results, refitted preview and refit configuration available before completion.

Earlier concepts are retained for reference: [Gear](wardrobe/gear.png), [Accessories](wardrobe/accessories.png), [Appearance](wardrobe/appearance.png), [gear picker](wardrobe/gear-picker.png) and [dye picker](wardrobe/dye-picker.png). This revision supersedes their feature coverage, not the established design language.

## Delivery and acceptance plan

1. Review these mockups, especially the expanded gear browser, and settle the proposed filter set and panel arrangement.
2. Agree the API against current Aetherform testing: settings/capability discovery, preset references or payloads, item settings before generation, refit readiness, preview contexts, application and restoration.
3. Prototype existing-refit rendering on the main preview actor and browser preview. Test different body presets, unequipped gear, source/refit options, and absence of a finished refit. Verify no live-character changes, camera resets or loading-text flashes.
4. Build the expanded browser and bind its filters, preview and item configuration. Test large result sets, overlapping/unknown sources, job filters and pending configuration.
5. Build Appearance mode and the expanded outfit Appearance tab. Preserve existing outfit features and migrate linked bases without deleting originals.
6. Add appearance assignments and composition/restoration. Test explicit base -> appearance assignment -> manual selection -> actual appearance, moving location/job during an override, no-base outfits, character isolation, restart persistence and duplicate-safe edits.
7. Test Reset from both modes: actual gear/appearance, Manual enabled, no preset immediately reapplied, Aetherform state restored appropriately, and saved libraries/assignments intact. Test camera reset separately.
8. Publish only a separately authorized implementation/release. Updating this planning document and generating concepts does not deploy any feature.
