using System.Reflection;
using BarterItemsStacksClient.RemoveOneFromStack;
using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Quest;

internal sealed class BeaconStackCanExecutePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(Player.QuickUseItemController), nameof(Player.QuickUseItemController.CanExecute), [typeof(IInventoryOperation)]);

    [PatchPostfix]
    private static void Postfix(Player.QuickUseItemController __instance, IInventoryOperation operation, ref bool __result)
    {
        if (__result || operation is not RemoveOneFromStackOperation remove || remove._count != 1) return;

        var item = remove._item;
        
        if (item is null or StackableItem || item.StackObjectsCount <= 1) return;

        __result = item.Pointer == __instance.Item?.Pointer && remove.Controller.Pointer == __instance._player?.InventoryController?.Pointer;
    }
}
