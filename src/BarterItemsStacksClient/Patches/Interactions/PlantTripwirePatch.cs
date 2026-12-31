using BarterItemsStacksClient.PlantOneTripwire;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using UnityEngine;

namespace BarterItemsStacksClient.Patches.Interactions
{
    public class PlantTripwirePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.PlayerInventoryController), nameof(Player.PlayerInventoryController.PlantTripwire));
        }

        [PatchPrefix]
        public static bool Prefix(Player.PlayerInventoryController __instance,
            ThrowWeap grenade,
            PlantingKit plantingKit,
            Vector3 fromPosition,
            Vector3 toPosition,
            Callback callback)
        {
            if (grenade == null || plantingKit == null ||
                grenade.StackObjectsCount <= 1 && plantingKit.StackObjectsCount <= 1)
                return true;

            OperationResult<ISyncOperationResult> grenadeConsume = InteractionsHandlerClassExtensions.RemoveOneFromStack(grenade, __instance);
            if (grenadeConsume.Failed)
            {
                callback?.Invoke(grenadeConsume.ToResult());
                return false;
            }

            OperationResult<ISyncOperationResult> kitConsume = InteractionsHandlerClassExtensions.RemoveOneFromStack(plantingKit, __instance);
            if (kitConsume.Failed)
            {
                callback?.Invoke(kitConsume.ToResult());
                return false;
            }

            ThrowWeap beacon = grenade.CloneItem(__instance);
            beacon.StackObjectsCount = 1;

            PlantTripwireResult result = new PlantTripwireResult(grenade, plantingKit, new CombinedOperationResult(grenadeConsume.Value, kitConsume.Value));

            PlantOneTripwireOperation op = new PlantOneTripwireOperation(
                __instance.GetAndIncrementNextOperationId(),
                __instance,
                result,
                fromPosition,
                toPosition,
                __instance.Player) { Beacon = beacon };

            __instance.Execute(op, callback);
            return false;
        }
    }
}
