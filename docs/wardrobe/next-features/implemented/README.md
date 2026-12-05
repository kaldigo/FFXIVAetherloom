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

## Visual comparison

| Area | Approved concept | Actual controls |
| --- | --- | --- |
| Appearance mode | [Concept](../appearance-mode-v1.png) | [Implementation](appearance-mode.png) |
| Outfit appearance | [Concept](../outfit-appearance-v1.png) | [Implementation](outfit-details.png) |
| Expanded browser | [Concept](../expanded-gear-browser-v1.png) | [Implementation](gear-browser.png) |

[The retained quick picker](items.png) and [narrow appearance layout](appearance-narrow.png) are also captured. The implementation uses the application's actual font metrics and shared control sizing; character artwork in the fixture is illustrative. The approved concepts remain the visual target for subsequent polish.

## Validation

Aetherloom builds and passes ownership/application, import/metadata, appearance priority/restoration, restart persistence, shared-base migration/idempotence, Steward item-reference and gear-filter checks. The seven Python acquisition-catalogue checks pass. Aetherglass passes 21 existing regressions. Eight UI scenes cover the new views, quick-picker scrolling past 24 items, global mode state, browser cancellation and switching designs; a 1000-pixel layout capture checks constrained width. Aetherform testing builds and passes focused wardrobe-contract, preset and body-configuration checks.

## Native acceptance still required

Verify the preview collection assignment on actor 447 in game, including refits for unequipped gear, different body sizes/races, body/detail overrides, delayed refit availability, camera preservation and party-portrait/zoning release. Verify live application and Reset restore both Glamourer and temporary Aetherform contributions. These native results cannot be inferred from the standalone fixture or compilation. An implementation release must publish Aetherloom together with the matching testing Aetherform API and register the verified builds in the installation feed.
