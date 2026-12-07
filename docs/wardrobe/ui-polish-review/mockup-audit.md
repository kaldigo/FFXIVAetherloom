# Recent mockups versus current implementation: element audit

Reviewed 5 December 2026 against current Aetherloom source `52b9c24` and Aetherglass `f2323e3`.

**The current UI is not yet a close reproduction of the three recent mockups.** The previous gallery measured change between two implementations; that is useful history, but it is not a fidelity check against the approved design. The prior assessment overstated the match.

Only these three references are used. Earlier initial renders are excluded from the acceptance comparison. This is an audit, not an implementation change or a new release.

- [Appearance mode reference](../next-features/appearance-mode-v1.png) / [current with colour popup](after/appearance-colour.png)
- [Outfit Appearance reference](../next-features/outfit-appearance-v1.png) / [current](after/outfit-details.png)
- [Expanded browser reference](../next-features/expanded-gear-browser-v1.png) / [current](after/gear-browser.png)
- [Open the reference/current comparison viewer](mockup-comparison.html)

Appearance and browser pairs share a 1568 × 1000 canvas. The outfit concept is 1586 × 992 versus a 1568 × 1000 capture; relative composition is compared rather than treating that small canvas difference as a defect. Character artwork, particular outfits, palette contents and sample catalogue data are not used as evidence of UI failure. Backdrop, frame and control geometry are.

> Follow-up: [Correction review and verification](correction-review.md) records the implementation changes and final render comparison for every element below. This file preserves the original findings.

## Findings


## Shared frame and sidebar

| Element | Assessment | Recent reference | Current implementation | Required response |
| --- | --- | --- | --- | --- |
| Three-column proportions | Close | Library / editor / full-height preview, with restrained vertical dividers. | At the common 1568 px canvas, the appearance mockup divides near x=343 and x=1098; current near x=344 and x=1095. This is already close. | Keep the proportions; do not treat the whole layout as needing replacement. |
| Surface treatment | Mismatch | Soft navy/slate/violet variation, gently differentiated surfaces and subtle highlights. | Much flatter, nearly uniform navy; panels and controls lose the mockups’ depth and hierarchy. | Match surface colours, tonal separation and subtle highlights as a system. |
| Typography | Mismatch | Larger design titles, tab labels, section headings and primary-action text, with clear role differences. | Titles and many labels are visibly smaller; headings and ordinary field labels have less separation. | Set role-specific text sizes, weights and baselines. A single global scale will not fix all elements. |
| Application chrome | Close | Small woven mark, Aetherloom title and centred close control. | The basic arrangement and centred X are present; text scale and surface treatment differ. | Retain the structure and tune it with the typography/surface pass. |
| Wardrobe / Appearance selector | Partial | Joined control with an icon plus text in each segment. | Joined control and selected outline now exist, but both mode icons are absent. | Add the reference’s icon/text composition and match the selected fill, rather than outline alone. |
| Wardrobe toolbar | Mismatch | Four generously sized, evenly spaced icon actions occupying a dedicated row. | A Wardrobe heading shares a row with a small cluster of actions at the right. | Use the dedicated, evenly distributed toolbar shown in the recent outfit mockup. |
| Appearance toolbar | Partial | Appearance presets label with three compact actions beside it. | Appearances label and three actions are approximately in that arrangement; glyphs and spacing differ. | Match this mode’s own header treatment; do not force the Wardrobe toolbar layout onto it. |
| Toolbar glyphs | Mismatch | Simple plus, folder, import and settings glyphs. | New design uses a hanger-plus; new folder uses a folder-plus. Their visual complexity differs from the references. | Match the reference glyphs, stroke weight and optical centring. |
| Search field | Mismatch | Leading magnifying-glass icon, with the Wardrobe filter action outside the field. | Plain placeholder text without the magnifier. | Add the search icon and account for its padding. The extra Appearance filter action is an addition not illustrated in that reference. |
| Tree and list presentation | Partial | Clear folder/hanger glyphs, restrained indentation and a saturated teal selection treatment. | Basic tree structure exists, but glyphs are smaller and selection is muted grey/green. Wardrobe rows are tighter than the recent outfit example. | Match glyph scale, selection colour, row height and indentation; sample folder names are not defects. |
| Sidebar indicators | Mismatch | Recent outfit example places favourite and checked indicators at the right of the selected design row. | Current example has a small assignment dot by the hanger and no equivalent right-side composition. | Define and render real favourite/assignment indicators in the reference positions, not decorative placeholders. |
| Mode-specific root wording | Partial | Wardrobe reference shows a wardrobe root; Appearance reference shows a preset-folder tree. | Appearance still labels its root Wardrobe root. | Use mode-appropriate wording; do not require the mockup’s illustrative folder names. |
| Tabs | Mismatch | Tabs spread across the editor width, with a substantial selected underline. | Tabs are packed toward the left; underline and tab widths are much shorter. | Match distribution, clickable width, selected stroke and vertical spacing. |
| Global Manual / Assignments control | Close | Inset joined control with centred labels and a selected teal outline. | Padding, joining and footer alignment now broadly match. Fill, hue and text treatment are still flatter/smaller. | Keep the corrected geometry; finish colour and type treatment. This is not the main remaining discrepancy. |
| Primary / secondary actions | Partial | Two balanced actions with stronger text and primary emphasis. | Equal widths and bottom alignment are present; type, fill and emphasis still differ. | Match the button roles rather than simply making every control the same size. |
| Preview column | Partial | Full-height presentation integrated into the window’s soft backdrop. | Column placement is close and the inset gap is gone; backdrop is much flatter and the fixture illustration is different. | Match the UI backdrop/framing. Character face, clothing, lighting and pose are excluded from this fidelity judgment. |

## Appearance mode and nail-colour popup

| Element | Assessment | Recent reference | Current implementation | Required response |
| --- | --- | --- | --- | --- |
| Preset title and audience badges | Mismatch | Race and gender are separate, icon-bearing chips on the title row. | One combined Miqo’te - Female chip appears below the title, followed by Current context text; a boxed star is added beside the title. | Restore the title-row hierarchy and separate badges. Retain any wanted favourite action without turning it into an unrelated boxed field. |
| Body-hair group | Partial | Compact outlined group, a light heading and a moderate-width selector. | Outlined structure exists, but the heading treatment is different and the selector stretches much farther across the editor. | Match caption weight, internal padding and field width. |
| Nails row order | Mismatch | Shape, Paint fingernails, Paint toenails, Fingernails colours, Toenails colours. | Shape, Paint fingernails, Fingernails colours, Paint toenails, Toenails colours. | Use the reference reading order; this is a layout difference rather than a provider-data difference. |
| Nails labels and sizing | Partial | Short Shape label and compact rows with clear separators. | Nail shape label, taller spacing and a larger overall group. | Match the group’s density and label hierarchy without changing the saved setting. |
| Nail swatches | Partial | Clearly grouped channel swatches with a strong selected outline for the active channel. | Two channels exist, but active-channel presentation and grouping are weaker. | Keep both channels and match spacing, size and selection emphasis. |
| Miqo’te selectors | Mismatch | Short selectors suited to short values; they do not fill the central column. | Both selectors use the same long field width as generic form choices. | Support per-field widths. The generic stretched row is not faithful here. |
| Aetherform attribution | Mismatch | Small information icon and subdued italic/provider note. | Plain disabled-colour text without the icon or equivalent hierarchy. | Match the compact attribution treatment. |
| Appearance assignment strip | Partial | Padded outlined context pill with a location icon above the action row. | A smaller, flatter chip without the icon. | Match the container, padding and icon. The particular location/job text is sample data. |
| Popup attachment | Mismatch | Colour popup has a visible pointer to its channel swatch and sits beside the edited area. | Generic rounded rectangle, no pointer, placed lower/left over more of the form. | Anchor it to the actual channel, include the pointer and clamp the popup without obscuring unnecessary fields. |
| Popup size and heading | Mismatch | Compact but prominent heading, balanced close control and a distinct header/content hierarchy. | Wider, relatively short popup with a smaller heading; its sizing follows the current palette’s content. | Match the container proportions and header metrics while accommodating real palette data. |
| Palette grid | Partial | Consistent square cells, narrow gutters and a clearly distinguished selected cell. | Family navigation and cells exist, but cell shapes/gutters and selection treatment differ. | Match cell geometry and focus/selection. Do not invent colours or flatten the real dye-family semantics to reproduce illustrative palette contents. |
| Favourites section | Mismatch | Star-marked heading, separated swatches and a visible add affordance. | Plain Favourites heading and swatches, with right-click saving but no matching add affordance. | Match the hierarchy and make the supported add interaction discoverable; a plus action would need a real defined behavior. |
| Selected-colour section | Partial | Selected colour has a swatch and readable colour name. | The swatch is present; this fixture displays a hex string because its illustrative colour is not an exact dye match. | Match section spacing and name presentation. Hex fallback is not proof that named real dyes are unsupported. |

## Outfit Appearance tab

| Element | Assessment | Recent reference | Current implementation | Required response |
| --- | --- | --- | --- | --- |
| Title and favourite | Partial | Large title and an unboxed star beside it. | Smaller title and a star inside a square outlined button. | Keep the favourite action, but match size, spacing and the lighter unboxed treatment. |
| Ownership bypass | Partial | Quiet right-aligned label and toggle with balanced baseline alignment. | The basic placement is right, but label text, scale and toggle treatment differ. | Tune to the reference rather than changing its behavior. |
| Weapon/job badge | Mismatch | Distinct BRD badge with weapon icon and teal outline. | Bard appears as an ordinary metadata chip with no job/weapon glyph. | Give the automatic weapon/job badge its own treatment, separate from ordinary tags. |
| Tag chips | Partial | Spacious, readable secondary chips. | Smaller, more tightly packed chips and overflow indicator. | Match type, padding and role hierarchy. Different sample tags are not a defect; overflow handling is a useful addition. |
| Base appearance card | Mismatch | Label at left, selector aligned at the right; helper text left and current base right on the lower line. | Selector starts much farther left; helper and Current text run together near the left on the next line. | Use the reference’s two-row alignment and width allocation. |
| Hair & face disclosure | Partial | One framed row, leading disclosure chevron, compact summary and a trailing affordance. | The basic framed row and summary exist; text size, vertical spacing and trailing affordance differ. | Match the row composition and collapse/expanded treatment. |
| Body detail overrides group | Mismatch | Collapsible group with a teal-tinted header band. | Always-open outline with a caption interrupting its top border. | Introduce the actual collapsible, banded group variant rather than reusing the Appearance-mode outline. |
| Override rows | Partial | Checkboxes precede labels, with aligned fields and light separators. | Left checkboxes are now correct, but row height, field widths and separator geometry differ. | Preserve the corrected side; match the rest of the row grid. |
| Paint and colour composition | Mismatch | Paint toggle, a separate Fingernail/Toenail colours label and channel swatches aligned at the far right. | Toggle followed immediately by two unlabelled swatches near the field’s left edge. | Give paint state and colour channels separate columns within the same row. |
| Extra inheritance/clear area | Adaptation | No extra note/button block inside the reference group. | Unchecked-settings helper and Clear overrides button add substantial height. | The extra action may be useful, but place it quietly without inflating the group; it is not a matched element. |
| Miqo’te group | Mismatch | Collapsible teal-header group with aligned selectors. | Always-open outline titled Miqo’te details. | Use the outfit-specific group treatment; the Appearance-mode caption style is a different reference. |
| Other races disclosure | Mismatch | Explicit Other races row and explanation when no fixed base is selected. | No equivalent consolidated disclosure. Code renders supplied setting groups directly. | Provide the affordance when other race settings actually exist. Do not fabricate empty provider settings. |
| Preview display toolbar | Mismatch | Grouped design-state icons, divider, explicit Draw label/toggle, separate reset. | Loose circular icons; draw is another icon and reset sits beside it, without the same grouping or label. | Keep tri-state design settings and preview-only draw/reset semantics; match the reference grouping and discoverability. |
| Additional context row | Adaptation | The outfit reference ends with Apply / Reset without the new assignment chip. | Current layout also shows assignment context. | This later functional addition is not inherently wrong, but it must fit the target hierarchy instead of redefining it. |

## Expanded gear browser

| Element | Assessment | Recent reference | Current implementation | Required response |
| --- | --- | --- | --- | --- |
| Window/header relationship | Mismatch | Aetherloom title bar remains clearly above the browser header. | Floating browser overlaps that bar and leaves slivers of the underlying UI visible. | Match the intended chrome relationship and placement, rather than treating the overlap as an incidental window default. |
| Column proportions | Close | Filter rail, broad results area, right preview/configuration. | The overall proportions are close at the reference canvas. | Keep them; fix the internal composition and density. |
| Filters heading and Clear | Mismatch | Prominent Filters heading with Clear aligned to the rail’s right. | Smaller heading with a tiny boxed Clear immediately beside it. | Match heading scale and action placement. |
| Availability group | Mismatch | A labelled, collapsible group with a compact segmented selector. | No Availability heading/disclosure; a taller selector sits directly below the rail heading. | Restore the group hierarchy and use a smaller segment height for this role. |
| Job / role group | Mismatch | Collapsible section; job selector first, search below it with a search icon. | Fixed section; search first, selector below; no magnifier. | Match order, folding, icon and spacing. |
| Source group | Partial | Collapsible source section with light separators and compact checkbox rows. | Collapsing and source checkboxes exist; divider, heading and selected-state treatment differ. | Match those elements. Different checked sources and an Unknown entry are data/state, not visual defects. |
| Specific duty selection | Mismatch | Conditional Any dungeon-style searchable selector. | Code offers a conditional free-text duty-name field. It is absent in the current screenshot because no duty source is selected. | Record the control-type difference; do not confuse the screenshot’s unselected state with missing duty filtering. |
| Equip/item-level filters | Mismatch | Each range is inline with its collapsible label. | Both ranges are stacked under their labels even at the full comparison canvas; other groups do not collapse. | Fix the breakpoint and inline allocation, and provide the reference’s folding. |
| Dye-channel selector | Mismatch | Compact Any / 1 / 2 under a collapsible heading. | Taller Any / None / 1 / 2 under a fixed label. | Match density/folding. None is a functional addition to preserve deliberately, not a reason to enlarge all segments. |
| Wearability control | Mismatch | Label on the left, small toggle aligned at the right. | A checkbox at the left. | Match the toggle and alignment while preserving the current race/gender semantics. |
| Search/sort/results count | Mismatch | Leading search icon, separate sort control, count aligned on the same toolbar row. | No magnifier; count is on a second line. | Rebuild the toolbar row to the reference proportions. |
| Result-card density | Mismatch | Compact rows with larger readable name/source hierarchy; about nine sample rows fit. | Rows are taller while text looks smaller relative to the card; about eight fit. | Correct card height, type roles and internal padding together. Global scaling alone would worsen one side of this mismatch. |
| Result-card metadata | Mismatch | Job badges and level/configuration cues form a right-side information column. | All job and level chips are under the name at the left; configuration cue is absent. | Use the reference’s columns and show real configuration capability where available. |
| Owned badge | Mismatch | Outlined badge with a checkmark. | Small filled Owned badge without a checkmark. | Match stroke, icon, padding and alignment. |
| Selected result | Mismatch | Strong teal selection fill and bright outline. | More muted green/grey fill with a different outline treatment. | Use the agreed selected-card treatment; the current card still has its own hardcoded selection colours. |
| Preview area | Close | Full-body candidate preview above its controls and selected-item details. | The basic placement and useful wide-window preview area are close. | Judge the frame, not the different illustrated character/model. Native refit fidelity is a separate test. |
| Camera toolbar | Mismatch | Centred four-action pill with a divider between rotate and zoom. | Five individual square buttons aligned left, including an extra reset. | Match the grouped pill and optical centring; keep reset available in a deliberate secondary position. |
| Selected-item heading | Mismatch | Large item name with a subordinate source/ownership line. | Small regular-weight name and source text. | Give this area its intended heading hierarchy. Empty fixture source data is separate from its styling. |
| Gear configuration container | Mismatch | Defined header row with Aetherform/provider indicator. | Caption in a plain outline; no matching provider/header composition. | Use the proper container variant rather than a generic form section. |
| Gear configuration toggles | Mismatch | Toggles aligned at the far right of each row. | Toggles use the generic form field column closer to the middle. | Use right-anchored switch fields for this group, not the shared choice-field fraction. |
| Refit readiness status | Mismatch | Separated footer state with an icon, concise status and secondary model note. | Plain status sentence inside the group. | Implement the status presentation. The actual pending/ready text must follow real state, not force the mockup’s illustrative pending example. |
| Empty / Invisible footer actions | Mismatch | Icon-plus-text actions, visually separated and quieter than confirmation. | Two ordinary boxed text buttons. | Match iconography, grouping and action hierarchy. |
| Cancel / Use item | Partial | Balanced right-aligned secondary and primary actions. | Placement is broadly correct; sizing, type and primary fill differ. | Tune with the shared action tokens, keeping the confirmation semantics. |
| Sample content | Data/state | Illustrative items, counts, checked sources, ownership and pending-refit example. | Different fixture items, reused thumbnails, counts and readiness. | Do not manufacture catalogue data or false pending/owned states to imitate an image. |

## Correction order

1. Match typography, surfaces, tab distribution and the mode-specific sidebar/toolbar layout. These affect every screen and are not fixed by a universal button style.
2. Add the correct container and row variants: simple outlines for Appearance mode, collapsible header bands for outfit overrides, separate paint/colour columns, and right-anchored configuration switches.
3. Rebuild the expanded browser’s filter hierarchy, result-card grid, toolbar, camera pill and footer actions against its reference.
4. Finish popup anchoring, heading/cell geometry, favourites and status/attribution presentation.
5. Render reference/current pairs again at the comparison canvases. Verify each row above; distinguish deliberate functional additions from actual matches.

## Views not specified by these three references

The Gear and Accessories editor pages, full Character/Body shape pages, Details, Assignments, Settings, the quick picker and library menus do not have their own layout reference in these three images. Shared typography, colour and control rules can be applied to them, but their page-specific layouts must not be declared matched to an absent reference. Create additional mockups if exact layout approval is needed.

## Scope and validation

These findings are visual/layout findings. They do not revoke agreed features such as Owned defaults, No base appearance, per-slot ownership, favourites, Empty/Invisible, Reset, assignment context or the existing quick picker. Keep those functions and integrate them deliberately. Native character/refit rendering remains unverified by static fixture art. No plugin code was changed for this audit.
