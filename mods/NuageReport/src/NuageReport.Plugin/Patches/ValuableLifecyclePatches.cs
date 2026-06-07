using System.Collections.Generic;
using HarmonyLib;
using NuageReport.Core.Model;
using NuageReport.Plugin.Infrastructure;
using UnityEngine;

namespace NuageReport.Plugin.Patches;

[HarmonyPatch]
internal static class ValuableLifecyclePatches
{
    private static readonly Dictionary<string, CashoutCandidate> PendingCashoutValuables =
        new Dictionary<string, CashoutCandidate>(System.StringComparer.Ordinal);

    [HarmonyPatch(typeof(RoundDirector), nameof(RoundDirector.PhysGrabObjectAdd))]
    [HarmonyPostfix]
    private static void PhysGrabObjectAdded(PhysGrabObject _physGrabObject)
    {
        RecordPhysGrabObject(_physGrabObject);
    }

    [HarmonyPatch(typeof(ValuableObject), nameof(ValuableObject.DollarValueSetLogic))]
    [HarmonyPostfix]
    private static void ValuableValueSet(ValuableObject __instance)
    {
        PatchSafety.Run("ValuableObject.DollarValueSetLogic", () => ValuableValueSetUnsafe(__instance));
    }

    private static void ValuableValueSetUnsafe(ValuableObject __instance)
    {
        PatchSafety.LogHookHit("ValuableObject.DollarValueSetLogic", $"active={NuageReportPlugin.Recorder.IsActive}", 10);
        if (!CanRecordActive() || __instance == null)
        {
            return;
        }

        ValuableRef? enemyOrb = GameObjectRefs.TryCreateEnemyOrbRef(__instance);
        if (enemyOrb != null)
        {
            NuageReportPlugin.Recorder.TryRecordOrbSpawned(enemyOrb, EnemyOrbSize(enemyOrb), RunLifecyclePatches.CurrentLevelName());
            return;
        }

        ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(__instance);
        if (valuable != null)
        {
            NuageReportPlugin.Recorder.TryRecordValuableSpawned(valuable, RunLifecyclePatches.CurrentLevelName());
        }
    }

    [HarmonyPatch(typeof(ValuableObject), nameof(ValuableObject.Discover))]
    [HarmonyPostfix]
    private static void ValuableDiscovered(ValuableObject __instance, bool __result)
    {
        PatchSafety.Run("ValuableObject.Discover", () => ValuableDiscoveredUnsafe(__instance, __result));
    }

    private static void ValuableDiscoveredUnsafe(ValuableObject __instance, bool __result)
    {
        if (!__result || __instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit("ValuableObject.Discover", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("ValuableObject.Discover"))
        {
            return;
        }

        ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(__instance);
        if (valuable != null)
        {
            NuageReportPlugin.Recorder.TryRecordValuableDiscovered(valuable, levelName: RunLifecyclePatches.CurrentLevelName());
        }
    }

    [HarmonyPatch(typeof(RoundDirector), nameof(RoundDirector.ExtractionCompleted))]
    [HarmonyPrefix]
    private static void ExtractionCompleted(RoundDirector __instance)
    {
        PatchSafety.Run("RoundDirector.ExtractionCompleted", () => RecordExtractedValuables(__instance));
    }

    [HarmonyPatch(typeof(ValuableObject), "AddToDollarHaulList")]
    [HarmonyPostfix]
    private static void ValuableEnteredCashoutZone(ValuableObject __instance)
    {
        PatchSafety.Run("ValuableObject.AddToDollarHaulList", () => ValuableEnteredCashoutZoneUnsafe(__instance));
    }

    private static void ValuableEnteredCashoutZoneUnsafe(ValuableObject __instance)
    {
        if (__instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit("ValuableObject.AddToDollarHaulList", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("ValuableObject.AddToDollarHaulList"))
        {
            return;
        }

        ValuableRef? enemyOrb = GameObjectRefs.TryCreateEnemyOrbRef(__instance);
        if (enemyOrb != null)
        {
            PendingCashoutValuables[enemyOrb.RuntimeId] = new CashoutCandidate(enemyOrb, null, CashoutCandidateKind.EnemyOrb);
            return;
        }

        ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(__instance);
        if (valuable == null)
        {
            return;
        }

        PhysGrabObject physGrabObject = GameObjectRefs.ValuablePhysGrabObject(__instance);
        PlayerRef? player = GameObjectRefs.TryCreatePlayerRef(physGrabObject);
        NuageReportPlugin.Recorder.TryRecordFirstCarted(
            valuable,
            player,
            player == null ? ConfidenceLevel.High : ConfidenceLevel.Medium,
            RunLifecyclePatches.CurrentLevelName());
        PendingCashoutValuables[valuable.RuntimeId] = new CashoutCandidate(valuable, player, CashoutCandidateKind.Valuable);
    }

    [HarmonyPatch(typeof(ValuableObject), "RemoveFromDollarHaulList")]
    [HarmonyPostfix]
    private static void ValuableLeftCashoutZone(ValuableObject __instance)
    {
        PatchSafety.Run("ValuableObject.RemoveFromDollarHaulList", () => ValuableLeftCashoutZoneUnsafe(__instance));
    }

    private static void ValuableLeftCashoutZoneUnsafe(ValuableObject __instance)
    {
        if (__instance == null)
        {
            return;
        }

        ValuableRef? cachedRef = GameObjectRefs.TryCreateEnemyOrbRef(__instance) ??
                                  GameObjectRefs.TryCreateValuableRef(__instance);
        if (cachedRef != null)
        {
            PendingCashoutValuables.Remove(cachedRef.RuntimeId);
        }
    }

    [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), "Break")]
    [HarmonyPostfix]
    private static void ValuableDamaged(PhysGrabObjectImpactDetector __instance, float valueLost)
    {
        PatchSafety.Run("PhysGrabObjectImpactDetector.Break", () => ValuableDamagedUnsafe(__instance, valueLost));
    }

    private static void ValuableDamagedUnsafe(PhysGrabObjectImpactDetector __instance, float valueLost)
    {
        if (__instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit("PhysGrabObjectImpactDetector.Break", $"valueLost={valueLost:0.###} active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("PhysGrabObjectImpactDetector.Break"))
        {
            return;
        }

        ValuableObject valuableObject = __instance.GetComponent<ValuableObject>() ?? __instance.GetComponentInParent<ValuableObject>();
        if (valuableObject == null)
        {
            return;
        }

        ValuableRef valuable = GameObjectRefs.CreateValuableRef(valuableObject);
        if (!GameObjectRefs.IsEnemyOrbValuable(valuableObject))
        {
            NuageReportPlugin.Recorder.RecordValuableDamaged(
                valuable,
                Mathf.RoundToInt(valueLost),
                RunLifecyclePatches.CurrentLevelName());
        }
    }

    [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), nameof(PhysGrabObjectImpactDetector.DestroyObject))]
    [HarmonyPostfix]
    private static void ValuableDestroyed(PhysGrabObjectImpactDetector __instance)
    {
        PatchSafety.Run("PhysGrabObjectImpactDetector.DestroyObject", () => ValuableDestroyedUnsafe(__instance));
    }

    private static void ValuableDestroyedUnsafe(PhysGrabObjectImpactDetector __instance)
    {
        if (__instance == null)
        {
            return;
        }

        PatchSafety.LogHookHit("PhysGrabObjectImpactDetector.DestroyObject", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("PhysGrabObjectImpactDetector.DestroyObject"))
        {
            return;
        }

        ValuableObject valuableObject = __instance.GetComponent<ValuableObject>() ?? __instance.GetComponentInParent<ValuableObject>();
        if (valuableObject == null)
        {
            return;
        }

        if (GameObjectRefs.IsEnemyOrbValuable(valuableObject))
        {
            ValuableRef enemyOrb = GameObjectRefs.CreateValuableOriginalValueRef(valuableObject);
            NuageReportPlugin.Recorder.TryRecordOrbDestroyed(enemyOrb, EnemyOrbSize(enemyOrb), RunLifecyclePatches.CurrentLevelName());
            return;
        }

        ValuableRef valuable = GameObjectRefs.CreateValuableRef(valuableObject);
        NuageReportPlugin.Recorder.TryRecordValuableDestroyed(valuable, RunLifecyclePatches.CurrentLevelName());
    }

    internal static bool RecordPhysGrabObject(PhysGrabObject? physGrabObject)
    {
        return PatchSafety.Try("RoundDirector.PhysGrabObjectAdd", () => RecordPhysGrabObjectUnsafe(physGrabObject), false);
    }

    private static bool RecordPhysGrabObjectUnsafe(PhysGrabObject? physGrabObject)
    {
        if (!CanRecordActive())
        {
            return false;
        }

        ValuableObject? valuableObject = physGrabObject == null
            ? null
            : physGrabObject.GetComponent<ValuableObject>() ?? physGrabObject.GetComponentInParent<ValuableObject>();
        ValuableRef? enemyOrb = GameObjectRefs.TryCreateEnemyOrbRef(valuableObject);
        if (enemyOrb != null)
        {
            return NuageReportPlugin.Recorder.TryRecordOrbSpawned(enemyOrb, EnemyOrbSize(enemyOrb), RunLifecyclePatches.CurrentLevelName());
        }

        ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(physGrabObject);
        if (valuable != null)
        {
            return NuageReportPlugin.Recorder.TryRecordValuableSpawned(valuable, RunLifecyclePatches.CurrentLevelName());
        }

        return false;
    }

    internal static void RecordExtractedValuables(RoundDirector? roundDirector)
    {
        PatchSafety.Run("RecordExtractedValuables", () => RecordExtractedValuablesUnsafe(roundDirector));
    }

    private static void RecordExtractedValuablesUnsafe(RoundDirector? roundDirector)
    {
        PatchSafety.LogHookHit("RecordExtractedValuables", $"active={NuageReportPlugin.Recorder.IsActive}", 20);
        if (!NuageReportPlugin.EnsureRunActiveFromHook("RecordExtractedValuables") || roundDirector?.dollarHaulList == null)
        {
            return;
        }

        HashSet<string> extractedRuntimeIds = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (GameObject dollarHaul in roundDirector.dollarHaulList)
        {
            if (dollarHaul == null)
            {
                continue;
            }

            ValuableObject valuableObject = dollarHaul.GetComponent<ValuableObject>();
            if (valuableObject == null)
            {
                continue;
            }

            ValuableRef? enemyOrb = GameObjectRefs.TryCreateEnemyOrbRef(valuableObject);
            if (enemyOrb != null)
            {
                extractedRuntimeIds.Add(enemyOrb.RuntimeId);
                NuageReportPlugin.Recorder.TryRecordOrbExtracted(
                    enemyOrb,
                    EnemyOrbSize(enemyOrb),
                    RunLifecyclePatches.CurrentLevelName());
                continue;
            }

            PhysGrabObject physGrabObject = GameObjectRefs.ValuablePhysGrabObject(valuableObject);
            PlayerRef? player = GameObjectRefs.TryCreatePlayerRef(physGrabObject);
            ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(valuableObject);
            if (valuable == null)
            {
                continue;
            }

            extractedRuntimeIds.Add(valuable.RuntimeId);
            NuageReportPlugin.Recorder.TryRecordValuableExtracted(
                valuable,
                player,
                player == null ? ConfidenceLevel.High : ConfidenceLevel.Medium,
                RunLifecyclePatches.CurrentLevelName());
        }

        foreach (KeyValuePair<string, CashoutCandidate> candidate in PendingCashoutValuables)
        {
            if (extractedRuntimeIds.Contains(candidate.Key))
            {
                continue;
            }

            if (candidate.Value.Kind == CashoutCandidateKind.EnemyOrb)
            {
                NuageReportPlugin.Recorder.TryRecordOrbExtracted(
                    candidate.Value.Valuable,
                    EnemyOrbSize(candidate.Value.Valuable),
                    RunLifecyclePatches.CurrentLevelName());
            }
            else
            {
                NuageReportPlugin.Recorder.TryRecordValuableExtracted(
                    candidate.Value.Valuable,
                    candidate.Value.Player,
                    candidate.Value.Player == null ? ConfidenceLevel.High : ConfidenceLevel.Medium,
                    RunLifecyclePatches.CurrentLevelName());
            }
        }

        PendingCashoutValuables.Clear();
    }

    private static bool CanRecordActive()
    {
        return NuageReportPlugin.CanRecord && NuageReportPlugin.Recorder.IsActive;
    }

    private static string? EnemyOrbSize(ValuableRef valuable)
    {
        string marker = "Enemy Valuable - ";
        return valuable.Name.StartsWith(marker, System.StringComparison.OrdinalIgnoreCase)
            ? valuable.Name.Substring(marker.Length).Trim()
            : null;
    }

    private enum CashoutCandidateKind
    {
        Valuable,
        EnemyOrb
    }

    private readonly struct CashoutCandidate
    {
        public CashoutCandidate(ValuableRef valuable, PlayerRef? player, CashoutCandidateKind kind)
        {
            Valuable = valuable;
            Player = player;
            Kind = kind;
        }

        public ValuableRef Valuable { get; }

        public PlayerRef? Player { get; }

        public CashoutCandidateKind Kind { get; }
    }
}
