using System.Linq;
using System.Reflection;
using EFT.Hideout;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Hideout;

internal class GetItemReferencesPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HideoutRepresentation), nameof(HideoutRepresentation.GetItemReferences));
    }

    [PatchPostfix]
    public static void Postfix(Il2CppReferenceArray<ItemRequirement> requirements, List<HideoutItemReference> __result)
    {
        if (__result == null || !__result.Any(r => r.Item is { StackObjectsCount: > 1 } and not StackableItem))
            return;

        var remaining = requirements.Where(r => r.IntCount > 0)
            .GroupBy(r => (r.TemplateId, r is ToolRequirement))
            .ToDictionary(g => g.Key, g => g.Sum(r => r.IntCount));

        for (int i = 0; i < __result.Count; i++)
        {
            var reference = __result[i];
            if (reference.Item is null or StackableItem) continue;

            var key = (reference.TemplateId, reference.IsTool);
            if (!remaining.TryGetValue(key, out int needed)) continue;

            int available = reference.Item.StackObjectsCount;
            int count = System.Math.Min(needed, available);
            if (count <= 0)
            {
                __result.RemoveAt(i--);
                continue;
            }

            remaining[key] = needed - count;
            reference.Count = count;
            reference.RemoveReferenceItem = count == available;
            __result[i] = reference;
        }
    }
}
