using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace BarterItemsStacksClient.Patches.UIGridItemView
{
    internal class UpdateItemViewPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GridItemView), nameof(GridItemView.SetItemValue));
        }

        [PatchPostfix]
        public static void Postfix(GridItemView __instance)
        {
            Item item = __instance.Item;
            if (item is null or StackableItem) return;

            int currentStack = item.StackObjectsCount;
            string newValue = __instance.CurrentItemValue;

            if (currentStack < 2 || string.IsNullOrEmpty(newValue) || CheckSlash(newValue) == 0)
                return;

            __instance.CurrentItemValue = $"<color=#b6c1c7>{currentStack}</color>\n{newValue}";
        }

        private static int CheckSlash(string s)
        {
            bool inTag = false;
            int count = 0;

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];

                if (c == '<') { inTag = true; continue; }
                if (inTag)
                {
                    if (c == '>') inTag = false;
                    continue;
                }

                if (c == '/') count++;
            }

            return count;
        }
    }
}
