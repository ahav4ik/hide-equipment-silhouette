# Hide Equipment Silhouette 1.0.0

Hides the large soldier-with-rifle background behind equipment slots. Seven independent F12 checkboxes control raid inventory, character inventory outside raids, equipment presets, player inspection, the hideout mannequin, insurance, and other screens. All seven default to hiding the background.

Changes apply on the next UI frame, including on an already open screen. Unchecking an option restores the original background. Reusing the same inventory screen between lobby and raid updates its visibility automatically.

Only the sprite named `character_pmc` is affected. Item icons, slots, health overlays and the small raid health HUD remain intact. No textures, asset bundles or game files are patched on disk. This plugin works independently of Clean Health Condition and its Extras addon.

## Installation

1. Close Escape from Tarkov.
2. Extract `HideEquipmentSilhouette-1.0.0.zip` into the SPT folder containing `EscapeFromTarkov.exe`.
3. Start the game and open **F12 → Hide Equipment Silhouette → Видимость**.

The DLL belongs at `BepInEx/plugins/Codex.HideEquipmentSilhouette.dll`. Initial installation requires starting the game to load the DLL. Subsequent checkbox changes require no game or raid restart.

Configuration is generated at `BepInEx/config/local.codex.spt.hideequipmentsilhouette.cfg`.

## Settings

| Checkbox | Affected screens |
| --- | --- |
| Скрыть в рейде | Raid inventory and in-raid item transfer |
| Скрыть в меню персонажа | Character inventory outside raids |
| Скрыть в пресетах экипировки | Equipment preset editor |
| Скрыть при осмотре игроков | Other players' equipment window |
| Скрыть на манекене в убежище | Hideout mannequin equipment |
| Скрыть на экране страховки | Insurance equipment selection |
| Скрыть на остальных экранах | Scav loot transfer, side selection, post-raid treatment and other uses of this same background |

## Compatibility and validation

Built for the installed SPT 4.1.6 / EFT build 40743. The Harmony patch, inherited inventory-controller field and controller types were checked against that installation's assemblies under its Mono runtime (34 assertions). The production source also passed 42 UI simulation assertions covering independent switches, live hiding/restoration, new/inactive UI, menu/raid transitions, sprite overrides, worker-thread setting changes and unload restoration.

An actual raid has not been visually tested. Other EFT/SPT builds and a live Fika session have not been verified.

## Removal

Close the game and remove `BepInEx/plugins/Codex.HideEquipmentSilhouette.dll`. The original background returns on the next start. Removing the optional configuration file resets saved checkbox choices.

## Build

Run `build.ps1 -GamePath <SPT folder>` in Windows PowerShell. It uses the installed game's Unity and BepInEx assemblies and the .NET Framework C# compiler.

Created by ahav4ik with Codex assistance. MIT license. The package contains no extracted EFT artwork.
