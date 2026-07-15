using HarmonyLib;
using NuageReport.Plugin.Infrastructure;
using UnityEngine.InputSystem;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch]
internal static class InputManagerPatches
{
    [HarmonyPatch(typeof(InputManager), nameof(InputManager.KeyDown))]
    [HarmonyPrefix]
    private static bool KeyDownPrefix(InputManager __instance, InputKey key, ref bool __result)
    {
        bool shouldConsume = PatchSafety.Try(
            "InputManager.KeyDown prefix",
            () =>
            {
                if (key != InputKey.Menu || !MenuActionWasPressedThisFrame(__instance))
                {
                    return false;
                }

                return NuageReportPlugin.ReportUi != null &&
                       NuageReportPlugin.ReportUi.TryConsumeEscapeMenuInput("InputManager.KeyDown");
            },
            false);

        if (!shouldConsume)
        {
            return true;
        }

        __result = false;
        return false;
    }

    private static bool MenuActionWasPressedThisFrame(InputManager inputManager)
    {
        if (inputManager == null)
        {
            return false;
        }

        InputAction action = inputManager.GetAction(InputKey.Menu);
        return action != null && action.WasPressedThisFrame();
    }
}
