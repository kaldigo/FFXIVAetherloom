# Aetherloom UI and feature plan

Updated 5 December 2026. This is the agreed feature plan. The implementation is on coordinated feature branches; see [implementation review](wardrobe/next-features/implemented/README.md) for actual UI captures, checks and remaining native acceptance. No plugin release is implied by this document. The [complete before/after UI gallery](wardrobe/ui-polish-review/README.md) includes existing pages and popups. The mockups illustrate layout; exact Aetherform choices come from its testing API/catalogue rather than hardcoded lists in Aetherloom.

## Current foundation

Aetherloom owns the wardrobe, folders, design metadata, favourites, imports and assignments locally. Glamourer remains the application backend for game appearance and equipment. Designs are no longer mirrored into Glamourer. The present editor uses a folder sidebar, central tabbed editor and full-height character preview. Keep that foundation and the Aetherglass design language.

This revision supersedes the earlier companion/fork, mirrored-design and basic job/zone proposals. Existing outfit functionality must be preserved, including alternate main hands and paired offhands, ownership rules, exports, imports, Steward item discovery, glamour plate transfer and equipment display controls.

## Consolidated feature checklist — reviewed 5 December 2026

This is the scope checklist, including the existing features that the new UI must retain. **Source present** means code exists on the feature branches; it does not establish live in-game acceptance. The detailed sections below remain the requirements for the new appearance/Aetherform work.

| Area | Agreed features to retain or deliver | Review status |
| --- | --- | --- |
| Local wardrobe and upstream compatibility | Aetherloom stores designs, folders, tags, favourites and assignments locally. Use upstream Glamourer for application. Retain original Glamourer files and linked bases during safe migration; stop creating mirrored designs. | Source present; local appearance-base migration still needs native acceptance. |
| Library management | Create, rename, clone and delete designs; create, rename, delete, nest and drag folders/designs; header-free context menus; assigned-design marker and favourites. Preserve the migration of old `[AL]` roots and `aetherloom` visibility metadata without imposing Glamourer storage on new local entries. | Source present; include all menus in the visual review. |
| Search and metadata | Search names, tags, job names and abbreviations. Details includes informational designed-for gender and intended job/role, separate from actual weapon eligibility and assignment conditions. Classification, Style, Theme, Color and arbitrary Tags accept custom entries and default suggestions. Hide internal prefixes and `aetherloom`. | Source present; keep all five metadata groups and both audience selectors in the render set. |
| Library filters | Filter by gender, intended job/role, weapon eligibility, all tag categories, favourites and Only available glamours. The latter uses the currently effective Glamourer race/gender and gear wearability, ignores physical ownership, and does not predict a different linked base. | Source present; native race changes remain part of acceptance. |
| Equipment and accessories | Both dye channels where supported, per-slot application, missing-item borders, multiple main hands, one eligible paired offhand per relevant weapon class, and an eye selector for previewing an alternate main hand. Filter out already represented weapon classes when adding alternatives. Empty shield clears it when applied. | Source present; preserve paired-hand behavior in both pickers and previews. |
| Empty versus invisible | **Empty slot** removes the design's contribution. **Invisible** explicitly uses the appropriate invisible item. These actions remain distinct for gear and accessories. Equipment application follows physically equipped slots so unequipped gear is not visually filled back in. | Source present; ownership/application regressions cover the distinction. |
| Ownership and cache | Apply owned parts while omitting restricted unowned slots. Persistent per-character dresser/armoire cache survives restart; opening either refreshes the cache and the equipment indicators. Include inventory, armoury chest and equipped items. Newly collected pieces apply on the next manual application or assignment evaluation. | Source present; cold-start armoire behavior is a native acceptance case. |
| Ownership settings and exports | Store/Mog Station and seasonal/event exemptions, configurable source restrictions including PvP/other, overlapping acquisition routes, marketable-item allowance, exact completed-duty direct-drop/coffer allowance, and an opt-in allowance for exclusive rewards from previous PvP series. The series allowance excludes current/future series and items or coffers with another acquisition route; it waits for the game to load the current PvP series. Per-design bypass applies equally manually and through assignments. Clipboard exports cover all unique design items or physically unowned items, including exempt store/event items and alternate weapons/offhands. | Source present; newly released source data must continue to be checked. |
| Imports | Eorzea Collection imports gear/dyes and adds its origin tag by default. Glamaholic imports designs, folders and existing tags without duplicates or a dependency on the former Glamourer fork. | Source present. Importing Eorzea Collection's classification/style/theme/colour/intended-class metadata remains parked, rather than silently counted as complete. |
| Outfit assignments | One global Manual/Assignments control. Rules are per character, may cover multiple jobs/roles and locations, reject identical/conflicting assignments, support batch additions and clear abandoned drafts. Location specificity wins first, then job specificity; show the preceding rule that a new assignment overrides. No matches fall back through the chain, then actual gear. | Source present; retain safe migration and conflict-review records. |
| Assignment locations | Anywhere; regions such as La Noscea; hubs/cities, including All cities; zones including field operations; all or specific inns; housing district, housing/interior umbrellas, My properties, My FC properties, combined My and FC properties, and separate personal house/apartment/FC hall/private chambers. Personal house and apartment can coexist. Inherit parent regions inside inns/properties; include Island Sanctuary. Named subareas, individual duty assignments and house sizes are not reinstated. | Source present; FC-hall ownership detection and Island Sanctuary remain explicit native regression cases. |
| Glamour plates | Open Aetherloom from the plate UI; copy a design to a plate using owned dresser/armoire sources. Preserve the three agreed expensive dyes where possible. Report relevant plate failures in the normal Dalamud chat channel. Ordinary character changes do not spam ownership-skip messages. | Source present; actual plate transfer/dye preservation is a native acceptance case. |
| Plugin integrations | Steward consumes the item-ID endpoint alongside Glamaholic with unchanged protection/storage policy. Other plugins can get/set/toggle global assignment mode, apply a design, list designs/favourites and Revert All. Revert restores actual game gear/appearance and selects Manual. | Existing endpoints remain present. Steward's live storage behavior is not proved by UI renders. |
| Appearance preset mode | Separate library mode with full character appearance, body shape/detail, its own assignments and the shared layout. Gear designs use local appearance presets as bases, or No base appearance. Preserve manual appearance selection across restarts. | Source present on the feature branches; see the composition and native acceptance sections. |
| Shared appearance controls | Body hair single-select, nail shape, independent finger/toe paint toggles, nail dye colours/channels, Miqo'te Aetherstripe and Aethertuft tips. Gear designs also retain hair, highlights, face paint and lip colour. Outfit overrides are opt-in; no-base outfits expose all applicable race groups. | Source present; actual provider capabilities and cross-race application require in-game testing. |
| Preview behavior | Full-height fixed preview, matching backdrop, no border gap or loading flash during edits, preserved camera; left drag rotate, right drag pan, wheel zoom. Isolate from worn outfit appearance/gear and use only the previewed design/base. Support alternate weapon eye selection. Pause for zoning/party portrait slot use; do not restore solo/duty locks. | Existing CharaView path retained; refit/body resource resolution remains unverified natively. |
| Preview display controls | Design-owned tri-state sheathed arms, headgear, visor and the character's own ears, matching Glamourer's enable/disable/not-applied semantics. Weapon draw is preview-only. Camera Reset leaves weapon draw state alone. Reset character is a separate action restoring actual appearance/gear and Manual. | Source present; include these controls in the visual and native checks. |
| Expanded browser plus quick picker | Keep the original small picker; Expand opens the larger window. Job/role/source, physical ownership/allowance, duty-name, equip/item level, dye channels and wearability filters, sorting and a large scrollable catalogue. Candidate preview is isolated; Cancel/design changes do not commit it. | Source present; filter-group folding remains a visual behavior to review, not proof of source-catalogue completeness. |
| Aetherform settings and refits | Use **testing** capability/settings definitions; Aetherloom owns layout/storage, Aetherform owns settings, generation and refit policy. Save friendly item/refit options before generation completes and show readiness honestly. Both main and candidate previews must use existing refits and selected body/appearance settings, including unequipped gear. | Integration source present. Native preview collection assignment, refit availability, application and restoration are outstanding acceptance gates. |
| Consistent shared UI | Aetherglass supplies the reusable controls; Aetherloom owns layouts/backend. Joined selectors, centred icon/close buttons, consistent secondary/primary outlines, chevrons, compact popups/chips, fixed sidebar controls, independent scrolling and the approved preview proportions. | Current polish task; review every page and popup before marking the visuals accepted. |

### Remaining acceptance and explicitly parked work

- Verify native Aetherform refits in **both** previews, including body changes, race changes, unequipped items, pending refits, camera preservation and safe zoning/portrait release.
- Verify appearance priority/restoration across location/job changes, explicit-base removal, per-character restart persistence and Reset releasing old Aetherform/Glamourer contributions.
- Verify legacy linked-base migration without deleting originals, cold-start armoire ownership, plate transfer/dyes and Steward behavior with the new appearance work installed.
- Expanded-browser folding remains partial: Source currently collapses, while the other filter sections remain fixed. Keep full filter-group folding on the UI checklist.
- Eorzea Collection metadata scraping was set aside; an origin tag is implemented. Do not mark imported site metadata as complete.
- Permanent refit activation policy is an Aetherform issue, not permission for Aetherloom to enable every mod in the live collection.
- No installer release is authorized by a visual polish or checklist review alone. Publish matching integration builds and update the installation feed when a release is requested.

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

Preserve existing linked Glamourer bases during migration. Proposed migration: copy each referenced base's appearance into a local preset, keep shared references shared, and retain the original link until a complete, validated local copy exists. Do not modify or delete the original Glamourer designs. The feature branches implement this copy-before-relink migration; validating it against the real saved wardrobe remains an acceptance requirement.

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

Aetherform describes its available settings, valid choices and capabilities. Aetherloom renders those controls and stores the selected values/references with its presets and designs; Aetherform validates and applies its own settings. This plan is based on Aetherform **testing**, not main. Testing already contains body configuration, named presets, nail settings and appearance integrations; build on that system rather than duplicating its catalogue. The feature-branch contract is implemented against the testing API; resource ownership and restoration still require native acceptance.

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

Provide a substantially larger gear browser, owned and laid out by Aetherloom. Keep the original small picker. Its **Expand** action opens the larger browser; the expanded browser does not replace it. It must support browsing enough results to find an item, with scrollable results and fixed filter/selection actions.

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

Expose and save known settings **before the refit completes**. Read the setting definitions from Aetherform's source/refit metadata, not only a finished generated mod. Pending configuration stays attached to the intended item/refit identity and is validated when the refit becomes available. Show a compact **Refit pending — settings saved** state; never claim the visual result is fitted before it is available. The feature branches retain stable setting/item identities; schema compatibility and delayed availability remain acceptance checks against Aetherform testing.

## Refits in both previews

Both the main Aetherloom character preview and the expanded gear-browser preview must resolve existing Aetherform refits and the selected appearance/body configuration, including gear not currently worn by the live character. Use the selected candidate's gear options in the browser preview.

Aetherloom owns preview actors and requests the appropriate configuration through the Aetherform integration. Aetherform owns refit generation, compatibility, activation and conflict resolution. Do not make Aetherloom independently enable every installed refit or duplicate Aetherform's activation policy. Whether compatible refits remain enabled in ordinary collections is an Aetherform concern.

Proposed technical approach: an isolated preview collection/context with the intended body, compatible existing refits and preview settings. Prototype collection assignment and resource resolution on the current CharaView actor before committing to that approach. Previewing or cancelling must not change the live character, collection settings or saved design. Missing Aetherform or unavailable refits should leave basic wardrobe controls usable and clearly identify which optional preview capability is unavailable.

Without Aetherform, the preview now receives a temporary collection containing the player's effective enabled/disabled mod settings, priorities and options (including inherited and temporary choices). No mod files are copied. The preview must never be parented to the player: Glamourer resolves that parent link as the same character identity. Refresh changed source settings, delete only owned collections on close, setup failure and unload, and retain a recovery journal for failed cleanup or crashes. Recovery skips journals belonging to other active game clients. Native confirmation of local Apply, redraw and sync isolation remains required.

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
