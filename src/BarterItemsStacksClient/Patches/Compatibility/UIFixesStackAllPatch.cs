using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Compatibility;

internal sealed class UIFixesStackAllPatch(MethodInfo target) : ModulePatch
{
    internal const string PluginGuid = "com.tyfon.uifixes";

    internal static void EnableIfAvailable()
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(PluginGuid, out var plugin) ||
            plugin.Instance is not BasePlugin instance) return;

        try
        {
            Type sorter = instance.GetType().Assembly.GetType("UIFixes.Sorter");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public |
                                       BindingFlags.DeclaredOnly | BindingFlags.ExactBinding;
            MethodInfo method = sorter?.GetMethod("FindStackForMerge", flags,
                [typeof(IEnumerable<IContainer>), typeof(Item), typeof(Item).MakeByRefType(), typeof(int)]);
            if (method?.ReturnType != typeof(bool) || method.ContainsGenericParameters || !method.GetParameters()[2].IsOut)
            {
                Plugin.LogSource?.LogWarning("Unsupported UI Fixes FindStackForMerge signature. Stack integration disabled.");
                return;
            }

            new UIFixesStackAllPatch(method).Enable();
        }
        catch (Exception exception)
        {
            Plugin.LogSource?.LogWarning($"Failed to enable UI Fixes stack integration: {exception}");
        }
    }

    protected override MethodBase GetTargetMethod() => target;

    [PatchPrefix]
    private static bool Prefix(IEnumerable<IContainer> __0, Item __1, ref Item __2, int __3, ref bool __result)
    {
        if (__1 is StackableItem) return true;

        __2 = FindTarget(__0, __1, __3);
        __result = __2 != null;
        return false;
    }

    private static Item FindTarget(IEnumerable<IContainer> containers, Item source, int minimumStackSpace)
    {
        if (containers == null || !CanStack(source) || !StashStacking.CanStack(source)) return null;

        var sourceContainer = source.CurrentAddress?.Container;
        if (sourceContainer == null) return null;

        var templateId = source.TemplateId;
        int count = source.StackObjectsCount;
        int requiredSpace = minimumStackSpace > 0 ? minimumStackSpace : count;
        bool sourcePresent = false;
        Item target = null;
        int largest = 0;

        foreach (IContainer container in containers)
        {
            if (container == null) continue;
            if (container.Pointer == sourceContainer.Pointer) sourcePresent = true;

            foreach (Item candidate in container.Items)
            {
                if (candidate == null || candidate.TemplateId != templateId || candidate is StackableItem ||
                    candidate.Id == source.Id || candidate.StackObjectsCount <= largest) continue;

                int space = candidate.StackMaxSize - candidate.StackObjectsCount;
                if (space < requiredSpace || candidate.CurrentAddress?.Container?.Pointer != container.Pointer ||
                    !CanStack(candidate)) continue;

                if (source.SpawnedInSession != candidate.SpawnedInSession)
                {
                    if (candidate.SpawnedInSession && count > space) continue;
                    if (!Utils.CanIgnoreFirStatus(source, candidate)) continue;
                }

                target = candidate;
                largest = candidate.StackObjectsCount;
            }
        }

        return sourcePresent ? target : null;
    }

    private static bool CanStack(Item item)
    {
        return item != null && item.StackObjectsCount > 0 && item.StackObjectsCount < item.StackMaxSize &&
               item.PinLockState == EItemPinLockState.Free && item.Owner != null &&
               (item is not CompoundItem || !ItemManipulator.HasLockedContent(item, out _)) && Utils.IsFullResource(item);
    }
}
