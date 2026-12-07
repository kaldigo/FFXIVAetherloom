# Preview collection binding

Testing Aetherloom 0.1.0.75 and Aetherform 0.4.0.64 replace portrait-only collection assignment. Penumbra rejects assigning portrait actor 447 with error 255 because its special identifier has no assignable display name. Normal previews now use Penumbra.SetCutsceneParentIndex with parent 0 to inherit the character's actual effective collection. No mods or resolved resource snapshots are copied for this path.

The CharaView camera/image target remains 7. Its ClientObjectId references a genuine separately allocated ClientObjectManager battle character (first free client ID 0–39, resulting native object index 200–239). ObjectIndex is never spoofed. The owned character receives a unique PC name and home world so it can also receive an isolated temporary collection when previewing Aetherform overrides. The native UI-character initialization routine is signature verified before allocation; if unavailable the preview stops. This avoids guessing flag offsets after a game update.

Offline examination of the current game executable confirms GetCharacter and Render obtain the actor from ClientObjectId while selecting the image/camera with ClientObjectIndex. CreateBattleCharacter returns the requested client ID and stores index ID + 200. Its native portrait initialization flags are applied to the separately owned character as well. The routine signature has one match in the installed executable. These checks validate assumptions, not actual in-game rendering.

Only preview-only Aetherform changes clear the parent mapping and create a temporary snapshot/resource context. Aetherform validates the actor/name, reads the assigned collection back and journals created collection IDs for cleanup. Collection setup completes before rendering starts. Failures remain visible and are logged once per changed error instead of quietly drawing an unmodded character.

Close, zoning, party-portrait suspension and unload release resources before the character. Cleanup removes only the recorded actor pointer if it still owns the client slot. Parent cleanup also checks address and unique name. Logs report the expected effective collection and the collection attached to the finished draw object, allowing the next native test to verify their match.

## Native acceptance

- With a character-specific collection and recognisable body/gear mods, open a normal preview. Confirm the expected/rendered GUIDs match and mods appear.
- Change designs, weapons, race and camera; confirm the existing camera/frame retention behaviour.
- Preview body/refit overrides. Confirm a different temporary collection matches the model, the live player and assigned collection remain unchanged, and closing removes the temporary context.
- Close/reopen, zone, open party portraits, reload plugins; confirm the exact owned client character and temporary resources are released.
- If Penumbra is absent, ordinary vanilla preview remains available. Overrides require Penumbra.

## Appearance transitions (.77)

Glamourer uses Penumbra's cutscene parent to identify actors. Linking the preview to the player for collection lookup also exposes the preview model to the player's Glamourer state. Aetherloom now subscribes to the public `Penumbra.CreatingCharacterBase.V5` event through the legacy API dispatcher, which runs after the current Glamourer adapter and restores the prepared customization/equipment buffers for its exact owned actor. No buffers for other actors or nonhumanoid models are changed. The listener is unsubscribed before releasing that actor. Event order was checked against the current primary Penumbra/Glamourer sources; rendered-model logs verify the native result.

Successful live application and Reset increment the preview projection revision. This forces an actor/resource rebuild even when its selected appearance has the same model values, retaining the existing camera and previous image. Reset releases the live Aetherform context first; the preview context remains owned by the renderer until that rebuild captures its image and releases the old actor. This prevents Reset from removing resources underneath a model that is still displayed.

The clone receives its own DrawData crest data and flags, and rendered head/body/shield crest bits are projected from the selected design. Model diagnostics report target versus rendered race/body and crest texture availability.

Apply a preset while Assignments has only outfit rules: the mode must remain Assignments. A matching appearance rule or outfit-linked base still requires manual replacement. Reset continues to switch to Manual.
