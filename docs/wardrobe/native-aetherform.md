# Native Aetherform appearance integration

Opt-in testing integration; native rendering still needs in-game acceptance.

Marks and tattoos use catalogue-driven Aetherform overlays. Each appearance
preset saves independent enabled, named colour and (where supported) custom
colour choices. Outfit appearance overrides use the same keys and normal base
preset composition. Asset coverage is authoritative; there are no face/body
coverage controls. Ear tips are also per preset, with only Off and Highlights.

The Overlays tab shows selected layers rather than every catalogue entry. Add
opens a searchable design/artist picker; selected designs are excluded to prevent
duplicates. Layers can be disabled, reordered, changed or removed. Removal keeps
their colour choices for later reuse. Custom ink channels use the existing dye
colour picker. The four-layer limit applies to overlapping shader layers on one
material, not the total number of selected designs.

Outfits inherit the base appearance's entire overlay list until Use own overlays
is selected. That action copies the effective list, including colours and disabled
rows. An outfit override replaces the whole list; an explicit empty list clears
overlays. Use base overlays removes only overlay overrides, leaving body/nail and
ear-tip settings alone. Without a fixed base, inheritance follows the currently
resolved appearance. Existing flat overrides retain their old behaviour until
edited into an explicit list. New appearance presets snapshot the current list.

Settings → Appearance selects multiple named Penumbra collections independently
for Better Miqo’te tails and replacement ears. Off clears a selection. Collection
IDs preserve choices through renames; Penumbra assignments determine which players
or NPCs use the appearance. These choices are separate from
physics and from saved wardrobe presets. Changes remain a draft until Apply;
Discard or leaving that settings page drops the draft. Aetherform rejects stale
drafts and changes which would overwrite its own pending Apply/Discard edits.

## Contracts

Existing wardrobe V1 signatures remain unchanged. The flat Aetherform object in
each saved design accepts these additional string keys:

| Key | Values |
| --- | --- |
| `appearance:overlay:<catalogue-id>:enabled` | `true`, `false` |
| `appearance:overlay:<catalogue-id>:color` | Catalogue colour names; Custom only when advertised |
| `appearance:overlay:<catalogue-id>:custom` | sRGB `#RRGGBB` |
| `appearance:overlay:<catalogue-id>:custom:<index>` | Additional sRGB ink colours, starting at index 1 |
| `appearance:overlay-order` | JSON-encoded string array of selected IDs, including disabled selected rows; `[]` is explicit clearing |
| `appearance:ear-tips` | Off, Highlights |

`Aetherform.GetAppearanceCapabilities.V1() -> string` returns JSON describing
native support and readiness. Without it, Aetherloom sends only legacy/body/nail
keys to wardrobe V1; unsupported native choices remain saved unchanged. Existing
standalone Aetherstripe/Aethertuft choices are no longer exposed or sent by
Aetherloom. Old stored fields remain untouched but are ignored; native overlays
and ear tips continue to work. Aetherform's own standalone integrations are
unchanged, and Aetherloom still previews the normally assigned collection's mods.

`Aetherform.GetAppearanceGlobals.V1() -> string` returns JSON with an opaque
Revision, Tails, Ears, ReplacementEars and Status.
`Aetherform.ApplyAppearanceGlobals.V1(string expectedRevision, string valuesJson)
-> string` returns an empty string on success or an error. Values are a string
dictionary containing Tails, Ears and ReplacementEars (`true`/`false`). Global
scopes are deliberately rejected in the preset contract, and per-preset ear tips
are rejected in the global contract.

`Aetherform.GetAppearanceOverlayCatalogue.V1(string stateJson) -> string` returns
Version, Ready, Revision, Status, Definitions and Rows. Definitions contain Id,
Name, Colors, Channels, Defaults, SupportsCustom, Author and Website. Rows contain
Id, Enabled, Color and CustomColors. No resource paths or coverage selectors are
exposed. Invalid selections return a status while retaining catalogue definitions
so the user can repair the list. Reading this endpoint never applies a context or
changes global settings.

The capabilities `OverlayLists` and `MultiColorOverlays` are checked separately.
Extra ink keys are omitted when unsupported without changing saved data. Applying
an explicit ordered list on an older provider returns an update message instead
of silently merging or restoring the provider's default overlays. Older flat
controls remain available in the Overlays tab. Missing catalogue entries remain
visible and removable; unknown removed-entry colour history is retained.

## Preview isolation and compatibility

Native-aware previews use Aetherform's owned, journalled temporary collection.
The snapshot resolves the player's underlying assigned collection with only
Aetherform's own native appearance redirects suspended, restoring them in a
finally block without redrawing the real character. Selected overlays and ear
tips are then composed with the preview's resolved body, refits and existing
mods. Game file swaps are resolved as game resources, not filesystem paths.
An explicitly disabled overlay masks an inherited native overlay.

Live native choices use temporary redirects on the player's persistent collection,
without changing the character's collection assignment. Other characters using
that collection share its appearance; use a dedicated character collection for
personal choices. This keeps unmodified Proteus's collection settings available.
Release clears the live choices and restores the normal preset result. Preview
release, replacement, expiry and unload use the existing exact-ID collection
journal. Browsing never applies global scope settings or edits imported mods.

The old Aetherform global HighlightTips property remains a fallback for saved
presets lacking the new nullable preset choice; an explicit Off overrides it.

## Current limits

- The catalogue is supplied by Aetherform; the current expansion contains twenty
  designs/layouts and up to four custom ink colours per design. Aetherloom bundles
  no artwork and exposes only advertised features.
- Vanilla-ear tufts and vanilla highlight tips remain unavailable. Replacement
  ear earring fitting is also unfinished.
- Aetherform owns shader and material compatibility validation. Aetherloom never
  disables standalone mods when browsing or preparing preview resources.
- Native rendering, scopes and cleanup still require in-game QA. Automated
  checks cover contracts, preset persistence, scope separation, old-provider
  filtering, material/mask generation and the existing preview ownership journal.
