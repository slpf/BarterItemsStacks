using EFT.InventoryLogic.Operations;
using SPTushonka.GameClasses;

namespace BarterItemsStacksClient.RemoveOneFromStack;

[GameClass]
public partial class RemoveOneFromStackModel : BaseInventoryCommand
{
    [GameField] public partial string Action { get; set; }
    [GameField] public partial string item { get; set; }

    public override bool Queued => false;
}
