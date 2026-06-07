using System;
using HarmonyLib;
using NuageReport.Plugin.Infrastructure;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch]
internal static class RunLifecyclePatches
{
    [HarmonyPatch(typeof(RoundDirector), "StartRoundLogic")]
    [HarmonyPostfix]
    private static void RoundStarted(RoundDirector __instance, int value)
    {
        PatchSafety.Run("RoundDirector.StartRoundLogic", () => RoundStartedUnsafe(__instance, value));
    }

    private static void RoundStartedUnsafe(RoundDirector __instance, int value)
    {
        PatchSafety.LogHookHit("RoundDirector.StartRoundLogic", $"value={value}", 10);
        string? levelName = CurrentLevelName();
        if (!NuageReportPlugin.CanRecord || !IsRecordableLevel(levelName))
        {
            return;
        }

        NuageReportPlugin.StartRunIfNeeded(levelName);
        NuageReportPlugin.BackfillInitialObjectsIfAvailable("RoundDirector.StartRoundLogic");
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.ChangeLevel))]
    [HarmonyPrefix]
    private static void LevelChanging(RunManager __instance, RunManager.ChangeLevelType _changeLevelType)
    {
        PatchSafety.Run("RunManager.ChangeLevel", () => LevelChangingUnsafe(__instance, _changeLevelType));
    }

    private static void LevelChangingUnsafe(RunManager __instance, RunManager.ChangeLevelType _changeLevelType)
    {
        PatchSafety.LogHookHit("RunManager.ChangeLevel", $"type={_changeLevelType} active={NuageReportPlugin.Recorder.IsActive}", 10);
        if (!NuageReportPlugin.Recorder.IsActive || _changeLevelType == RunManager.ChangeLevelType.RunLevel)
        {
            return;
        }

        if (RoundDirector.instance != null)
        {
            ValuableLifecyclePatches.RecordExtractedValuables(RoundDirector.instance);
        }

        string? levelName = __instance?.levelCurrent != null ? __instance.levelCurrent.name : CurrentLevelName();
        NuageReportPlugin.EndRunIfActive(levelName);
    }

    internal static string? CurrentLevelName()
    {
        return PatchSafety.Try(
            "RunLifecyclePatches.CurrentLevelName",
            () => RunManager.instance?.levelCurrent != null ? RunManager.instance.levelCurrent.name : null,
            null);
    }

    internal static bool IsRecordableLevel(string? levelName)
    {
        if (string.IsNullOrWhiteSpace(levelName))
        {
            return false;
        }

        string normalized = levelName.Trim();
        if (normalized.IndexOf("Lobby", StringComparison.OrdinalIgnoreCase) >= 0 ||
            normalized.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0 ||
            normalized.IndexOf("Splash", StringComparison.OrdinalIgnoreCase) >= 0 ||
            normalized.IndexOf("Menu", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return false;
        }

        return normalized.StartsWith("Level - ", StringComparison.OrdinalIgnoreCase);
    }
}
