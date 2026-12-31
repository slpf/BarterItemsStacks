using EFT.InventoryLogic.Operations;
using SPTushonka.GameClasses;

namespace BarterItemsStacksClient.PlantOneTripwire;

[GameClass]
public partial class PlantOneTripwireModel : BaseInventoryCommand
{
    [GameField] public partial string Action { get; set; }
    [GameField] public partial string tripwire { get; set; }
    [GameField] public partial string plantingKit { get; set; }

    public override bool Queued => false;
}
