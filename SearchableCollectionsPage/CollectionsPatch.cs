using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using Force.DeepCloner;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SearchableCollectionsPage.Helpers;
using StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;

namespace SearchableCollectionsPage;

[HarmonyPatch]
public static class CollectionsPatch
{
    public static Dictionary<int, List<List<ClickableTextureComponent>>> originalCollections;
    public static Dictionary<int, List<List<ClickableTextureComponent>>> filteredCollections;

    private static Dictionary<int, string> secretNotesData;

    private static TextBox filterBox;

    private static int baseX = 0;
    private static int baseY = 0;
    private static int height = 0;
    private static int width = 0;
    
    public static string filter = "";

    public static void GrabCollections(Dictionary<int, List<List<ClickableTextureComponent>>> colls, int x, int y,
        int h, int w)
    {
        baseX = x;
        baseY = y;
        height = h;
        width = w;
        originalCollections = colls;
        filteredCollections = colls.ShallowClone();

        filter = "";
        filterBox = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Game1.textColor)
        {
            Text = filter
        };

        secretNotesData = DataLoader.SecretNotes(Game1.content);
    }

    public static void RefreshFilter()
    {
        FilterCollections(filter);
    }

    public static void FilterCollections(string filterTerm)
    {
        Dictionary<int, List<List<ClickableTextureComponent>>> filtered =
            new Dictionary<int, List<List<ClickableTextureComponent>>>();
        int categoryWidth = 10;
        int[] widthUsed = new int[8];
        int bX = baseX + IClickableMenu.borderWidth + IClickableMenu.spaceToClearSideBorder;
        int bY = baseY + IClickableMenu.borderWidth + IClickableMenu.spaceToClearTopBorder - 16;

        foreach (var collection in originalCollections)
        {
            filtered.Add(collection.Key, new List<List<ClickableTextureComponent>>());
            filtered[collection.Key].Add(new List<ClickableTextureComponent>());
            widthUsed[collection.Key] = 0;
            foreach (var componentList in collection.Value)
            {
                foreach (var component in componentList)
                {
                    if (FilteredOut(component.name, collection.Key, filterTerm.Trim())) continue;
                    int xPos = bX + widthUsed[collection.Key] % categoryWidth * 68;
                    int yPos = bY + widthUsed[collection.Key] / categoryWidth * 68;
                    if (yPos > baseY + height - 128)
                    {
                        filtered[collection.Key].Add(new List<ClickableTextureComponent>());
                        widthUsed[collection.Key] = 0;
                        xPos = bX;
                        yPos = bY;
                    }

                    if (filtered[collection.Key].Count == 0)
                    {
                        filtered[collection.Key].Add(new List<ClickableTextureComponent>());
                    }

                    List<ClickableTextureComponent> list = filtered[collection.Key].Last();
                    filtered[collection.Key].Last().Add(component);
                    list.Last().setPosition(xPos, yPos);
                    list.Last().myID = list.Count;
                    list.Last().rightNeighborID = ((list.Count + 1) % categoryWidth == 0) ? -1 : list.Count + 1;
                    list.Last().leftNeighborID = (list.Count % categoryWidth == 0) ? -1 : list.Count - 1;
                    list.Last().downNeighborID = (yPos + 68 > baseY + height - 128) ? -7777 : list.Count + categoryWidth;
                    list.Last().upNeighborID = (list.Count < categoryWidth) ? 12346 : list.Count - categoryWidth;
                    list.Last().fullyImmutable = true;
                    widthUsed[collection.Key]++;
                }
            }
        }

        filteredCollections = filtered;
    }

    public static bool FilteredOut(string cName, int currentTab, string filterTerm)
    {
        if (string.IsNullOrWhiteSpace(filterTerm)) return false;
        // return !cName.ToLower().Contains(filterTerm.ToLower());
        if (currentTab == 7)
        {
            return !cName.Substring(cName.IndexOf(' ', cName.IndexOf(' ') + 1) + 1).ToLower()
                .Contains(filterTerm.ToLower());
        }

        string[] nameSplit = ArgUtility.SplitBySpace(cName);
        bool shouldShow = (nameSplit.Length > 1 && Convert.ToBoolean(nameSplit[1])) ||
                          (nameSplit.Length > 2 && Convert.ToBoolean(nameSplit[2]));
        return !shouldShow;
        return !ParseItem(nameSplit[0], currentTab).ToLower().Contains(filterTerm.ToLower()) && !shouldShow;
    }

    private static string ParseItem(string id, int currentTab)
    {
        string result = "";
        if (currentTab == 5)
        {
            if (id == "???") return "???";
            int index = int.Parse(id);
            string[] split = Game1.achievements[index].Split('^');
            result = result + split[0] + Environment.NewLine + Environment.NewLine + split[1];
        }
        else if (currentTab == 6)
        {
            int index = int.Parse(id);
            result = ((index >= GameLocation.JOURNAL_INDEX) ? (result + Game1.content.LoadString("Strings\\Locations:Journal_Name") + " #" + (index - GameLocation.JOURNAL_INDEX)) : (result + Game1.content.LoadString("Strings\\Locations:Secret_Note_Name") + " #" + index));
            string letter_text = Game1.parseText(Utility.ParseGiftReveals(secretNotesData[index]).TrimStart(' ', '^').Replace("^", Environment.NewLine)
                .Replace("@", Game1.player.name), Game1.smallFont, 512);
            string[] split2 = letter_text.Split(Environment.NewLine);
            int max_lines = 15;
            if (split2.Length > max_lines)
            {
                string[] new_split = new string[max_lines];
                for (int i = 0; i < max_lines; i++)
                {
                    new_split[i] = split2[i];
                }
                letter_text = string.Join(Environment.NewLine, new_split).Trim();
            }
            result = result + Environment.NewLine + letter_text;
        }
        else
        {
            ParsedItemData data = ItemRegistry.GetDataOrErrorItem(id);
            result += data.DisplayName + Environment.NewLine + data.InternalName;
        }

        var modID = Utils.TryGetModFromString(id);
        if (modID != null)
        {
            result += Environment.NewLine + modID.Manifest.UniqueID;
        }
        return result;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.update))]
    static void update_Postfix(CollectionsPage __instance)
    {
        filterBox.X = __instance.xPositionOnScreen + __instance.width / 4;
        filterBox.Y = __instance.yPositionOnScreen + __instance.height - 80;
        filterBox.Width = __instance.width / 2;
        if (filterBox.Text != filter)
        {
            filter = filterBox.Text;
            RefreshFilter();
        }
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.receiveLeftClick))]
    static void receiveLeftClick_Postfix()
    {
        filterBox.Update();
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.receiveRightClick))]
    static void receiveRightClick_Postfix()
    {
        Point mousePoint = new Point(Game1.getMouseX(), Game1.getMouseY());
        if (new Rectangle(filterBox.X, filterBox.Y, filterBox.Width, filterBox.Height).Contains(mousePoint))
        {
            if (filterBox.Text == "") return;
            filterBox.Text = "";
            Game1.playSound("shwip");
        }
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.receiveKeyPress))]
    static bool receiveKeyPress_Postfix(CollectionsPage __instance, Keys key)
    {
        if (key == Keys.Escape)
        {
            filterBox.Selected = false;
            return true;
        }

        if (filterBox.Selected)
        {
            Game1.playSound("cowboy_monsterhit");
            return false;
        }

        return true;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.readyToClose))]
    static void readyToClose_Postfix(ref bool __result)
    {
        __result = !filterBox.Selected;
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.performHoverAction))]
    static void performHoverAction_Postfix(int x, int y)
    {
        filterBox.Hover(x, y);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.draw))]
    static void draw_Prefix(CollectionsPage __instance, SpriteBatch b)
    {
        filterBox.Draw(b);
        while (filteredCollections[__instance.currentTab].Count <= __instance.currentPage)
        {
            __instance.currentPage--;
        }
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.draw))]
    static IEnumerable<CodeInstruction> draw_Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
    {
        var code = instructions.ToList();
        try
        {
            var matcher = new CodeMatcher(code, il);
            // matcher.MatchEndForward(
            //     new CodeMatch(OpCodes.Ldc_R4, 0.88f),
            //     new CodeMatch(OpCodes.Callvirt),
            //     new CodeMatch(OpCodes.Ldloca_S)
            // ).ThrowIfNotMatch("Could not find proper entry point for label patch.");
            //
            // var continueLoop = il.DefineLabel();
            // matcher.AddLabels(new[] { continueLoop });
            //
            // matcher.Start();
            //
            // matcher.MatchEndForward(
            //     new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(ClickableComponent), nameof(ClickableComponent.name))),
            //     new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(ArgUtility), nameof(ArgUtility.SplitBySpace), new Type[]{typeof(string)})),
            //     new CodeMatch(OpCodes.Stloc_S)
            // ).ThrowIfNotMatch("Could not find first entry point.");

            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldfld,
                    AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            ).ThrowIfNotMatch("Could not find an entry point in draw transpiler.");

            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld,
                AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
            matcher.Advance(-1);
            matcher.RemoveInstruction();

            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldfld,
                    AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            );

            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld,
                AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
            matcher.Advance(-1);
            matcher.RemoveInstruction();

            // Log.ILCode(matcher.InstructionEnumeration());

            //
            // matcher.Insert(
            //     new CodeInstruction(componentLoc),
            //     new CodeInstruction(OpCodes.Ldarg_0),
            //     new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.currentTab))),
            //     new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CollectionsPatch), nameof(CheckName))),
            //     new CodeInstruction(OpCodes.Brfalse, continueLoop)
            // );

            return matcher.InstructionEnumeration();
        }
        catch (Exception ex)
        {
            Log.Error("Error in SearchableCollectionsPage.CollectionsPatch.draw_Transpiler: \n" + ex);
            return code;
        }
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(CollectionsPage), nameof(CollectionsPage.performHoverAction))]
    static IEnumerable<CodeInstruction> performHoverAction_Transpiler(IEnumerable<CodeInstruction> instructions,
        ILGenerator il)
    {
        var code = instructions.ToList();
        try
        {
            var matcher = new CodeMatcher(code, il);

            matcher.MatchEndForward(
                new CodeMatch(OpCodes.Ldfld,
                    AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            ).ThrowIfNotMatch("Could not find an entry point in performHoverAction.");

            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld,
                AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
            matcher.Advance(-1);
            matcher.RemoveInstruction();

            return matcher.InstructionEnumeration();
        }
        catch (Exception ex)
        {
            Log.Error("Error in SearchableCollectionsPage.CollectionsPatch.performHoverAction_Transpiler: \n" + ex);
            return code;
        }
    }
}