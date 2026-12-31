using System.Reflection;
using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;

namespace BarterItemsStacks
{
    [Injectable]
    public class StartUpgradePatch : AbstractPatch
    {
        private static HttpResponseUtil _httpResponseUtil = default!;
        private static HideoutTable _hideoutTable = default!;
        private static ItemHelper _itemHelper = default!;

        public StartUpgradePatch(HttpResponseUtil httpResponseUtil, HideoutTable hideoutTable, ItemHelper itemHelper)
        {
            _httpResponseUtil = httpResponseUtil;
            _hideoutTable = hideoutTable;
            _itemHelper = itemHelper;
        }

        protected override MethodBase? GetTargetMethod()
        {
            return typeof(HideoutController).GetMethod(nameof(HideoutController.StartUpgrade));
        }

        [PatchPrefix]
        public static bool Prefix(PmcData pmcData, ref HideoutUpgradeRequestData request, ItemEventRouterResponse output)
        {
            var inventory = pmcData.Inventory?.Items;
            var areaType = request.AreaType;
            var area = pmcData.Hideout?.Areas?.FirstOrDefault(a => a.Type == areaType);
            var definition = _hideoutTable.Areas.FirstOrDefault(a => a.Type == areaType);
            if (inventory == null || request.Items == null || area?.Level is not int level ||
                definition?.Stages?.ContainsKey((level + 1).ToString()) != true)
            {
                _httpResponseUtil.AppendErrorToOutput(output, "Invalid hideout upgrade");
                return false;
            }

            List<HideoutItem> originalItems = [];
            List<(Upd Update, double Count)> partialStacks = [];
            foreach (var group in request.Items.GroupBy(item => item.Id))
            {
                var item = inventory.FirstOrDefault(i => i.Id == group.Key);
                var count = group.Sum(i => i.Count ?? 1);
                var available = item?.Upd?.StackObjectsCount ?? 1;
                if (item == null || group.Any(i => !StackQuantity.IsValid(i.Count ?? 1)) || count > available)
                {
                    _httpResponseUtil.AppendErrorToOutput(output, $"Invalid hideout item or quantity: {group.Key}");
                    return false;
                }

                if (_itemHelper.UsesStockStacking(item.Template))
                    originalItems.AddRange(group);
                else if (available > count && item.Upd != null)
                    partialStacks.Add((item.Upd, count));
                else
                    originalItems.Add(group.First() with { Count = count });
            }

            foreach (var (update, count) in partialStacks)
                update.StackObjectsCount -= count;

            request = request with { Items = originalItems };
            return true;
        }
    }

    internal static class StackQuantity
    {
        public static bool IsValid(double value) => double.IsFinite(value) && value > 0 && value == Math.Truncate(value);
    }

    [Injectable]
    public class PutItemsInAreaSlotsPatch : AbstractPatch
    {
        private static HttpResponseUtil _httpResponseUtil = default!;
        private static InventoryHelper _inventoryHelper = default!;
        private static HideoutHelper _hideoutHelper = default!;
        private static EventOutputHolder _eventOutputHolder = default!;
        private static ItemHelper _itemHelper = default!;

        public PutItemsInAreaSlotsPatch(HttpResponseUtil httpResponseUtil, InventoryHelper inventoryHelper,
            HideoutHelper hideoutHelper, EventOutputHolder eventOutputHolder, ItemHelper itemHelper)
        {
            _httpResponseUtil = httpResponseUtil;
            _inventoryHelper = inventoryHelper;
            _hideoutHelper = hideoutHelper;
            _eventOutputHolder = eventOutputHolder;
            _itemHelper = itemHelper;
        }

        protected override MethodBase? GetTargetMethod()
        {
            return typeof(HideoutController).GetMethod(nameof(HideoutController.PutItemsInAreaSlots));
        }

        [PatchPrefix]
        public static bool Prefix(PmcData pmcData, ref HideoutPutItemInRequestData addItemToHideoutRequest,
            MongoId sessionID, ref ItemEventRouterResponse __result)
        {
            var output = _eventOutputHolder.GetOutput(sessionID);
            var inventory = pmcData.Inventory?.Items;
            var areaType = addItemToHideoutRequest.AreaType;
            var area = pmcData.Hideout?.Areas?.FirstOrDefault(a => a.Type == areaType);
            if (inventory == null || area == null || addItemToHideoutRequest.Items == null)
            {
                __result = _httpResponseUtil.AppendErrorToOutput(output, "Invalid hideout area or inventory");
                return false;
            }

            _hideoutHelper.UpdateAreaSlots(pmcData, area);
            List<(Item Item, HideoutSlot Slot, double Count)> moves = [];
            Dictionary<string, IdWithCount> originalItems = [];
            Dictionary<MongoId, double> totals = [];
            HashSet<int> destinations = [];

            foreach (var (key, requested) in addItemToHideoutRequest.Items)
            {
                var item = inventory.FirstOrDefault(i => i.Id == requested.Id);
                var count = requested.Count ?? 1;
                var total = totals.GetValueOrDefault(requested.Id) + count;
                if (item == null || !StackQuantity.IsValid(count) || total > (item.Upd?.StackObjectsCount ?? 1) ||
                    !int.TryParse(key, out var index) || !destinations.Add(index) ||
                    area.Slots?.FirstOrDefault(slot => slot.LocationIndex == index) is not { } slot)
                {
                    __result = _httpResponseUtil.AppendErrorToOutput(output, $"Invalid hideout item or slot: {key}");
                    return false;
                }

                totals[item.Id] = total;
                if (_itemHelper.UsesStockStacking(item.Template))
                    originalItems.Add(key, requested);
                else
                    moves.Add((item, slot, count));
            }

            if (moves.Count == 0) return true;

            foreach (var (item, slot, count) in moves)
            {
                if (item.Upd?.StackObjectsCount > count)
                {
                    var copy = JsonSerializer.Deserialize<Upd>(JsonSerializer.Serialize(item.Upd))
                        ?? throw new JsonException("Could not copy hideout item data");
                    copy.StackObjectsCount = count;
                    slot.Items = [new HideoutItem { Id = new MongoId(), Template = item.Template, Upd = copy }];
                    item.Upd.StackObjectsCount -= count;
                }
                else
                {
                    slot.Items = [new HideoutItem { Id = item.Id, Template = item.Template, Upd = item.Upd }];
                    _inventoryHelper.RemoveItem(pmcData, item.Id, sessionID, output);
                }
            }

            var changed = output.ProfileChanges?.GetValueOrDefault(sessionID)?.Items?.ChangedItems;
            foreach (var item in moves.Select(move => move.Item).DistinctBy(item => item.Id))
            {
                if (inventory.Contains(item) && changed != null && !changed.Any(i => i.Id == item.Id))
                    changed.Add(item);
            }

            if (originalItems.Count > 0)
            {
                addItemToHideoutRequest = addItemToHideoutRequest with { Items = originalItems };
                return true;
            }

            _hideoutHelper.UpdatePlayerHideout(sessionID);
            __result = output;
            return false;
        }
    }

    [Injectable(TypePriority = OnLoadOrder.Preload + 1)]
    public class HideoutPatchesEnabler(IEnumerable<IRuntimePatch> patches) : IOnLoad
    {
        public Task OnLoadAsync(CancellationToken cancellationToken)
        {
            foreach (var patch in patches)
            {
                if (patch.GetType().Assembly == typeof(HideoutPatchesEnabler).Assembly) patch.Enable();
            }

            return Task.CompletedTask;
        }
    }
}
