using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;

namespace BarterItemsStacks;

internal static class StockStacking
{
    private static readonly MongoId[] Classes = [BaseClasses.AMMO, BaseClasses.MONEY, BaseClasses.BATTLE_PASS_DOCUMENT];

    internal static bool UsesStockStacking(this ItemHelper helper, MongoId templateId)
    {
        return helper.IsOfBaseclasses(templateId, Classes);
    }
}
