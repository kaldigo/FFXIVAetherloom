# Appearance controls and collection preview review

The Character tab now uses CharaMakeType definitions and Lobby labels for the selected clan and gender, matching Glamourer's menu types. Byte 21 is therefore Tail Length, Ear Length, Ear Size or Muscle Tone as appropriate. Unsupported sliders and tail/ear shapes are hidden. Clan selection lists the two clans of the chosen race.

Numeric facial options use unlabeled dot positions mapped to actual menu IDs, rather than numbered selects. Height, bust and tail/ear length remain percentage sliders. Facial features and legacy tattoos are native face-specific thumbnails with independent bit masks. Hair, face paint and actual icon-based choices keep their existing pickers. Highlights, small iris, lip colour and mirrored paint use checkboxes. Partial presets read all unchanged customization fields from the effective editor appearance.

![Character controls at 1180 x 730, 16px](appearance-controls-review/appearance-character.png)

![Feature thumbnails and tail length at 16px](appearance-controls-review/appearance-features.png)

![Same viewport at user-selected 24px font](appearance-controls-review/appearance-features-24.png)

These use the actual layout and native customization thumbnails. The desktop fixture character is reference artwork: it does not establish native Penumbra rendering behavior.

Validation: game-menu inspection of Hyur, Miqo'te, Hrothgar and Viera for both genders; actual ImGui clicks on the final eyebrow dot and an independent facial feature; existing library, import, ownership, application, assignment, folder and plate checks. Normal body text remains at the inherited 16px or 24px scale.

Preview resource configuration no longer silently succeeds when the Aetherform IPC is missing. It renews every 1.5 seconds, verifies actor 447 and logs changes in setup status. Aetherform testing .61 copies effective enabled/inherited/temporary settings from actor 0's actual Penumbra collection, uses its current body choices and isolates compatible refits and appearance overrides. Exact temporary IDs are journalled until deletion succeeds, with inactive lease expiration and startup cleanup. No persistent Penumbra assignment is created. The paired release still needs in-game verification of modded bodies, source collection identity and cleanup after closing/zoning/portrait handoff.

## FC emblem configuration

The expanded gear browser includes an FC emblem toggle only when Item.IsCrestWorthy and the selected native slot support it (head, body, off-hand shield). The option is stored as Glamourer's native Crest/ApplyCrest equipment fields, never as an Aetherform refit setting. Pending edits preview before commit; unsupported items have no toggle. Ownership restrictions and disabled equipment slots continue to apply. Assignment restoration tracks the crest separately and reads actual game crest flags from DrawData.

The native preview copies FreeCompanyCrestData and sets CharaView.FreeCompanyCrestBitfield. It deliberately does not use the obsolete CharaViewModelData field, which now aliases VieraEarsHidden.

![Supported FC emblem option](appearance-controls-review/browser-crest.png)

Checks cover native bit isolation, supported/disabled/ownership-skipped payloads, independent restoration, filtering the native option out of refit data, and actual UI toggle interaction and unsupported-item omission. Native logo rendering remains an in-game check.
