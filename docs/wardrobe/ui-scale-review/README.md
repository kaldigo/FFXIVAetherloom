# UI scale correction

[Same-size comparison and all 38 current views](index.html)

The before images are rendered from the exact 0.1.0.69 source (`0b9f24f`) and pinned Aetherglass (`7013b80`). Both before and after use **1180 × 730 and the same 16px base font**. Static character art and sample data are identical.

Removed Aetherloom's extra root/pane/form/action font multipliers. Layout scale is derived once from the inherited framework font; the plugin does not replace the user's normal font size. Titles keep a modest heading role; body text, inputs and actions inherit the normal size. Compact frame padding, rows, tabs and footer controls retain the design language. Preview controls wrap at constrained widths with larger user fonts rather than overlapping.

Measured body/action fonts are 16px in every checked panel with a 16px base, and 24px with a 24px base. The JSON measurements alongside this file record root, sidebar, editor, form, action, browser and preview heights. The preview harness now rejects unexpected magnification for every captured scene, including a change from the inherited root font. `CaptureGallery.ps1` accepts explicit width, height and font size and defaults to the normal 1180 × 730 window.

Normal and larger-font checks passed for Appearance, expanded browser, nail popup, Settings, plate-copy callbacks and preset favourites. All 38 normal-size views rendered successfully. The shared UI regression suite passed. Native preview/refit behaviour is unchanged by this layout correction and remains a separate in-game test.

The earlier 1568 × 1000 implementation-history captures remain archived in `../ui-polish-review`; they are superseded for sizing acceptance by this comparison.
