# Hide Equipment Silhouette

Hide the large soldier background behind your equipment slots. Seven independent F12 switches let you keep it on some screens and hide it on others. Your items, equipment slots, health overlays and small raid HUD stay visible.

| SPT | Download | EFT build |
| --- | --- | --- |
| 5.0.1 | [Hide Equipment Silhouette 2.0.0](https://github.com/ahav4ik/hide-equipment-silhouette/releases/tag/v2.0.0) | 48982 |
| 4.1.6 | [Hide Equipment Silhouette 1.0.0](https://github.com/ahav4ik/hide-equipment-silhouette/releases/tag/v1.0.0) | 40743 |

## Install on SPT 5.0.1

1. Close the game. Download **HideEquipmentSilhouette-2.0.0.zip** from the release assets.
2. Extract it into the SPT folder containing `EscapeFromTarkov.exe`. Replace `BepInEx/plugins/Codex.HideEquipmentSilhouette.dll` if prompted. Keep one copy.
3. Start the game and open **F12 → Hide Equipment Silhouette → Видимость**. If you changed the Configuration Manager shortcut, use your assigned key.

All seven switches hide the background by default. Uncheck a switch to restore it. Changes apply on the next UI frame. Existing settings use the same keys in `BepInEx/config/local.codex.spt.hideequipmentsilhouette.cfg`.

| Switch | Screen |
| --- | --- |
| Скрыть в рейде | Raid inventory and in-raid transfer |
| Скрыть в меню персонажа | Character inventory outside raids |
| Скрыть в пресетах экипировки | Equipment presets |
| Скрыть при осмотре игроков | Player equipment inspection |
| Скрыть на манекене в убежище | Hideout mannequin |
| Скрыть на экране страховки | Insurance |
| Скрыть на остальных экранах | Scav transfer, side selection, post-raid treatment and other uses of the same sprite |

## How it works

The plugin skips drawing the mesh of UI images displaying the `character_pmc` sprite. It checks the current inventory controller so the same screen can use different visibility settings in the lobby and in a raid. It leaves game assets on disk untouched. No server mod is required.

## Compatibility and testing

Version 2.0.0 targets SPT 5.0.1 and EFT build 48982. The author tested the plugin in game. Client logs confirmed detection of the inventory, insurance and raid backgrounds. A separate simulation covered all seven switches across 14 scene paths. Fika and other client builds remain unverified.

An IL2CPP warning about `ChartAndGraph.Axis.CanvasAxisGenerator` concerns the chart renderer. The equipment backgrounds in this build use the standard Unity UI Image component.

## Removal

Close the game and remove `BepInEx/plugins/Codex.HideEquipmentSilhouette.dll`. To reset the switches, remove `BepInEx/config/local.codex.spt.hideequipmentsilhouette.cfg`. You can also remove the documentation folder at `BepInEx/plugins/HideEquipmentSilhouette`.

## Build from source

Use Windows, the .NET 10 SDK and an SPT 5.0.1 installation that has been started at least once to generate the IL2CPP interop assemblies. From the repository root, run the following in PowerShell.

```powershell
.\build.ps1 -GamePath 'D:\Games\SPT'
.\package.ps1
```

The DLL is written to `bin/Release/net10.0` and the installable ZIP to `artifacts/release`.

Created by ahav4ik with OpenAI Codex assistance, including substantial AI code generation. MIT license.
