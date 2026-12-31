using SPTushonka.Reflection.Patching;
using System.Reflection;
using HarmonyLib;
using BarterItemsStacksClient.RemoveOneFromStack;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;

namespace BarterItemsStacksClient.Patches
{
    internal class ConvertOperationResultToOperationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemController), nameof(ItemController.ConvertOperationResultToOperation));
        }

        [PatchPrefix]
        public static bool Prefix(ItemController __instance, IOperationResult operationResult, ref AbstractOperation __result)
        {
            if (operationResult is RemoveOneFromStackResult removeResult)
            {
                __result = new RemoveOneFromStackOperation(__instance.GetAndIncrementNextOperationId(), removeResult.SourceItem, 1, __instance);
                return false;
            }

            return true;
        }
    }
}
