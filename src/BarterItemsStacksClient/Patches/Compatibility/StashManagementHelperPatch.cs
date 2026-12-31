using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Compatibility;

internal abstract class StashManagementHelperPatch(MethodInfo target) : ModulePatch
{
    private const int MaxMergeIterations = 4096;

    protected override MethodBase GetTargetMethod() => target;

    internal static void EnableIfAvailable()
    {
        Type manager = AccessTools.TypeByName("StashManagementHelper.Helpers.ItemManager");
        if (manager == null) return;

        MethodInfo method = manager.GetMethod("MergeItems", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            [typeof(CompoundItem), typeof(InventoryController), typeof(bool)]);

        if (method?.ReturnType == typeof(void))
            new StashManagementHelperVoidPatch(method).Enable();
        else if (method?.ReturnType == typeof(Task))
            new StashManagementHelperTaskPatch(method).Enable();
        else
            Plugin.LogSource.LogWarning($"Unsupported Stash Management Helper MergeItems signature: {method?.ToString() ?? "method not found"}");
    }

    private sealed class StashManagementHelperVoidPatch(MethodInfo method) : StashManagementHelperPatch(method)
    {
        [PatchPrefix]
        private static bool Prefix(CompoundItem __0, InventoryController __1, bool __2)
        {
            if (__0 == null || !Utils.ShouldOverrideStackAll(__0)) return true;

            _ = MergeItemsFixed(__0, __1, __2, supportsAsync: false);
            return false;
        }
    }

    private sealed class StashManagementHelperTaskPatch(MethodInfo method) : StashManagementHelperPatch(method)
    {
        [PatchPrefix]
        private static bool Prefix(CompoundItem __0, InventoryController __1, bool __2, ref Task __result)
        {
            if (__0 == null || !Utils.ShouldOverrideStackAll(__0)) return true;

            __result = MergeItemsFixed(__0, __1, __2, supportsAsync: true);
            return false;
        }
    }

    private static bool CanMerge(Item item, Grid grid)
    {
        return item is not (null or StackableItem)
            && item.StackObjectsCount > 0 && item.StackObjectsCount < item.StackMaxSize
            && item.PinLockState == EItemPinLockState.Free
            && item.CurrentAddress?.Container?.Pointer == grid.Pointer && item.Owner != null
            && StashStacking.CanStack(item)
            && (item is not CompoundItem || !ItemManipulator.HasLockedContent(item, out _))
            && Utils.IsFullResource(item);
    }

    private static async Task MergeItemsFixed(CompoundItem items, InventoryController inventoryController, bool simulate,
        bool supportsAsync)
    {
        try
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (inventoryController == null) throw new ArgumentNullException(nameof(inventoryController));

            foreach (Grid grid in items.Grids)
            {
                var stackableGroups = grid.Items
                    .Where(i => CanMerge(i, grid))
                    .GroupBy(i => new { i.TemplateId, IgnoreFir = Utils.CanIgnoreFirStatus(i, i) || i.SpawnedInSession })
                    .Where(g => g.Count() > 1)
                    .ToList();

                foreach (var group in stackableGroups)
                {
                    HashSet<(string, string)> failedMergePairs = new();
                    for (int iteration = 0; ; iteration++)
                    {
                        List<Item> stacks = group
                            .Where(i => CanMerge(i, grid))
                            .OrderByDescending(i => i.StackObjectsCount)
                            .ToList();

                        if (stacks.Count <= 1) break;

                        if (iteration >= MaxMergeIterations)
                        {
                            Logger.LogWarning($"Merge limit reached for {group.Key.TemplateId}");
                            break;
                        }

                        Item targetStack = stacks[0];
                        Item sourceStack = stacks.LastOrDefault(candidate => candidate.Id != targetStack.Id
                            && !failedMergePairs.Contains((candidate.Id, targetStack.Id))
                            && !failedMergePairs.Contains((targetStack.Id, candidate.Id)));
                        if (sourceStack == null) break;

                        int sourceCount = sourceStack.StackObjectsCount;
                        int targetCount = targetStack.StackObjectsCount;
                        OperationResult<ITransferOrMergeResult> mergeResult =
                            ItemManipulator.TransferOrMerge(sourceStack, targetStack, inventoryController, simulate);
                        if (mergeResult.Failed)
                        {
                            failedMergePairs.Add((sourceStack.Id, targetStack.Id));
                            continue;
                        }

                        var transaction = inventoryController.TryRunNetworkTransaction(mergeResult)?.AsManaged();
                        if (transaction == null)
                        {
                            Logger.LogError("Missing merge transaction");
                            return;
                        }

                        bool stopAfterTransaction = !supportsAsync && !transaction.IsCompleted;
                        var result = await transaction;
                        if (result == null || result.Failed)
                        {
                            Logger.LogError($"Failed to merge stacks: {result?.Error ?? "Missing transaction result"}");
                            return;
                        }

                        if (stopAfterTransaction) return;
                        if (sourceStack.StackObjectsCount == sourceCount && targetStack.StackObjectsCount == targetCount)
                        {
                            Logger.LogWarning($"Merge did not change stack counts for {group.Key.TemplateId}");
                            break;
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Logger.LogError($"Error merging items: {e}");
            if (supportsAsync) throw;
        }
    }
}
