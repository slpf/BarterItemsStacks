using BarterItemsStacksClient.RemoveOneFromStack;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;

namespace BarterItemsStacksClient;

internal static class InteractionsHandlerClassExtensions
{
    public static OperationResult<ISyncOperationResult> RemoveOneFromStack(Item item, ItemController controller)
    {
        if (item == null || item.StackObjectsCount <= 0)
            return new StringError("Invalid item stack");

        if (item.StackObjectsCount == 1)
            return ItemManipulator.Discard(item, controller, true).Cast<DiscardResult, ISyncOperationResult>();

        var split = ItemManipulator.SplitToNowhere(item, 1, controller, true);
        if (split.Failed) return split.Error;

        return new OperationResult<ISyncOperationResult>(new RemoveOneFromStackResult(split.Value));
    }
}
