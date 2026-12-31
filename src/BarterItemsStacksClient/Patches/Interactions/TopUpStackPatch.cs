using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Interactions;

public class TopUpStackPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Item), nameof(Item.IsSameItem));
    }

    [PatchPrefix]
    public static bool Prefix(Item __instance, Item other, ref bool __result)
    {
        if (__instance is StackableItem || other is null or StackableItem || __instance.StackMaxSize <= 1) return true;

        if (!StashStacking.CanStack(other))
        {
            __result = false;
            return false;
        }

        bool ignoreFir = Utils.CanIgnoreFirStatus(__instance, other);

        __result = __instance.TemplateId == other.TemplateId && __instance.Id != other.Id && Utils.CanMergeResources(__instance, other) && (ignoreFir || __instance.SpawnedInSession == other.SpawnedInSession);
        return false;
    }
}
