using System.Reflection;
using Diz.LanguageExtensions;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Interactions;

internal sealed class StashOnlyMovePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemManipulator), nameof(ItemManipulator.MovePathCheck));

    [PatchPrefix]
    private static bool Prefix(Item item, ItemAddress to, ItemController itemController, ref Option<None> __result)
    {
        if (item is null or StackableItem || to == null) return true;
        var equipment = StashStacking.GetRestrictedInventory(itemController)?.Equipment;
        if (equipment == null || !to.IsChildOf(equipment) || !StashStacking.ContainsStack(item)) return true;

        __result = new StringError(StashStacking.ErrorMessage);
        return false;
    }
}

internal sealed class StashOnlySplitPatch(string method) : ModulePatch(nameof(StashOnlySplitPatch) + "." + method)
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemManipulator), method);

    [PatchPrefix]
    private static bool Prefix(Item item, int count, ItemAddress to, ItemController itemController,
        ref OperationResult<SplitResult> __result)
    {
        if (count <= 1 || item is null or StackableItem || to == null) return true;
        var inventory = StashStacking.GetRestrictedInventory(itemController);
        if (inventory == null || StashStacking.IsStashAddress(to, inventory)) return true;

        __result = new StringError(StashStacking.ErrorMessage);
        return false;
    }
}

internal sealed class StashOnlyQuickMovePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemManipulator), nameof(ItemManipulator.QuickFindAppropriatePlace));

    [PatchPrefix]
    [HarmonyAfter("QuickFindPlacePatch", "AdjustQuickFindFlagsPatch")]
    private static void Prefix(Item item, ItemController controller, ref ItemManipulator.EMoveItemOrder order)
    {
        if (order == ItemManipulator.EMoveItemOrder.MoveToAnotherSide && StashStacking.GetRestrictedInventory(controller) != null &&
            StashStacking.ContainsStack(item))
            order |= ItemManipulator.EMoveItemOrder.IgnoreItemParent;
    }
}

internal sealed class StashOnlyRaidPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(MatchmakerOperation), nameof(MatchmakerOperation.ItemsRestrictionCheck));

    [PatchPostfix]
    private static void Postfix(MatchmakerOperation __instance, ref bool __result)
    {
        if (!__result || !StashStacking.Enabled || __instance._raidSettings?.IsScav == true ||
            !StashStacking.ContainsStack(__instance.InventoryController?.Inventory?.Equipment)) return;

        __result = false;
        NotificationManager.DisplaySingletonWarningNotification(StashStacking.ErrorMessage, ENotificationDurationType.Long);
    }
}
