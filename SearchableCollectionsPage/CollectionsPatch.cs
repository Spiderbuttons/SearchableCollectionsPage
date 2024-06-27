using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using SearchableCollectionsPage.Helpers;
using StardewValley;
using StardewValley.Menus;

namespace SearchableCollectionsPage;

[HarmonyPatch]
public static class CollectionsPatch
{
    public static Dictionary<int, List<List<ClickableTextureComponent>>> originalCollections;
    public static Dictionary<int, List<List<ClickableTextureComponent>>> filteredCollections;
    
    private static int baseX = 0;
    private static int baseY = 0;
    private static int height = 0;
    
    public static void GrabCollections(Dictionary<int, List<List<ClickableTextureComponent>>> colls, int x, int y, int h)
    {
        baseX = x;
        baseY = y;
        height = h;
        originalCollections = colls;
        filteredCollections = colls;
        FilterCollections("Beaz");
    }

    public static void FilterCollections(string filterTerm)
    {
        Dictionary<int, List<List<ClickableTextureComponent>>> filtered = new Dictionary<int, List<List<ClickableTextureComponent>>>();
        int categoryWidth = 10;
        int[] widthUsed = new int[8];
        int bX = baseX + IClickableMenu.borderWidth + IClickableMenu.spaceToClearSideBorder;
        int bY = baseY + IClickableMenu.borderWidth + IClickableMenu.spaceToClearTopBorder - 16;
        
        foreach (var collection in originalCollections)
        {
            // make a matching empty collection in our filtered list
            filtered.Add(collection.Key, new List<List<ClickableTextureComponent>>());
            filtered[collection.Key].Add(new List<ClickableTextureComponent>());
            widthUsed[collection.Key] = 0;
            foreach (var componentList in collection.Value)
            {
                foreach (var component in componentList)
                {
                    if (FilteredOut(component.name, collection.Key, filterTerm)) continue;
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
                    // var com = new ClickableTextureComponent()
                    filtered[collection.Key].Last().Add(component);
                    // list.Last().bounds = new(xPos, yPos, 64, 64);
                    list.Last().setPosition(xPos, yPos);
                    list.Last().myID = list.Count;
                    list.Last().rightNeighborID = ((list.Count + 1) % categoryWidth == 0) ? -1 : list.Count + 1;
                    list.Last().leftNeighborID = (list.Count % categoryWidth == 0) ? -1 : list.Count - 1;
                    list.Last().downNeighborID = (yPos + 68 > baseY - 128) ? -7777 : list.Count + categoryWidth;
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
        if (filterTerm == "") return false;
        return !cName.ToLower().Contains(filterTerm.ToLower());
        if (currentTab == 7)
        {
            return cName.Substring(cName.IndexOf(' ', cName.IndexOf(' ') + 1) + 1).ToLower().Contains(filterTerm.ToLower());
        }
        else
        {
            return ParseItem(ArgUtility.SplitBySpace(cName)[0], currentTab).ToLower().Contains(filterTerm.ToLower());
        }
        
        return true;
    }

    private static string ParseItem(string id, int currentTab)
    {
        return "wawa";
    }
    
    private static string ParseAchievements(string id)
    {
        int index = int.Parse(id);
        string[] split = Game1.achievements[index].Split('^');
        string desc = split[0] + Environment.NewLine + Environment.NewLine;
        desc += split[1];
        return desc;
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
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            ).ThrowIfNotMatch("Could not find an entry point in draw transpiler.");
            
            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
            matcher.Advance(-1);
            matcher.RemoveInstruction();

            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldfld,
                    AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            );
            
            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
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
    static IEnumerable<CodeInstruction> performHoverAction_Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
    {
        var code = instructions.ToList();
        try
        {
            var matcher = new CodeMatcher(code, il);
            
            matcher.MatchEndForward(
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(CollectionsPage), nameof(CollectionsPage.collections)))
            ).ThrowIfNotMatch("Could not find an entry point in performHoverAction.");
            
            matcher.SetInstruction(new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(CollectionsPatch), nameof(filteredCollections))));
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