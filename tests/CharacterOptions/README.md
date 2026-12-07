# Appearance game-data regression

Run `dotnet run --project tests/CharacterOptions -c Release -- "<FFXIV game>/sqpack"`. Requires the installed client data and XIVLauncher dev Lumina references. This compiles the actual CharacterFields / CharacterStyles implementation with a small window/service adapter, reads all 16 tribes and both genders with valid/invalid face selections, and verifies invalid appearances return no choices. Missing customization menus are common and must not be read through a default Lumina subrow (which has no backing page).

December 5 crash: CharacterFields read a missing menu, then Footer failed to EndChild while unwinding. The resulting PopID/EndTable assertions escalated to a native crash in Aetherglass SplitInset. The companion native UI regression is Tests/WorkspaceScopes in AetherglassUI. The crash occurred before any PreviewActorLease creation was logged.

The full HairMakeType raw-column catalogue is also checked for every tribe/gender and for hairstyle 195, which is entry 102 of 103 for female Miqo'te in the installed data. The generated 100-entry menu omits it and must not be used to validate preset hair.
