using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace ShiftCraftFix;

// The crafting grid members the patches need that the game keeps internal or private
internal static class GridAccess
{
    private static readonly FieldInfo OutputSlotField = AccessTools.Field(typeof(InventoryCraftingGrid), "outputSlot");
    private static readonly FieldInfo GridSizeSqField = AccessTools.Field(typeof(InventoryCraftingGrid), "GridSizeSq");
    private static readonly MethodInfo ConsumeIngredientsMethod = AccessTools.Method(typeof(InventoryCraftingGrid), "ConsumeIngredients");

    public static ItemSlot OutputSlot(InventoryCraftingGrid grid)
    {
        return (ItemSlot)OutputSlotField.GetValue(grid)!;
    }

    public static int GridSizeSquared(InventoryCraftingGrid grid)
    {
        return (int)GridSizeSqField.GetValue(grid)!;
    }

    // Uses up the ingredients of the matching recipe; craftedSlot must hold the crafted stack, or nothing is used up.
    public static void ConsumeIngredients(InventoryCraftingGrid grid, ItemSlot craftedSlot)
    {
        ConsumeIngredientsMethod.Invoke(grid, new object[] { craftedSlot });
    }
}
