using HarmonyLib;
using NuageReport.Core.Model;
using NuageReport.Plugin.Infrastructure;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch]
internal static class CosmeticObjectLifecyclePatches
{
    [HarmonyPatch(typeof(CosmeticWorldObject), "Start")]
    [HarmonyPostfix]
    private static void CosmeticObjectStarted(CosmeticWorldObject __instance)
    {
        RecordCosmeticObjectExisting(__instance);
    }

    [HarmonyPatch(typeof(CosmeticWorldObject), "ExtractRPC")]
    [HarmonyPostfix]
    private static void CosmeticObjectExtracted(CosmeticWorldObject __instance)
    {
        PatchSafety.Run("CosmeticWorldObject.ExtractRPC", () => RecordCosmeticObjectFound(__instance));
    }

    internal static bool RecordCosmeticObjectExisting(CosmeticWorldObject? cosmeticObject)
    {
        return PatchSafety.Try("CosmeticWorldObject.Start", () => RecordCosmeticObjectExistingUnsafe(cosmeticObject), false);
    }

    private static bool RecordCosmeticObjectExistingUnsafe(CosmeticWorldObject? cosmeticObject)
    {
        if (!CanRecordActive() || cosmeticObject == null)
        {
            return false;
        }

        return NuageReportPlugin.Recorder.TryRecordCosmeticObjectExisting(
            GameObjectRefs.CreateCosmeticObjectRef(cosmeticObject),
            GameAccess.EnumText(cosmeticObject, "rarity"),
            RunLifecyclePatches.CurrentLevelName());
    }

    private static void RecordCosmeticObjectFound(CosmeticWorldObject cosmeticObject)
    {
        if (cosmeticObject == null || !GameAccess.BoolField(cosmeticObject, "inExtraction"))
        {
            return;
        }

        PatchSafety.LogHookHit("CosmeticWorldObject.ExtractRPC", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("CosmeticWorldObject.ExtractRPC"))
        {
            return;
        }

        NuageReportPlugin.Recorder.TryRecordCosmeticObjectFound(
            GameObjectRefs.CreateCosmeticObjectRef(cosmeticObject),
            GameAccess.EnumText(cosmeticObject, "rarity"),
            RunLifecyclePatches.CurrentLevelName());
    }

    private static bool CanRecordActive()
    {
        return NuageReportPlugin.CanRecord && NuageReportPlugin.Recorder.IsActive;
    }
}
