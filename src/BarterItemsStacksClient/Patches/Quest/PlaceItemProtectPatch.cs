using Comfort.Common;
using Diz.LanguageExtensions;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using Il2CppSystem.Collections;
using System.Reflection;
using UnityEngine;

namespace BarterItemsStacksClient.Patches.Quest
{
    public class PlaceItemProtectPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player.PlayerInventoryController), nameof(Player.PlayerInventoryController.SetupItem));
        }

        [PatchPrefix]
        public static bool Prefix(Player.PlayerInventoryController __instance,
            Item item, string zone, Vector3 position, Quaternion rotation, float setupTime, Callback callback)
        {
            if (item is null or StackableItem || item.StackObjectsCount <= 1) return true;

            void Complete(IResult result)
            {
                if (!result.Succeed)
                {
                    Plugin.LogSource.LogWarning(
                        $"Beacon placement failed for {item.TemplateId} in {zone}: {result.Error}");
                }
                
                callback?.Invoke(result);
            }

            if (!Singleton<IGameLevel>.Instantiated)
            {
                Complete(new FailedResult("Game level unavailable", 0));
                return false;
            }

            OperationResult<ISyncOperationResult> removeOne = InteractionsHandlerClassExtensions.RemoveOneFromStack(item, __instance);
            
            if (removeOne.Failed)
            {
                Complete(removeOne.ToResult());
                return false;
            }

            __instance.TryRunNetworkTransaction(removeOne, result =>
            {
                if (result.Succeed)
                {
                    try
                    {
                        if (!new BeaconArm(__instance.Player, item, zone, position, rotation).Start(setupTime))
                        {
                            result = new FailedResult("Could not place beacon in the game world", 0);
                        }
                    }
                    catch (System.Exception exception)
                    {
                        Plugin.LogSource.LogError(exception);
                        result = new FailedResult(exception.Message, 0);
                    }
                }
                Complete(result);
            });

            return false;
        }

        private class BeaconArm(Player player, Item stackItem, string zone, Vector3 position, Quaternion rotation)
        {
            private Item _beacon;
            private IEnumerator _timer;

            public bool Start(float setupTime)
            {
                if (!Singleton<IGameLevel>.Instantiated || player == null) return false;
                
                _beacon = stackItem.CloneItem(player.InventoryController);
                _beacon.StackObjectsCount = 1;
                IGameLevel level = Singleton<IGameLevel>.Instance;
                
                if (level.SetupItem(_beacon, player, position, rotation) == null) return false;
                
                try
                {
                    level.OnLootItemDestroyed += OnLootItemDestroyed;
                    _timer = StaticManager.Instance.StartBehaviourTimer(setupTime, (System.Action)OnCompleted);
                    return _timer != null;
                }
                finally
                {
                    if (_timer == null)
                    {
                        level.OnLootItemDestroyed -= OnLootItemDestroyed;
                        level.DestroyLoot(_beacon.Id);
                    }
                }
            }

            private void OnCompleted()
            {
                if (Singleton<IGameLevel>.Instantiated)
                {
                    Singleton<IGameLevel>.Instance.DestroyLoot(_beacon.Id);
                }
                
                if (player != null)
                {
                    player.PlantItemLocalOnly(_beacon, zone);
                    player.UpdateInteractionCast();
                }
            }

            private void OnLootItemDestroyed(IKillable killable)
            {
                if (killable is LootItem lootItem && _beacon.Id.Equals(lootItem.ItemId))
                {
                    StaticManager.Instance.StopBehaviourTimer(ref _timer);
                    
                    if (Singleton<IGameLevel>.Instantiated)
                    {
                        Singleton<IGameLevel>.Instance.OnLootItemDestroyed -= OnLootItemDestroyed;
                    }
                    
                    IPlayer lastOwner = lootItem.LastOwner;
                    
                    if (lastOwner != null && 
                        lastOwner.ProfileId == GamePlayerOwner.MyPlayer.ProfileId && 
                        MonoBehaviourSingleton<GameUI>.Instantiated)
                    {
                        MonoBehaviourSingleton<GameUI>.Instance.BattleUiPanelExtraction.Close();
                    }
                }
            }
        }
    }
}
