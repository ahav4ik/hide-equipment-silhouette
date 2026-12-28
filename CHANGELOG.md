# Changelog

## 2.0.0

- Ported the client plugin to SPT 5.0.1, EFT build 48982, BepInEx 6 and IL2CPP.
- Kept the seven live F12 switches, default behavior, plugin GUID, configuration keys and DLL location.
- Read the current inventory controller to distinguish raid and lobby views when the game reuses the screen.
- Added log messages for the first matching background seen in each screen group.


## 1.0.0

- Initial release for SPT 4.1.6 / EFT build 40743.
- Hides the large soldier background behind equipment slots.
- Seven independent F12 checkboxes for raid inventory, character inventory, equipment presets, player inspection, the hideout mannequin, insurance and other screens.
- Changes apply live, including on an already open screen.
- Unchecking an option restores the original background.

Fika compatibility and an actual raid have not been visually verified.

