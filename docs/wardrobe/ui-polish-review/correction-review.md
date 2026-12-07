# Recent mockup correction review - 5 December 2026

**Sizing correction:** [Current 1180 × 730 renders and font-scale measurements](../ui-scale-review/README.md) supersede these earlier captures for control-size acceptance.

Only `appearance-mode-v1.png`, `outfit-appearance-v1.png` and `expanded-gear-browser-v1.png` are visual references. The original audit is preserved in [mockup-audit.md](mockup-audit.md). This is the subsequent implementation review, not a claim of pixel identity with generated artwork.

[Open reference/current pairs](mockup-comparison.html) · [All 38 before/after views](index.html)

The final captures use 1568 × 1000 for Appearance and the browser, and 1586 × 992 for outfit Appearance. Additional 1000 × 760 captures check constrained layouts. The before gallery remains the earlier implementation baseline; after images are rebuilt from this correction pass.


## Shared frame and sidebar

| Element | Verified implementation / deliberate difference |
| --- | --- |
| Three-column proportions | Kept the 22% library and fixed preview proportions; editor absorbs width changes. |
| Surface treatment | Revised root gradient, translucent frame fills, selected teal fills and panel headers. Procedural shading approximates the painted reference; it does not reproduce its texture. |
| Typography | Separate title/tab/card/heading roles; fixed layout scale independently of form font scale; larger editor and action text. |
| Application chrome | 53px workspace header retained above the browser; centred close controls and existing woven mark. |
| Wardrobe / Appearance selector | Joined icon/text segments, selected fill and outline; label plus icon scales together at narrow widths. |
| Wardrobe toolbar | Dedicated four-action row with equal button widths. |
| Appearance toolbar | Appearance presets plus three compact actions; wraps onto a second line in constrained windows. |
| Toolbar glyphs | Simple plus, folder, import and settings vector glyphs with consistent strokes. |
| Search field | Magnifiers and inset field text; external filter action retained, including the functional extra preset filter. |
| Tree and list presentation | Larger folder/hanger glyphs, taller design rows and stronger teal selection. |
| Sidebar indicators | Favourite star and assignment check render at the right from actual state; no decorative fake indicators. |
| Mode-specific root wording | Appearance root replaces Wardrobe root in preset mode. |
| Tabs | Generous equal tab hit areas capped to the reference rhythm; substantial selected underline and full editor separator. |
| Global Manual / Assignments control | Existing joined geometry retained; teal fill/outline and optically centred labels. |
| Primary / secondary actions | Equal-width footer actions, larger action text and distinct primary/secondary emphasis. |
| Preview column | Full-height integrated preview; native backdrop samples the same root gradient. Static actor art is illustrative. |

## Appearance mode and nail-colour popup

| Element | Verified implementation / deliberate difference |
| --- | --- |
| Preset title and audience badges | Separate race and gender icon badges inline with the preset title; favourite action retained beside the title. |
| Body-hair group | Light caption in the outline, moderate 272-unit field and fixed row height. |
| Nails row order | Shape, both paint toggles, then both colour rows. |
| Nails labels and sizing | Shape label and Fingernails/Toenails labels with consistent alignment and vertical rhythm. |
| Nail swatches | 34-unit channels, separated spacing, selected outline and channel-specific popup. |
| Miqo’te selectors | 128-unit selectors for race-specific choices instead of full-width fields. |
| Aetherform attribution | Information glyph, subdued italic note and provider-status tooltip. |
| Appearance assignment strip | Pin icon in an outlined context pill above the anchored footer; values remain real assignment data. |
| Popup attachment | Anchored beside the active channel, directional pointer and viewport-aware popup placement. |
| Popup size and heading | 288-unit popup, divided heading and centred close action; native text rendering differs from generated artwork. |
| Palette grid | All native families retained; eight columns in a four-row scrolling palette; width allows for scrollbar. |
| Favourites section | Star heading, real saved swatches and add-selected action; palette right-click saving retained. |
| Selected-colour section | Selected swatch plus real dye name, or Custom colour with hex tooltip when unmatched. |

## Outfit Appearance tab

| Element | Verified implementation / deliberate difference |
| --- | --- |
| Title and favourite | Large title with an unboxed favourite action. |
| Ownership bypass | Right-side label and switch retained; per-design behaviour unchanged. |
| Weapon/job badge | One compact pill per job, with the actual flat SVG symbol tinted teal and its abbreviation. Duplicate jobs are omitted. |
| Tag chips | Separate metadata chips; overflow count preserved rather than discarding additional tags. |
| Base appearance card | Compact card with label/dropdown row and helper/current-context row; narrow mode stacks context. |
| Hair & face disclosure | Outlined disclosure with leading chevron, explanatory text and trailing affordance at full width. |
| Body detail overrides group | Collapsible teal header-band variant with outlined body. |
| Override rows | Square left apply checks and wide choice fields filling the available right column. |
| Paint and colour composition | Apply/label, paint switch, colour caption and paired right-side swatches; narrow mode drops redundant caption. |
| Extra inheritance/clear area | Extra body strip removed; clear-overrides action remains in the header context menu. |
| Miqo’te group | Matching teal-header group, left apply checks and wide fields. |
| Other races disclosure | Deliberate disclosure below the race group; unsupported provider settings are not fabricated. |
| Preview display toolbar | Four tri-state circles, divider, labelled Draw switch and separate camera reset; compact controls fit narrow preview. |
| Additional context row | Real assignment context retained above actions, alongside Copy to glamour plate on every wardrobe tab. Context text is width-bounded so it cannot cover that action. |

## Expanded gear browser

| Element | Verified implementation / deliberate difference |
| --- | --- |
| Window/header relationship | Browser is a child page below the app header, using available body bounds; fixes header occlusion. |
| Column proportions | Filter/results/preview dividers follow the reference; custom pane padding avoids oversized gutters. |
| Filters heading and Clear | Filters heading with quiet right-aligned Clear action. |
| Availability group | Collapsible heading above compact Owned/All/Missing segments. |
| Job / role group | Collapsible group with job selector above job-name search. |
| Source group | Collapsible group of compact square multi-select checkboxes; Unknown retained for real unclassified data. |
| Specific duty selection | Searchable duty selector appears for selected dungeon/trial/raid sources, using catalogue values. |
| Equip/item-level filters | Heading and inline ranges at full width, wrapped rows when constrained. |
| Dye-channel selector | Compact equal segments; None remains as a functional option beyond the illustrative reference. |
| Wearability control | Right-aligned toggle; wide label column avoids truncating the caption. |
| Search/sort/results count | One row with search, sort and current result count. |
| Result-card density | 66-unit result cards fit nine visible results at the reference canvas. |
| Result-card metadata | Right-side job chips and level, with configuration glyph only when the item actually has configuration. |
| Owned badge | Outlined check-mark badge, rather than a filled status block. |
| Selected result | Strong teal fill and selected outline. |
| Preview area | Full-body candidate preview above camera controls and item details; native actor/refit fidelity is separate. |
| Camera toolbar | Centred four-action pill with rotate/zoom divider; reset remains available in its context menu. |
| Selected-item heading | Heading-sized item name with subordinate real source text when supplied. |
| Gear configuration container | Header/body container with right-aligned Aetherform/provider indicator. |
| Gear configuration toggles | Switches aligned at the far right with stable widths. |
| Refit readiness status | Separated icon-bearing status; pending/ready text follows actual provider state, with fallback note for pending. |
| Empty / Invisible footer actions | Quieter icon-plus-text footer actions. |
| Cancel / Use item | Right-aligned secondary Cancel and primary Use item with equal sizes. |
| Sample content | Illustrative items, counts, ownership, source selection and actor art differ deliberately; no false data introduced. |

## Verification

- Preview harness rebuilt successfully; all 38 gallery scenes captured without errors.
- Browser cancel/design-switch, global mode persistence and scrolled gear selection interaction checks passed.
- Appearance/body-detail, outfit overrides and browser inspected at 1000 × 760; narrow toolbar wrapping, joined-label fit and preview-control overlap corrected.
- 21 shared navigation/search/layout/draft regression checks passed. Aetherloom Release build and Ownership/Imports suites passed (NuGet vulnerability lookup warning from restricted network only).
- Generated character art, sample catalogue data and exact font rasterisation are not native rendering evidence. Native CharaView and Aetherform refits still require in-game acceptance.
- No plugin release or installer/feed promotion is part of this source/UI task.

## Function-access follow-up

The preset favourite action was omitted during the visual pass and is restored. Copy to glamour plate was present only on Gear/Accessories; it is now visible on all five wardrobe tabs. The existing availability gate and native copy implementation are unchanged. The assignment badge clips to its allocated width and exposes full text on hover.

Actual ImGui click checks pass for plate copying from Gear, Accessories, Appearance, Details and Assignments, plus preset favourites. Narrow checks pass for both actions at 1000 × 760. The fixture verifies callback access, not a native plate write.

## Job icon correction

The framed game-icon family and subsequent gold-glyph attempt were unsuitable for the intended flat UI. The final header uses the actual flat class/job SVG symbols from XIVAPI's Companion App font set, rasterized to transparent white and tinted teal by Aetherglass. The original SVGs, license and reproducible conversion tool are in `assets/job-icons` and `tools/JobIconRasterizer`.

Each job has its own compact pill, following the user's explicit preference. Normal and 1000 × 760 multi-job renders are checked. These are actual glyph assets, not custom approximations or generated icons.
