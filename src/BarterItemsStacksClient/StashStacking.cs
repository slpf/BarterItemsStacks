using EFT;
using EFT.InventoryLogic;

namespace BarterItemsStacksClient;

internal static class StashStacking
{
    internal const string ErrorMessage = "Stash only stacking is enabled. Split the stack in your stash first.";

    internal static bool Enabled => Settings.StashOnlyStacking.Value;

    internal static Inventory GetRestrictedInventory(ItemController controller)
    {
        if (!Enabled || controller is not InventoryController inventoryController) return null;
        if (controller is Player.PlayerInventoryController player && player.Player?.IsYourPlayer != true) return null;

        return inventoryController.Inventory;
    }

    internal static bool CanStack(Item target)
    {
        if (!Enabled || target is StackableItem) return true;
        return target?.CurrentAddress != null && target.Owner is InventoryController owner &&
               IsStashAddress(target.CurrentAddress, owner.Inventory);
    }

    internal static bool IsStashAddress(ItemAddress address, Inventory inventory)
    {
        return !InGameStatus.InRaid && inventory?.Stash != null && address.IsChildOf(inventory.Stash);
    }

    internal static bool ContainsStack(Item item)
    {
        if (IsCustomStack(item)) return true;
        if (item is not ContainerCollection) return false;

        foreach (Item child in item.GetAllItems())
            if (IsCustomStack(child)) return true;

        return false;
    }

    private static bool IsCustomStack(Item item) =>
        item is not (null or StackableItem) && item.StackObjectsCount > 1 && item.StackMaxSize > 1;
}
