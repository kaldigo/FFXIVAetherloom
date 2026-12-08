Audit Aetherloom file writes and publish wardrobe edits, assignments, ownership snapshots and migration backups through the common atomic writer. Reuse unchanged files, use unique staging names, retry brief Windows sharing/rename races, preserve existing backups and previous contents on failure, and include failing paths in diagnostics. Add Windows concurrency/lock/cancellation tests, actual wardrobe/ownership persistence checks and an executable direct-write audit. Pair with Aetherform testing 0.4.0.94 for the companion storage audit. Stable is unchanged.

Select multiple named Penumbra collections independently for better tails and replacement ears in Settings → Appearance. Off clears a selection; collection IDs preserve choices through renames. Pair with Aetherform testing 0.4.0.80, which removes temporary live collection swapping for compatibility with unmodified Proteus and prevents unchanged managed-output rewrites from driving redraw loops. Includes the testing 0.1.0.86 handoff and empty-gear fixes. Native visual acceptance remains pending.

Restore the applied appearance after Aetherform updates or Penumbra reloads, retry while resources load, and refresh live overrides when Aetherform body or Customise+ settings change. Empty gear selections now show no gear configuration controls and never request body/appearance options. Pair with Aetherform testing 0.4.0.79 for corrected overlay priorities and generation retries. Native visual acceptance remains pending.

Add the Overlays editor with searchable design/artist selection, independent custom ink colours, enable/disable, ordering and removal with remembered colours. Outfits inherit the whole base overlay list or supply their own, including an explicit empty list. Use the new Aetherform catalogue/order API and preserve disabled selected rows. Remove legacy standalone Aetherstripe/Aethertuft controls and settings forwarding from Aetherloom; native overlays/ears remain supported. Requires Aetherform 0.4.0.76 or newer. Includes the current appearance preview and wardrobe improvements previously available in testing. Native visual acceptance remains pending.

Add native Aetherform appearance integration: save marks/overlays and Off/Highlights ear tips per preset. Add global tail/ear scope and ear appearance settings with Apply/Discard. Isolate preview resources and retain saved legacy choices through capability detection. Requires Aetherform testing 0.4.0.72 for native controls. Tattoo artwork, vanilla-ear tufts/tips and replacement-ear earring fitting are not included. Native rendering requires in-game testing.

Correct appearance-preview hairstyle validation: read the full HairMakeType catalogue, including valid hairstyles beyond the generated 100-entry array. Valid saved hairstyle 195 no longer falls back to the starting appearance. Use the same full catalogue for pickers and race-change normalization. Keep live Apply and assignment behavior unchanged, strip gear from appearance preview projections and remove the hover fallback note.

Use a plain Draw/Sheathe Weapon preview action button without a persistent selected-state indicator.

Hide Seam Connectors and Yet Another Skeleton from appearance controls in both wardrobe modes. Keep stored/provider settings intact. Retain the design's crest visibility independently of native CharaView fields that are reset during loading, so preview FC emblems use the selected setting. Pair with Aetherform testing 0.4.0.65 for the preview body/Aetherstripe material priority fix and integration fallback handling.

Keep appearance previews independent of live Glamourer state: restore the selected design's creation buffers only for the owned preview actor, rebuild its resources after Apply and Reset while preserving the camera, and release live/preview contexts independently. Initialize the clone's FC crest data and map crest visibility to rendered head/body/shield slots. Applying a fallback appearance now preserves Assignments when no outfit base or appearance rule is supplying one. Add native buffer isolation, crest mapping and assignment-mode regression checks, plus rendered model diagnostics. Native appearance, Aetherstripe and crest visuals still require in-game confirmation.

Fix the opening crash in the appearance editor: never read absent Lumina character menus as real rows, guard missing race/gender rows and facial-feature indices, and bound icon-menu reads. Include Aetherglass exception-safe child/table scope cleanup so option-loading errors cannot corrupt the UI stack. Validated all 32 race/gender combinations with four face values against installed game data, plus native ImGui recovery after injected content and field failures.

Repair Penumbra preview collection binding by using a separately owned client character with the existing portrait render target. Ordinary previews inherit the player's assigned collection directly; only saved Aetherform overrides create temporary resource contexts. Bind before loading the model, verify the rendered model's collection in logs and release the exact owned actor and parent binding on close. Requires Aetherform testing 0.4.0.64 for preview-only overrides. Native rendering still needs in-game verification.

Add FC emblem on/off in the expanded gear configurator for crest-capable headgear, body gear and shields. Save the native crest flag with the design, preview it using the character's own crest data, apply it through Glamourer, and restore actual gear crest flags when assignments release a slot. Keep native emblem choices separate from Aetherform refit options.

Use game-defined appearance controls and race-specific labels, including tail/ear length, face-specific feature thumbnails, checkboxes and unlabeled discrete facial-shape choices. Keep the original tree assignment dot and show job pips without base classes. Repair preview resource retries and renew temporary Aetherform preview contexts; pair with Aetherform testing 0.4.0.61 for the character-assigned Penumbra collection, compatible existing refits, cleanup recovery and diagnostics. Preserve compact UI sizing, independent folder trees, assignments and plate copy. Native previews require in-game testing.

Expose the items used by favourite wardrobe designs through the dedicated favourites IPC endpoint for Steward.


## Favourite design item references

Expose the gear used by starred wardrobe designs to Steward so it can keep a smaller collection.

Add optional ownership allowances for marketable gear and gear from completed source duties. Both default off. Persist duty completion per character and map direct drops and loot-coffer contents without inferring token purchases or augmented variants. Keep physical missing-gear exports unchanged.
