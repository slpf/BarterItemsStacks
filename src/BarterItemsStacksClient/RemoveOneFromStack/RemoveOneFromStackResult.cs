using EFT.InventoryLogic;
using SPTushonka.GameClasses;

namespace BarterItemsStacksClient.RemoveOneFromStack;

[GameClass]
public partial class RemoveOneFromStackResult : SplitToNowhereResult
{
    public partial RemoveOneFromStackResult(InternalSplitResult result);
}
