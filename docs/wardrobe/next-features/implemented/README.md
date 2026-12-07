# Implementation review — 5 December 2026

This is a source implementation on coordinated feature branches, not a published plugin update. The images below are captures of actual Aetherloom/Aetherglass ImGui controls. The desktop fixture supplies sample data and static character/item art from the approved concepts; these are not in-game actor/refit captures.

## Implemented

- Wardrobe / Appearance libraries with a shared window layout, fixed library controls, independent scrolling and fixed editor actions.
- Local full character presets and imported linked bases; original Glamourer files are retained. A pre-appearance migration backup is made before importing.
- Aetherform-supplied body shape/detail, single-select body hair, nail shape/paint/colour and race-aware Aetherstripe/Aethertuft controls.
- Local appearance bases, No base appearance, saved manual appearance selection, separate appearance assignments, priority recomputation and Reset character to game appearance/gear plus Manual.
- The existing quick picker plus an Expand action. The larger browser adds source/job/role/duty-name, levels, dye-channel and wearability filters, sorting, candidate preview and saved refit configuration.
- Pending gear settings retain stable identities and survive reopening. Browsing, cancelling, closing and switching designs do not commit candidates.
- Aetherform Wardrobe API v1 and isolated preview resource contexts. Its ordinary generation and permanent activation policy are unchanged.

## Fidelity audit of the three recent references

The [original audit](../../ui-polish-review/mockup-audit.md) is followed by the [correction review for all 67 elements](../../ui-polish-review/correction-review.md). The [reference/current viewer](../../ui-polish-review/mockup-comparison.html) uses only the three recent references. Shared components, group variants, field widths, popup composition, browser hierarchy and narrow layouts have been revised and rendered again; illustrative character art and catalogue data are excluded from layout matching.

## Latest consistency review

The [complete before/after gallery](../../ui-polish-review/README.md) covers 38 pages, pickers and menus, including the existing UI. The expanded browser also clamps its scaled minimum size to the viewport and wraps narrow level ranges. The shared control pass unifies joined selectors, selected outlines, icon geometry, dropdown chevrons, compact checkboxes and footer alignment. See the [scope checklist](../../../wardrobe-ui-plan.md) for retained features and pending native acceptance.

## Visual comparison — corrected implementation

These captures were inspected against the approved concepts, then adjusted and rendered again. Appearance and browser captures use the concepts' 1568 × 1000 canvas; outfit appearance uses 1586 × 992. Constrained layouts use 1000 × 760.

| Area | Approved concept | Actual controls | Comparison |
| --- | --- | --- | --- |
| Appearance mode | [Concept](../appearance-mode-v1.png) | [Implementation](appearance-mode.png), [colour picker open](appearance-colour.png) | Library/editor/preview proportions now match; underline tabs, flat outlined groups, aligned fields, separate nail colours, assignment context and paired footer actions replace the earlier cards. |
| Outfit appearance | [Concept](../outfit-appearance-v1.png) | [Implementation](outfit-details.png) | Compact base card, outlined Hair & face disclosure, left-side apply checkboxes, combined paint/colour rows, metadata chips, full-body preview and equally sized actions. |
| Expanded browser | [Concept](../expanded-gear-browser-v1.png) | [Implementation](gear-browser.png) | Segmented availability/dye filters, compact source controls, inline level ranges, job/level chips and ownership badges inside cards, camera toolbar and outlined refit configuration. |

The [quick picker](items.png) remains available. See the narrow [appearance](appearance-narrow.png), [outfit](outfit-narrow.png) and [browser](gear-browser-narrow.png) layouts: controls and actions remain accessible, while long content scrolls independently. Text tabs wrap if needed, and narrow library toolbars use a separate action row.

The preview and shell share the same opt-in slate backdrop sampler; the browser supplies its own matching solid backdrop to the native renderer. A small split-table overflow was removed. The preview fixture now uses a transparent full-body illustration instead of a face close-up or artwork with a baked-in background. This does not demonstrate native rendering or Aetherform refits. Sample result icons are reused fixture artwork; the game supplies real item icons and source/ownership data.

The controls follow the concepts within the application's font and native ImGui behavior. The sample library and acquisition results differ from the concept's illustrative content. Colour families use the existing native-style family selector, rather than showing a fictitious curated palette. Empty unsupported race sections are not fabricated. The assignment strip reports configured assignments, not an assertion that a particular rule is currently active.

## Validation

Aetherloom and the standalone renderer build. The ownership/application, import/metadata and appearance persistence/filter suites pass, as do the 21 Aetherglass regressions. Twelve rendered UI scenarios include the three new screens, an actually opened nail-colour popup, the retained quick picker, scrolling past item 24, global mode persistence, cancellation, switching designs and the three narrow layouts. Camera toolbar actions enqueue the existing rotation/zoom inputs; native camera/refit acceptance remains below.

## Fixture artwork

The [transparent character cutout](https://github.com/kaldigo/FFXIV-AetherglassUI/blob/codex/aetherloom-workspaces/WardrobePreview/character-cutout.png) was produced with the built-in imagegen tool from the approved appearance-mode concept. It is only embedded in the desktop preview project. All surrounding controls, layout and popups are captures of the real ImGui implementation.

Final cleanup prompt: “Clean this cutout's alpha mask. Keep the full character exactly as is, full body including boots, tail, hair and ears. The person and clothes must be fully opaque. Remove the soft glowing cloudy halo behind and around her entirely. Everywhere outside the character silhouette must have alpha zero, with normal antialiasing only along the edges of clothing/hair. No shadow, no background color, no backdrop, no halo. Transparent PNG cutout.”

## Native acceptance still required

Verify the preview collection assignment on actor 447 in game, including refits for unequipped gear, different body sizes/races, body/detail overrides, delayed refit availability, camera preservation and party-portrait/zoning release. Verify live application and Reset restore both Glamourer and temporary Aetherform contributions. These native results cannot be inferred from the standalone fixture or compilation. An implementation release must publish Aetherloom together with the matching testing Aetherform API and register the verified builds in the installation feed.
