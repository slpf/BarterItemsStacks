using System;
using System.Reflection;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Interactions;

internal class SpecialSlotTransferPatch : ModulePatch
{
    [ThreadStatic]
    private static (nint Source, nint Target, int Count) _transfer;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemManipulator), nameof(ItemManipulator.TransferMaxStackCount));
    }

    [PatchPrefix]
    private static bool Prefix(Item source, Item target, int count, out (nint, nint, int) __state,
        ref OperationResult<TransferResult> __result)
    {
        __state = _transfer;
        _transfer = default;
        if (count <= 0 || source is null or StackableItem || target is null or StackableItem) return true;

        if (!StashStacking.CanStack(target))
        {
            __result = new StringError(StashStacking.ErrorMessage);
            return false;
        }

        _transfer = (source.Pointer, target.Pointer, count);
        return true;
    }

    [PatchFinalizer]
    private static void Finalizer((nint, nint, int) __state)
    {
        _transfer = __state;
    }

    internal static int GetTransferCount(Item source, Item target)
    {
        if (_transfer.Count <= 0 || _transfer.Source != source.Pointer || _transfer.Target != target.Pointer)
            return 0;

        int available = target.StackMaxSize - target.StackObjectsCount;
        return Math.Min(_transfer.Count, Math.Min(source.StackObjectsCount, available));
    }
}
