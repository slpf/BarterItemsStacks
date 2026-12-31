using System;
using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Quest;

internal sealed class PlaceItemTriggerPatch : ModulePatch
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public |
                                         BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private sealed record Handler(MethodInfo Target, MethodInfo Completed, PropertyInfo Item,
        PropertyInfo Owner, PropertyInfo Trigger);

    private static Handler _handler;

    protected override MethodBase GetTargetMethod() => _handler.Target;

    internal static void EnableIfAvailable()
    {
        var matches = typeof(InteractionContextHelper).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .Select(FindHandler)
            .Where(handler => handler != null)
            .ToArray();

        if (matches.Length != 1)
        {
            Plugin.LogSource.LogWarning($"Expected one quest placement handler, found {matches.Length}. Skipping PlaceItemTriggerPatch.");
            return;
        }

        _handler = matches[0];
        new PlaceItemTriggerPatch().Enable();
    }

    private static Handler FindHandler(Type type)
    {
        var properties = type.GetProperties(Members);
        PropertyInfo FindProperty(Type propertyType) =>
            properties.Where(p => p.PropertyType == propertyType && p.CanRead && p.GetIndexParameters().Length == 0)
                .ToArray() is [var property] ? property : null;

        var trigger = FindProperty(typeof(PlaceItemTrigger));
        if (trigger == null) return null;

        var item = FindProperty(typeof(Item));
        var owner = FindProperty(typeof(GamePlayerOwner));
        if (item == null || owner == null) return null;

        var methods = type.GetMethods(Members);
        MethodInfo FindMethod(Type argument) =>
            methods.Where(m => !m.IsSpecialName && !m.ContainsGenericParameters && m.ReturnType == typeof(void)
                && m.GetParameters() is [var parameter] && parameter.ParameterType == argument)
                .ToArray() is [var method] ? method : null;

        var target = FindMethod(typeof(bool));
        var completed = FindMethod(typeof(IResult));
        return target == null || completed == null ? null : new Handler(target, completed, item, owner, trigger);
    }

    [PatchPrefix]
    private static bool Prefix(object __instance, bool __0)
    {
        if (!__0) return true;

        var item = (Item)_handler.Item.GetValue(__instance);
        if (item is null or StackableItem || item.StackObjectsCount <= 1) return true;

        var owner = (GamePlayerOwner)_handler.Owner.GetValue(__instance);
        var trigger = (PlaceItemTrigger)_handler.Trigger.GetValue(__instance);
        var player = owner.Player;
        var controller = player.InventoryController;
        var completed = _handler.Completed.CreateDelegate<Action<IResult>>(__instance);
        var operation = InteractionsHandlerClassExtensions.RemoveOneFromStack(item, controller);

        owner.CloseObjectivesPanel();
        if (operation.Failed)
        {
            Plugin.LogSource.LogError(operation.Error);
            player.PlantItemNetwork(item.TemplateId, trigger.Id, false);
            return false;
        }

        string templateId = item.TemplateId;
        string zoneId = trigger.Id;
        controller.TryRunNetworkTransaction(operation, result =>
        {
            player.PlantItemNetwork(templateId, zoneId, result.Succeed);
            completed(result);
        });
        return false;
    }
}
