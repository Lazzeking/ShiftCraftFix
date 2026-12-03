using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.Common;

namespace ShiftCraftFix;

// Fixes two vanilla bugs in shift-click crafting, so it can go once the game fixes them. Both are still in 1.23.0-pre.2.
// It does what the proposed fix for the game's own code does (two small changes in ItemSlotCraftingOutput.TryPutInto and
// InventoryCraftingGrid.ActivateSlot), done here with patches.
//
// Shift-clicking the output crafts the shown recipe as many times as it fits. When only part of the last craft fits, for
// example 2 of 3 ladders, the output keeps the rest with hasLeftOvers set, and that craft's ingredients are used up once
// the rest is taken. Vanilla then drops "what is left in the output", by moving it into the ground slot with shift held.
//
// Bug 1, a free craft: the ground slot turns what it gets into an item on the ground and empties itself straight away,
// and vanilla then uses up the ingredients for "the stack in the slot it went to", which is empty, so nothing is used up.
// Here taking the rest uses up the ingredients with the crafted stack itself, and the click ends there: crafting on would
// now succeed, and for the drop that would craft the whole grid onto the ground. So a plain click on leftovers takes only
// the leftovers, where vanilla also crafted one more.
//
// Bug 2: when the leftovers in the grid make a different recipe, the output shows it once the shift-click stops, and the
// drop moves it with shift held, which crafts it: that recipe lands on the ground. For example 6 dry grass in each of
// three slots with qol crafts continued and Livestock Welfare: one rope, then straw bedding on the ground. Here the drop
// takes crafted leftovers, or the recipe the click started with, and leaves another recipe in the output.
//
// When the inventory is full and nothing more fits, vanilla's drop crafts the rest of the same recipe onto the ground. That
// stays by default; with DropOnlyLeftovers set in the server config, the drop takes only crafted
// leftovers and the rest of the grid stays where it is.
[HarmonyPatchCategory(PatchCategory)]
[HarmonyPatch(typeof(InventoryCraftingGrid), nameof(InventoryCraftingGrid.ActivateSlot))]
public static class ShiftCraftPatch
{
    public const string PatchCategory = "shiftcraftfix";

    // The singleplayer client and server run on their own threads, so each side keeps its own.
    [ThreadStatic] private static InventoryCraftingGrid? _grid;
    [ThreadStatic] private static GridRecipe? _startedWith;

    public static void Prefix(InventoryCraftingGrid __instance, int slotId, ref ItemStackMoveOperation op, out bool __state)
    {
        __state = slotId == GridAccess.GridSizeSquared(__instance) && op.ShiftDown;
        if (__state)
        {
            _grid = __instance;
            _startedWith = __instance.MatchingRecipe;
        }
    }

    // The client empties the output instead of dropping it; vanilla leaves hasLeftOvers set there, so the next click
    // would take the leftovers path for a craft that is already over.
    public static void Postfix(InventoryCraftingGrid __instance, bool __state)
    {
        if (__state && __instance.Api.Side == EnumAppSide.Client)
        {
            ((ItemSlotCraftingOutput)GridAccess.OutputSlot(__instance)).hasLeftOvers = false;
        }
    }

    public static void Finalizer(bool __state)
    {
        if (__state)
        {
            _grid = null;
            _startedWith = null;
        }
    }

    // True while a shift-click on this output would craft onto the ground something it should not: a recipe other than
    // the one it started with, or with DropOnlyLeftovers any new craft at all
    internal static bool ShouldNotCraftOntoGround(ItemSlotCraftingOutput slot, ItemSlot sinkSlot)
    {
        if (_grid == null || slot.Inventory != _grid || sinkSlot.Inventory?.ClassName != GlobalConstants.groundInvClassName)
        {
            return false;
        }

        return _grid.MatchingRecipe != _startedWith || Core.Config.DropOnlyLeftovers;
    }
}

[HarmonyPatchCategory(ShiftCraftPatch.PatchCategory)]
[HarmonyPatch(typeof(ItemSlotCraftingOutput), nameof(ItemSlotCraftingOutput.TryPutInto))]
public static class ShiftCraftOutputPatch
{
    public static bool Prefix(ItemSlotCraftingOutput __instance, ItemSlot sinkSlot, ref ItemStackMoveOperation op, ref int __result)
    {
        if (__instance.Empty || __instance.Inventory is not InventoryCraftingGrid grid)
        {
            return true;
        }

        if (__instance.hasLeftOvers)
        {
            __result = TakeLeftovers(__instance, grid, sinkSlot, ref op);
            return false;
        }

        // Bug 2, or DropOnlyLeftovers: no crafted leftovers, so the drop leaves the output alone
        if (ShiftCraftPatch.ShouldNotCraftOntoGround(__instance, sinkSlot))
        {
            __result = 0;
            return false;
        }

        return true;
    }

    // Vanilla's leftovers branch, using up the ingredients with the crafted stack and stopping once the leftovers are taken
    private static int TakeLeftovers(ItemSlotCraftingOutput slot, InventoryCraftingGrid grid, ItemSlot sinkSlot, ref ItemStackMoveOperation op)
    {
        op.RequestedQuantity = slot.StackSize;
        // Not empty, checked by the prefix
        ItemStack crafted = slot.Itemstack!.Clone();
        int moved = MoveOut(slot, sinkSlot, ref op);
        IPlayer? player = op.ActingPlayer ?? grid.Player;

        if (!slot.Empty)
        {
            PushCraftedEvent(crafted, moved, player);
            return moved;
        }

        slot.hasLeftOvers = false;
        GridAccess.ConsumeIngredients(grid, new DummySlot(crafted.Clone()));
        PushCraftedEvent(crafted, moved, player);
        return moved;
    }

    // What ItemSlot.TryPutInto does, the base of the output's own one, which a patch cannot call
    private static int MoveOut(ItemSlotCraftingOutput slot, ItemSlot sinkSlot, ref ItemStackMoveOperation op)
    {
        if (sinkSlot.Inventory != null && !sinkSlot.Inventory.CanContain(sinkSlot, slot))
        {
            return 0;
        }

        int moved = slot.TryPutIntoNoEvent(sinkSlot, ref op);
        if (moved > 0)
        {
            sinkSlot.OnItemSlotModified(sinkSlot.Itemstack);
            slot.OnItemSlotModified(sinkSlot.Itemstack);
        }

        return moved;
    }

    // The same event vanilla sends for every craft
    private static void PushCraftedEvent(ItemStack craftedStack, int moved, IPlayer? player)
    {
        if (player?.Entity == null || moved <= 0)
        {
            return;
        }

        craftedStack.StackSize = moved;
        TreeAttribute tree = new();
        tree["itemstack"] = new ItemstackAttribute(craftedStack);
        tree["byentityid"] = new LongAttribute(player.Entity.EntityId);
        player.Entity.World.Api.Event.PushEvent("onitemcrafted", tree);
    }
}
