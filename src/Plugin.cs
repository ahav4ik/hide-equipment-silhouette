using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

[assembly: AssemblyVersion("1.0.0.0")]

namespace Codex.Spt.HideEquipmentSilhouette
{
    [BepInPlugin(Id, "Hide Equipment Silhouette", "1.0.0")]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "local.codex.spt.hideequipmentsilhouette";
        internal enum Screen { Raid, Inventory, Presets, Inspection, Mannequin, Insurance, Other }

        private static Plugin instance;
        private readonly List<TrackedImage> images = new List<TrackedImage>();
        private readonly ConfigEntry<bool>[] options = new ConfigEntry<bool>[7];
        private Harmony harmony;
        private int refreshRequested;
        private FieldInfo controllerField;
        private Type inventoryScreenType;

        private sealed class TrackedImage
        {
            internal Image Image;
            internal bool Hidden;
        }

        private void Awake()
        {
            Configure();
            inventoryScreenType = AccessTools.TypeByName("EFT.UI.InventoryScreen");
            if (inventoryScreenType == null)
            {
                Logger.LogError("InventoryScreen was not found; silhouette hiding was not enabled.");
                return;
            }
            controllerField = AccessTools.Field(inventoryScreenType, "ScreenController");
            if (controllerField == null)
            {
                Logger.LogError("Inventory screen controller was not found; silhouette hiding was not enabled.");
                return;
            }
            instance = this;
            harmony = new Harmony(Id);
            try
            {
                InstallPatches(harmony);
                Config.SettingChanged += SettingChanged;
                RefreshImages();
                Logger.LogInfo("Equipment silhouette visibility is available in F12. All seven switches apply live.");
            }
            catch (Exception error)
            {
                instance = null;
                harmony.UnpatchSelf();
                Logger.LogError("Could not enable silhouette hiding: " + error);
            }
        }

        private void Configure()
        {
            string[] names = {
                "Скрыть в рейде", "Скрыть в меню персонажа", "Скрыть в пресетах экипировки",
                "Скрыть при осмотре игроков", "Скрыть на манекене в убежище",
                "Скрыть на экране страховки", "Скрыть на остальных экранах"
            };
            string[] descriptions = {
                "Убирает большой фон с бойцом в инвентаре рейда и при передаче предметов в рейде.",
                "Убирает большой фон с бойцом в инвентаре персонажа вне рейда.",
                "Убирает фон с бойцом в редакторе пресетов экипировки.",
                "Убирает фон с бойцом в окне просмотра экипировки другого игрока.",
                "Убирает фон с бойцом на экране экипировки манекена в убежище.",
                "Убирает фон с бойцом на экране выбора страховки.",
                "Убирает эту же фоновую картинку на остальных экранах: перенос добычи Дикого, выбор стороны, лечение после рейда и другие места."
            };
            for (int i = 0; i < options.Length; i++)
                options[i] = Config.Bind("Видимость", names[i], true,
                    descriptions[i] + " Переключается сразу. Снимите галочку, чтобы вернуть фон. Индикаторы здоровья, слоты и предметы не изменяются.");
        }

        internal static void InstallPatches(Harmony patcher)
        {
            MethodInfo target = AccessTools.DeclaredMethod(typeof(Image), "OnPopulateMesh", new[] { typeof(VertexHelper) });
            if (target == null) throw new MissingMethodException(typeof(Image).FullName, "OnPopulateMesh(VertexHelper)");
            patcher.Patch(target, prefix: new HarmonyMethod(typeof(Plugin), "BeforePopulateMesh"));
        }

        private static bool BeforePopulateMesh(Image __instance, VertexHelper __0)
        {
            Plugin owner = instance;
            if (owner == null || !IsTarget(__instance)) return true;
            bool hidden = owner.ShouldHide(__instance);
            owner.Track(__instance, hidden);
            if (!hidden) return true;
            __0.Clear();
            return false;
        }

        internal static bool IsTargetName(string name)
        {
            return string.Equals(name, "character_pmc", StringComparison.Ordinal);
        }

        private static bool IsTarget(Image image)
        {
            if (image == null) return false;
            Sprite sprite = image.overrideSprite;
            return sprite != null && IsTargetName(sprite.name);
        }

        internal static Screen? ClassifyAncestor(string name)
        {
            if (name == null) return null;
            if (name.EndsWith("(Clone)", StringComparison.Ordinal))
                name = name.Substring(0, name.Length - 7).TrimEnd();
            switch (name)
            {
                case "InventoryScreen": return Screen.Inventory;
                case "TransferItemsInRaidScreen": return Screen.Raid;
                case "EquipmentBuildsScreen": return Screen.Presets;
                case "PlayerEquipmentWindow": return Screen.Inspection;
                case "HideoutMannequinEquipmentScreen": return Screen.Mannequin;
                case "Matchmaker Insurance": return Screen.Insurance;
                case "Scavenger Inventory Screen":
                case "MatchMaker Side Selection Screen":
                case "Session Result Health Treatment": return Screen.Other;
                default: return null;
            }
        }

        internal static bool IsRaidController(Type type)
        {
            for (; type != null; type = type.BaseType)
                if (type.FullName == "EFT.UI.InventoryScreen+RaidInventoryScreenController") return true;
            return false;
        }

        private Screen ResolveScreen(Image image)
        {
            for (Transform node = image.transform; node != null; node = node.parent)
            {
                Screen? screen = ClassifyAncestor(node.name);
                if (!screen.HasValue) continue;
                if (screen.Value != Screen.Inventory) return screen.Value;
                Component inventory = node.GetComponent(inventoryScreenType);
                if (inventory != null)
                {
                    object controller = controllerField.GetValue(inventory);
                    if (controller != null && IsRaidController(controller.GetType())) return Screen.Raid;
                }
                return Screen.Inventory;
            }
            return Screen.Other;
        }

        private bool ShouldHide(Image image)
        {
            return options[(int)ResolveScreen(image)].Value;
        }

        private void Track(Image image, bool hidden)
        {
            foreach (TrackedImage item in images)
                if (item.Image == image) { item.Hidden = hidden; return; }
            images.Add(new TrackedImage { Image = image, Hidden = hidden });
        }

        private void SettingChanged(object sender, SettingChangedEventArgs args)
        {
            // Unity calls are performed on the game thread in LateUpdate.
            Interlocked.Exchange(ref refreshRequested, 1);
        }

        private void RefreshImages()
        {
            foreach (Image image in Resources.FindObjectsOfTypeAll<Image>())
            {
                if (!IsTarget(image) || !image.gameObject.scene.IsValid()) continue;
                Track(image, ShouldHide(image));
                image.SetVerticesDirty();
            }
        }

        private void LateUpdate()
        {
            if (instance != this) return;
            if (Interlocked.Exchange(ref refreshRequested, 0) != 0) RefreshImages();
            // Only the small set of matching backgrounds is checked, never the whole UI per frame.
            // This also handles reuse of InventoryScreen between menu and raid controllers.
            for (int i = images.Count - 1; i >= 0; i--)
            {
                TrackedImage item = images[i];
                if (!IsTarget(item.Image)) { images.RemoveAt(i); continue; }
                if (!item.Image.isActiveAndEnabled) continue;
                bool hidden = ShouldHide(item.Image);
                if (hidden == item.Hidden) continue;
                item.Hidden = hidden;
                item.Image.SetVerticesDirty();
            }
        }

        private void OnDestroy()
        {
            Config.SettingChanged -= SettingChanged;
            if (instance != this) return;
            instance = null;
            if (harmony != null) harmony.UnpatchSelf();
            foreach (TrackedImage item in images)
                if (item.Image != null) item.Image.SetVerticesDirty();
            images.Clear();
        }
    }
}
