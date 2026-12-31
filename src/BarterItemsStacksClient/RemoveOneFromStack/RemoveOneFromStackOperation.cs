using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using SPTushonka.GameClasses;

namespace BarterItemsStacksClient.RemoveOneFromStack;

[GameClass]
public partial class RemoveOneFromStackOperation : SplitToNowhereOperation
{
    public partial RemoveOneFromStackOperation(ushort id, Item item, uint count, ItemController controller);

    public override BaseInventoryCommand ToBaseInventoryCommand(string ownerId)
    {
        return new RemoveOneFromStackModel { Action = "RemoveOneFromStack", item = _item.Id };
    }

    public override InventoryOperationDescriptor ToDescriptor()
    {
        return new SplitToNowhereDescriptor { Operation = this, ItemId = _item.Id, Count = _count };
    }
}
