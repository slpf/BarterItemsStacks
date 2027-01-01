using BepInEx;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Il2Cpp;
using BepInEx.Logging;
using EFT.Hideout;
using EFT.InventoryLogic;
using System.Reflection;
using BarterItemsStack;
using BarterItemsStacksClient.Patches;
using BarterItemsStacksClient.Patches.Compatibility;
using BarterItemsStacksClient.Patches.Hideout;
using BarterItemsStacksClient.Patches.Interactions;
using BarterItemsStacksClient.Patches.Quest;
using BarterItemsStacksClient.Patches.UIGridItemView;

[assembly: AssemblyProduct(ModInfo.Name)]
[assembly: AssemblyTitle(ModInfo.Name)]
[assembly: AssemblyDescription(ModInfo.Description)]
[assembly: AssemblyCopyright(ModInfo.Copyright)]
[assembly: AssemblyVersion(ModInfo.Version)]
[assembly: AssemblyFileVersion(ModInfo.Version)]
[assembly: AssemblyInformationalVersion(ModInfo.Version)]

namespace BarterItemsStacksClient
{
    [BepInPlugin(ModInfo.Guid, ModInfo.ClientName, ModInfo.Version)]
    [BepInDependency("com.lacyway.mc", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(UIFixesStackAllPatch.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.markosz.stashmanagementhelper", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.sptushonka.core")]
    [BepInDependency(AdvancedStashSortingPatch.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;

        public override void Load()
        {
            LogSource = Log;
            Il2CppInjection.RegisterAll(Assembly.GetExecutingAssembly(), Log);
            
            Settings.Init(Config);

            new UpdateItemViewPatch().Enable();
            new MergePatch().Enable();
            new TransferMaxPatch().Enable();
            new StashOnlyMovePatch().Enable();
            new StashOnlySplitPatch(nameof(ItemManipulator.SplitMax)).Enable();
            new StashOnlySplitPatch(nameof(ItemManipulator.SplitExact)).Enable();
            new StashOnlyQuickMovePatch().Enable();
            new StashOnlyRaidPatch().Enable();
            new HideoutSpendPatch(nameof(HideoutRepresentation.UpgradeZone)).Enable();
            new HideoutSpendPatch(nameof(HideoutRepresentation.StartScavCaseProduction)).Enable();
            new HideoutSpendPatch.RequestPatch(nameof(EFT.EftClientBackendSession.UpgradeZone)).Enable();
            new HideoutSpendPatch.RequestPatch(nameof(EFT.EftClientBackendSession.StartScavCaseProduction)).Enable();
            new RemoveSpentItemsPatch().Enable();
            new GetItemReferencesPatch().Enable();
            new CircleCheckCompatibilityPatch().Enable();
            new CanApplyItemPatch().Enable();
            new RepairKitStackUsePatch().Enable();
            PlaceItemTriggerPatch.EnableIfAvailable();
            new BeaconStackCanExecutePatch().Enable();
            new PlaceItemProtectPatch().Enable();
            new PlantTripwirePatch().Enable();
            new PlantTripwireDescriptorPatch().Enable();
            new ConvertOperationResultToOperationPatch().Enable();
            new SortComparatorPatch().Enable();    
            new ContainerStackPatch().Enable();
            new TopUpStackPatch().Enable();
            new SpecialSlotTransferPatch().Enable();
            new SpecialSlotStackPatch().Enable();
            new SplitDiscoveryExperiencePatch().Enable();
            new SplitLootExperiencePatch().Enable();
            
            if (HarmonyLib.AccessTools.TypeByName("MergeConsumables.Patches.ExecutePossibleAction_Patch") != null)
            {
                new MergeConsumablesPatch().Enable();
            }

            UIFixesStackAllPatch.EnableIfAvailable();
            StashManagementHelperPatch.EnableIfAvailable();

            AdvancedStashSortingPatch.EnableIfAvailable();
        }
    }
}
