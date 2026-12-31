using System.Reflection;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Patching;
using Placement = EFT.InventoryLogic.ItemManipulator.__c__DisplayClass27_0;

namespace BarterItemsStacksClient.Patches.Interactions;

public class ContainerStackPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Placement),
            nameof(Placement.Method_Internal_OperationResult_1_IItemOperationResult_IEnumerable_1_IContainer_PDM_0));
    }

    [PatchPrefix]
    [HarmonyAfter("ReorderContainersPatch")]
    public static bool Prefix(Placement __instance, IEnumerable<IContainer> containersToPut,
        ref OperationResult<IItemOperationResult> __result)
    {
        var item = __instance.item;
        if (item is null or StackableItem || item.StackMaxSize <= 1 || containersToPut == null) return true;

        bool transfer = __instance.order.HasFlag(ItemManipulator.EMoveItemOrder.TryTransfer);
        if (!transfer && !__instance.order.HasFlag(ItemManipulator.EMoveItemOrder.TryMerge)) return true;

        if (!Utils.FindStackForMerge(containersToPut, item, out var target, transfer ? 1 : item.StackObjectsCount))
            return true;

        var result = transfer
            ? ItemManipulator.TransferOrMerge(item, target, __instance.controller, __instance.simulate)
                .Cast<ITransferOrMergeResult, IItemOperationResult>()
            : ItemManipulator.Merge(item, target, __instance.controller, __instance.simulate)
                .Cast<MergeResult, IItemOperationResult>();

        if (result.Failed) return true;

        __result = result;
        return false;
    }
}
