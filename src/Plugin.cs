using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using EFT.UI;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;

namespace Codex.Spt.HideEquipmentSilhouette
{
    [BepInPlugin(Id, "Hide Equipment Silhouette", "2.0.0")]
    [BepInProcess("EscapeFromTarkov.exe")]
    [BepInDependency("com.sptushonka.core", ">=5.0.0 <5.1.0")]
    public sealed class Plugin : BasePlugin
    {
        internal const string Id = "local.codex.spt.hideequipmentsilhouette";
        internal enum Screen { Raid, Inventory, Presets, Inspection, Mannequin, Insurance, Other }

        private static Plugin current;
        private readonly ConfigEntry<bool>[] options = new ConfigEntry<bool>[7];
        private readonly List<Background> backgrounds = new();
        private readonly HashSet<Screen> seen = new();
        private BackgroundPatch patch;
        private VisibilityPump pump;
        private bool loggedError;

        public override void Load()
        {
            Configure();
            try
            {
                pump = AddComponent<VisibilityPump>();
                patch = new BackgroundPatch();
                patch.Enable();
                if (!patch.IsActive) throw new InvalidOperationException("Image patch was not activated.");
                current = this;
                // Normally the UI scenes load later. Refresh any already drawn backgrounds once.
                try
                {
                    foreach (Image image in UnityEngine.Object.FindObjectsByType<Image>())
                        if (IsBackground(image)) image.SetVerticesDirty();
                }
                catch (Exception e) { Report(e); }
                Log.LogInfo("Hide Equipment Silhouette 2.0.0 ready. Seven live visibility switches registered.");
            }
            catch (Exception e)
            {
                Log.LogError("Could not start equipment background control. " + e);
                Unload();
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

        // Only suppress the geometry of the original sprite. Other graphics on
        // the same panel retain their own meshes, alpha, layout and input.
        private sealed class BackgroundPatch : ModulePatch
        {
            // In build 48982 the only inlined copy is in CanvasAxisGenerator (charts).
            // All 14 UI references use the ordinary UnityEngine.UI.Image implementation.
            protected override MethodBase GetTargetMethod() =>
                typeof(Image).GetMethod(nameof(Image.OnPopulateMesh), new[] { typeof(VertexHelper) });

            [PatchPrefix]
            private static bool Before(Image __instance, VertexHelper toFill)
            {
                var owner = current;
                if (owner == null) return true;
                try
                {
                    if (!IsBackground(__instance)) return true;
                    var item = owner.Track(__instance);
                    if (!item.Hidden) return true;
                    toFill.Clear();
                    return false;
                }
                catch (Exception e)
                {
                    owner.Report(e);
                    return true;
                }
            }
        }

        private void Report(Exception e)
        {
            if (loggedError) return;
            loggedError = true;
            Log.LogWarning("Background control could not update an image. " + e);
        }

        private static bool IsBackground(Image image)
        {
            if (image == null) return false;
            var sprite = image.activeSprite;
            return sprite != null && string.Equals(sprite.name, "character_pmc", StringComparison.Ordinal);
        }

        private sealed class Background
        {
            internal Image Image;
            internal Screen Kind;
            internal InventoryScreen Inventory;
            internal bool Hidden;
            internal Screen Context()
            {
                // The lobby and raid use the same screen object. Query its live
                // native controller, not the managed wrapper's declared type.
                if (Kind == Screen.Inventory && Inventory != null &&
                    Inventory.ScreenController?.TryCast<InventoryScreen.RaidInventoryScreenController>() != null)
                    return Screen.Raid;
                return Kind;
            }

            internal void Resolve()
            {
                Kind = Screen.Other;
                Inventory = null;
                for (Transform node = Image.transform; node != null; node = node.parent)
                {
                    var kind = ClassifyAncestor(node.name);
                    if (!kind.HasValue) continue;
                    Kind = kind.Value;
                    if (Kind == Screen.Inventory) Inventory = node.GetComponent<InventoryScreen>();
                    break;
                }
            }
        }

        private bool ShouldHide(Background item)
        {
            var screen = item.Context();
            bool hidden = options[(int)screen].Value;
            if (seen.Add(screen)) Log.LogInfo($"Found character_pmc in {screen}. Hide = {hidden}.");
            return hidden;
        }

        private Background Track(Image image)
        {
            Background item = null;
            foreach (var known in backgrounds)
                if (known.Image == image) { item = known; break; }
            if (item == null)
            {
                item = new Background { Image = image };
                backgrounds.Add(item);
            }
            item.Resolve();
            item.Hidden = ShouldHide(item);
            return item;
        }

        // UI changes and native controller reads always happen on Unity's main
        // thread. There is no global search for Image objects every frame.
        internal static void Tick()
        {
            var owner = current;
            if (owner == null) return;
            var images = owner.backgrounds;
            for (int i = images.Count - 1; i >= 0; i--)
            {
                var item = images[i];
                try
                {
                    if (item.Image == null) { images.RemoveAt(i); continue; }
                    if (!item.Image.isActiveAndEnabled) continue;
                    if (!IsBackground(item.Image))
                    {
                        images.RemoveAt(i);
                        if (item.Hidden) item.Image.SetVerticesDirty();
                        continue;
                    }
                    bool hide = owner.ShouldHide(item);
                    if (hide == item.Hidden) continue;
                    item.Hidden = hide;
                    item.Image.SetVerticesDirty();
                }
                catch (Exception e) { owner.Report(e); }
            }
        }

        public override bool Unload()
        {
            if (current == this) current = null;
            if (patch != null && patch.IsActive) patch.Disable();
            patch = null;
            if (pump != null) UnityEngine.Object.Destroy(pump);
            pump = null;
            foreach (var item in backgrounds)
                if (item.Hidden && item.Image != null) item.Image.SetVerticesDirty();
            backgrounds.Clear();
            return true;
        }
    }

    public sealed class VisibilityPump : MonoBehaviour
    {
        public VisibilityPump(IntPtr pointer) : base(pointer) { }
        public void LateUpdate() => Plugin.Tick();
    }
}
