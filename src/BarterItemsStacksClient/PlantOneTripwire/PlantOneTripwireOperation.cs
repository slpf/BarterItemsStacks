using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using UnityEngine;

namespace BarterItemsStacksClient.PlantOneTripwire
{
    [SPTushonka.GameClasses.GameClass]
    public partial class PlantOneTripwireOperation : PlantTripwireOperation
    {
        public partial PlantOneTripwireOperation(ushort id, ItemController controller, PlantTripwireResult result,
            Vector3 fromPosition, Vector3 toPosition, IPlayer player);

        public ThrowWeap Beacon { get; init; }

        public override void Dispose()
        {
            FinalizeOperation();

            if (base.Status == EOperationStatus.Succeeded && Singleton<IGameLevel>.Instantiated)
            {
                Singleton<IGameLevel>.Instance.PlantTripwire(Beacon, _player.RaidId, _fromPosition, _toPosition);
            }
        }

        public override BaseInventoryCommand ToBaseInventoryCommand(string ownerId)
        {
            return new PlantOneTripwireModel
            {
                Action = "PlantOneTripwire",
                tripwire = Tripwire.Id,
                plantingKit = _plantingKit?.Id
            };
        }
    }
}
