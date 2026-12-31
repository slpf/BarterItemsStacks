using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace BarterItemsStacksClient.Patches.Interactions
{
    internal class CanApplyItemPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsActive),
                [typeof(EItemInfoButton)]);
        }

        [PatchPostfix]
        public static void Postfix(ItemContextInteractionsSwitcher __instance, EItemInfoButton button, ref bool __result)
        {
            if (!__result || button is not (EItemInfoButton.Use or EItemInfoButton.UseAll or EItemInfoButton.HealAll))
                return;

            Item item = __instance._item;
            if (item is null or StackableItem || item.StackObjectsCount <= 1) return;

            FoodDrinkComponent food = item.GetItemComponent<FoodDrinkComponent>();
            if (food?.MaxResource == 1) return;

            if (food != null || item.GetItemComponent<MedKitComponent>() != null)
                __result = false;
        }
    }
}
