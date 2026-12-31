using BarterItemsStacksClient.PlantOneTripwire;
using Diz.LanguageExtensions;
using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace BarterItemsStacksClient.Patches.Interactions
{
    public class PlantTripwireDescriptorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(PlantTripwireOperationDescriptor),
                nameof(PlantTripwireOperationDescriptor.ToInventoryOperation),
                new[] { typeof(IPlayer) });
        }

        [PatchPostfix]
        public static void Postfix(ref OperationCreationResult<AbstractOperation> __result)
        {
            if (__result.Failed || __result.Value is not PlantTripwireOperation originalOperation)
            {
                return;
            }

            ThrowWeap grenade = originalOperation.Tripwire;
            PlantingKit plantingKit = originalOperation._plantingKit;

            if (plantingKit == null ||
                grenade.StackObjectsCount <= 1 && plantingKit.StackObjectsCount <= 1)
            {
                return;
            }

            originalOperation.Status = EOperationStatus.Failed;
            originalOperation.Dispose();

            OperationResult<ISyncOperationResult> grenadeConsume =
                InteractionsHandlerClassExtensions.RemoveOneFromStack(
                    grenade,
                    originalOperation.Controller);

            if (grenadeConsume.Failed)
            {
                __result = grenadeConsume.Error;
                return;
            }

            OperationResult<ISyncOperationResult> kitConsume =
                InteractionsHandlerClassExtensions.RemoveOneFromStack(
                    plantingKit,
                    originalOperation.Controller);

            if (kitConsume.Failed)
            {
                __result = kitConsume.Error;
                return;
            }

            ThrowWeap beacon = grenade.CloneItem(originalOperation.Controller);
            beacon.StackObjectsCount = 1;

            PlantTripwireResult result = new PlantTripwireResult(
                grenade,
                plantingKit,
                new CombinedOperationResult(grenadeConsume.Value, kitConsume.Value));

            __result = new PlantOneTripwireOperation(
                originalOperation.Id,
                originalOperation.Controller,
                result,
                originalOperation._fromPosition,
                originalOperation._toPosition,
                originalOperation._player) { Beacon = beacon };
        }
    }
}
