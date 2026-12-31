using System;
using System.Linq;
using System.Reflection;
using EFT.Hideout;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Hideout;

internal class RemoveSpentItemsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HideoutRepresentation), nameof(HideoutRepresentation.RemoveSpentItems));
    }

    [PatchPrefix]
    private static void Prefix(HideoutRepresentation __instance, ref IEnumerable<JsonType.ItemToHandover> items,
        out (List<IItemOperationResult> Operations, int Expected) __state)
    {
        __state = default;
        var originalItems = new List<JsonType.ItemToHandover>();
        var splits = new System.Collections.Generic.List<(Item Item, int Count)>();
        bool hasCustomStacks = false;
        var requested = items;
        items = originalItems;

        try
        {
            foreach (var group in requested.GroupBy(reference => reference.id))
            {
                var item = __instance.AllStashItems.FirstOrDefault(x => x.Id == group.Key);
                if (item is StackableItem)
                {
                    foreach (var reference in group) originalItems.Add(reference);
                    continue;
                }

                if (item?.CurrentAddress?.GetOwnerOrNull() == null)
                    throw new InvalidOperationException($"Unavailable hideout item {group.Key}");

                hasCustomStacks |= item.StackObjectsCount > 1;
                int count = 0;
                foreach (var reference in group)
                {
                    if (reference.count <= 0 || reference.count > item.StackObjectsCount - count)
                        throw new InvalidOperationException($"Invalid hideout quantity {reference.count} for {item.Id}");

                    count += reference.count;
                }

                if (count == item.StackObjectsCount)
                    originalItems.Add(new JsonType.ItemToHandover(item.Id, count));
                else
                    splits.Add((item, count));
            }

            if (!hasCustomStacks) return;

            int expected = splits.Count + originalItems.Count;
            __state = (new List<IItemOperationResult>(expected), expected);
            foreach (var (item, count) in splits)
            {
                var result = ItemManipulator.SplitToNowhere(item, count, __instance._inventoryController, false);
                if (result.Failed)
                    throw new InvalidOperationException($"Cannot spend {count} of {item.Id}: {result.Error}");

                __state.Operations.Add(result.Value);
            }
        }
        catch (Exception exception)
        {
            originalItems.Clear();
            HideoutSpendPatch.Fail(__instance, exception.Message);
            if (__state.Operations != null) RollBack(__state.Operations);
            __state = default;
        }
    }

    [PatchPostfix]
    private static void Postfix(HideoutRepresentation __instance,
        (List<IItemOperationResult> Operations, int Expected) __state, ref IEnumerable<IItemOperationResult> __result)
    {
        if (__state.Operations == null) return;

        if (__result != null) __state.Operations.AddRange(__result);
        if (__state.Operations.Count != __state.Expected)
        {
            HideoutSpendPatch.Fail(__instance, "Incomplete hideout item removal");
            RollBack(__state.Operations);
            __instance.RecalculatePlayerItems();
        }

        __result = __state.Operations;
    }

    [PatchFinalizer]
    private static void Finalizer(HideoutRepresentation __instance, Exception __exception,
        (List<IItemOperationResult> Operations, int Expected) __state)
    {
        if (__exception == null || __state.Operations == null) return;

        HideoutSpendPatch.Fail(__instance, __exception.Message);
        RollBack(__state.Operations);
        __instance.RecalculatePlayerItems();
    }

    private static void RollBack(List<IItemOperationResult> operations)
    {
        for (int i = operations.Count - 1; i >= 0; i--)
        {
            try
            {
                operations[i].RollBack();
            }
            catch (Exception exception)
            {
                Plugin.LogSource.LogError(exception);
            }
        }

        operations.Clear();
    }
}
