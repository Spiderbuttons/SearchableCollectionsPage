using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using SearchableCollectionsPage.Helpers;
using StardewValley.Menus;

namespace SearchableCollectionsPage
{
    internal sealed class ModEntry : Mod
    {
        internal static IModHelper ModHelper { get; set; } = null!;
        internal static IMonitor ModMonitor { get; set; } = null!;
        internal static Harmony Harmony { get; set; } = null!;

        public override void Entry(IModHelper helper)
        {
            ModHelper = helper;
            ModMonitor = Monitor;
            Harmony = new Harmony(ModManifest.UniqueID);

            Harmony.PatchAll();

            Helper.Events.Display.MenuChanged += OnMenuChange;
            Helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        }
        
        private void OnMenuChange(object sender, MenuChangedEventArgs e)
        {
            if (e.NewMenu is not GameMenu menu)
                return;
            int collectionsTabIndex = 0;
            for (int i = 0; i < menu.pages.Count; i++)
            {
                if (menu.pages[i] is not CollectionsPage)
                    continue;
                collectionsTabIndex = i;
                break;
            }
            Log.Trace($"Found CollectionsPage at index {collectionsTabIndex}");
            CollectionsPage page = (CollectionsPage)menu.pages[collectionsTabIndex];
            try
            {
                CollectionsPatch.GrabCollections(page.collections, page.xPositionOnScreen, page.yPositionOnScreen, page.height);
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to grab CollectionsPage: {ex.Message}");
            }
        }

        private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;
            else if (e.Button == SButton.F3)
            {
                Log.Debug("Reloading collections");
                Harmony.UnpatchAll(ModManifest.UniqueID);
                Harmony.PatchAll();
            }
        }
    }
}