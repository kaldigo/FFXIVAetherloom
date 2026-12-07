# Native Aetherform appearance integration

Opt-in testing integration; native rendering still needs in-game acceptance.

Marks and tattoos use catalogue-driven Aetherform overlays. Each appearance
preset saves independent enabled, named colour and (where supported) custom
colour choices. Outfit appearance overrides use the same keys and normal base
preset composition. Asset coverage is authoritative; there are no face/body
coverage controls. Ear tips are also per preset, with only Off and Highlights.

Settings → Appearance holds global Better Miqo’te tail scope, ear scope and ear
appearance (Vanilla or Replacement). Scopes are Off / Self / Everyone; Everyone
includes NPCs and affects local rendering only. These choices are separate from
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
| `appearance:ear-tips` | Off, Highlights |

`Aetherform.GetAppearanceCapabilities.V1() -> string` returns JSON describing
native support and readiness. Without it, Aetherloom sends only legacy/body/nail
keys to wardrobe V1; unsupported native choices remain saved unchanged. Existing
explicit linked Aetherstripe/Aethertuft choices remain editable. They are not
silently converted into different artwork.

`Aetherform.GetAppearanceGlobals.V1() -> string` returns JSON with an opaque
Revision, Tails, Ears, ReplacementEars and Status.
`Aetherform.ApplyAppearanceGlobals.V1(string expectedRevision, string valuesJson)
-> string` returns an empty string on success or an error. Values are a string
dictionary containing Tails, Ears and ReplacementEars (`true`/`false`). Global
scopes are deliberately rejected in the preset contract, and per-preset ear tips
are rejected in the global contract.

## Preview isolation and compatibility

Native-aware previews use Aetherform's owned, journalled temporary collection.
The snapshot resolves the player's underlying assigned collection with only
Aetherform's own native appearance redirects suspended, restoring them in a
finally block without redrawing the real character. Selected overlays and ear
tips are then composed with the preview's resolved body, refits and existing
mods. Game file swaps are resolved as game resources, not filesystem paths.
An explicitly disabled overlay masks an inherited native overlay.

Live native choices use Aetherform's Self collection layer rather than writing
them into shared persistent collection settings. Release clears the live choices
and the appearance service restores its normal scope/preset result. Preview
release, replacement, expiry and unload use the existing exact-ID collection
journal. Browsing never applies global scope settings or edits imported mods.

The old Aetherform global HighlightTips property remains a fallback for saved
presets lacking the new nullable preset choice; an explicit Off overrides it.

## Current limits

- Clan-mark artwork is included. Tattoo infrastructure supports independent
  layers, but no tattoo artwork has been supplied, so no placeholder is exposed.
- Vanilla-ear tufts and vanilla highlight tips remain unavailable. Replacement
  ear earring fitting is also unfinished.
- The standalone Aetherstripe shared shader can conflict with native shader
  marks. Aetherform reports that conflict; previewing does not disable the mod.
- Native rendering, scopes and cleanup still require in-game QA. Automated
  checks cover contracts, preset persistence, scope separation, old-provider
  filtering, material/mask generation and the existing preview ownership journal.
