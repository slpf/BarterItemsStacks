using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Hideout;
using HarmonyLib;
using Il2CppSystem.Threading.Tasks;
using SPTushonka.Reflection.Patching;

namespace BarterItemsStacksClient.Patches.Hideout;

internal class HideoutSpendPatch(string method) : ModulePatch(nameof(HideoutSpendPatch) + "." + method)
{
    [ThreadStatic]
    private static (nint Hideout, nint Session, string Error) _current;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HideoutRepresentation), method);
    }

    [PatchPrefix]
    private static void Prefix(HideoutRepresentation __instance, out (nint, nint, string) __state)
    {
        __state = _current;
        _current = (__instance.Pointer, __instance._session?.Pointer ?? 0, null);
    }

    [PatchFinalizer]
    private static void Finalizer((nint, nint, string) __state)
    {
        _current = __state;
    }

    internal static void Fail(HideoutRepresentation hideout, string error)
    {
        if (_current.Hideout == hideout.Pointer) _current.Error = error;
        Plugin.LogSource.LogError(error);
    }

    internal class RequestPatch(string method) : ModulePatch(nameof(HideoutSpendPatch) + ".Request." + method)
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EftClientBackendSession), method);
        }

        [PatchPrefix]
        private static bool Prefix(EftClientBackendSession __instance, ref Task<IResult> __result)
        {
            if (_current.Error == null || _current.Session != __instance.Pointer) return true;

            __result = new FailedResult(_current.Error, 0).Task;
            return false;
        }
    }
}
