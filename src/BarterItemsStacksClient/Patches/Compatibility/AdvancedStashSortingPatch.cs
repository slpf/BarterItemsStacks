using System;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Compatibility;

internal sealed class AdvancedStashSortingPatch(MethodInfo target) : ModulePatch
{
    internal const string PluginGuid = "com.slpf.advstashsorting";

    internal static void EnableIfAvailable()
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(PluginGuid, out var plugin) ||
            plugin.Instance is not BasePlugin instance) return;

        try
        {
            Type preparation = instance.GetType().Assembly.GetType("AdvancedStashSorting.Patches.SortPreparationPatch");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly | BindingFlags.ExactBinding;
            MethodInfo method = preparation?.GetMethod("TransferStack", flags,
                [typeof(Item), typeof(Item), typeof(InventoryController), typeof(bool)]);
            if (method?.ReturnType != typeof(OperationResult<ITransferOrMergeResult>) || method.ContainsGenericParameters)
            {
                Plugin.LogSource?.LogWarning("Unsupported TransferStack signature. Update Advanced Stash Sorting to enable FIR stack direction.");
                return;
            }

            new AdvancedStashSortingPatch(method).Enable();
        }
        catch (Exception exception)
        {
            Plugin.LogSource?.LogWarning($"Failed to enable Advanced Stash Sorting integration: {exception}");
        }
    }

    protected override MethodBase GetTargetMethod() => target;

    [PatchPrefix]
    private static void Prefix(ref Item __0, ref Item __1)
    {
        if (__0 is null or StackableItem || __1 is null or StackableItem) return;

        if (__1.SpawnedInSession && !__0.SpawnedInSession && __1.StackMaxSize == __0.StackMaxSize)
            (__0, __1) = (__1, __0);
    }
}
