using NuageReport.Core.Model;
using NuageReport.Plugin.Patches;
using UnityEngine;

namespace NuageReport.Plugin.Infrastructure;

internal sealed class PollingRecorder
{
    private float _nextPollAt;
    private string? _lastLevelName;
    private string? _lastIgnoredNonRunLevelName;
    private bool _sawRoundDirector;
    private int _lastExtractionPointsCompleted;

    public void Tick(bool force = false)
    {
        if (!force && Time.unscaledTime < _nextPollAt)
        {
            return;
        }

        _nextPollAt = Time.unscaledTime + 0.5f;
        PatchSafety.Run("PollingRecorder.Tick", Poll);
    }

    private void Poll()
    {
        string? levelName = RunLifecyclePatches.CurrentLevelName();
        if (_lastLevelName != levelName)
        {
            NuageReportPlugin.LogVerbose(
                $"Polling fallback noticed level change. level={levelName ?? "unknown"} active={NuageReportPlugin.Recorder.IsActive}");
            _lastLevelName = levelName;
        }

        RoundDirector? roundDirector = RoundDirector.instance;
        if (roundDirector == null)
        {
            if (_sawRoundDirector && NuageReportPlugin.Recorder.IsActive)
            {
                NuageReportPlugin.LogVerbose("Polling fallback saw RoundDirector disappear; ending active run.");
                NuageReportPlugin.EndRunIfActive(levelName);
            }

            _sawRoundDirector = false;
            _lastExtractionPointsCompleted = 0;
            return;
        }

        if (!RunLifecyclePatches.IsRecordableLevel(levelName))
        {
            if (_lastIgnoredNonRunLevelName != levelName)
            {
                NuageReportPlugin.LogVerbose($"Polling fallback ignored non-run level: {levelName ?? "unknown"}.");
                _lastIgnoredNonRunLevelName = levelName;
            }

            if (!string.IsNullOrWhiteSpace(levelName) && NuageReportPlugin.Recorder.IsActive)
            {
                NuageReportPlugin.LogVerbose("Polling fallback reached a non-run level while a run was active; ending the active run without using the non-run level name.");
                NuageReportPlugin.EndRunIfActive(null);
            }

            _sawRoundDirector = false;
            _lastExtractionPointsCompleted = 0;
            return;
        }

        if (!_sawRoundDirector)
        {
            _lastIgnoredNonRunLevelName = null;
            _sawRoundDirector = true;
            _lastExtractionPointsCompleted = GameAccess.IntField(roundDirector, "extractionPointsCompleted");
            NuageReportPlugin.LogVerbose(
                $"Polling fallback saw RoundDirector. level={levelName ?? "unknown"} " +
                $"physGrabObjects={Count(GameAccess.Field<System.Collections.Generic.List<PhysGrabObject>>(roundDirector, "physGrabObjects"))} " +
                $"dollarHaul={Count(roundDirector.dollarHaulList)}");
        }

        if (!NuageReportPlugin.EnsureRunActiveFromHook("PollingRecorder.RoundDirector"))
        {
            return;
        }

        NuageReportPlugin.BackfillInitialObjectsIfAvailable("PollingRecorder");
        int recordedEvents = PollValuables(roundDirector);
        recordedEvents += PollCarts();
        recordedEvents += PollCashout(roundDirector);
        if (recordedEvents > 0)
        {
            NuageReportPlugin.LogVerbose($"Polling fallback recorded {recordedEvents} new event(s). level={levelName ?? "unknown"}.");
        }

        int extractionPointsCompleted = GameAccess.IntField(roundDirector, "extractionPointsCompleted");
        if (extractionPointsCompleted > _lastExtractionPointsCompleted)
        {
            NuageReportPlugin.LogVerbose(
                $"Polling fallback noticed extraction progress. from={_lastExtractionPointsCompleted} to={extractionPointsCompleted}.");
            ValuableLifecyclePatches.RecordExtractedValuables(roundDirector);
        }

        _lastExtractionPointsCompleted = extractionPointsCompleted;
    }

    private static int PollValuables(RoundDirector roundDirector)
    {
        int recordedEvents = 0;
        System.Collections.Generic.List<PhysGrabObject>? physGrabObjects =
            GameAccess.Field<System.Collections.Generic.List<PhysGrabObject>>(roundDirector, "physGrabObjects");
        if (physGrabObjects == null)
        {
            return recordedEvents;
        }

        foreach (PhysGrabObject physGrabObject in physGrabObjects)
        {
            ValuableObject valuableObject = physGrabObject.GetComponent<ValuableObject>() ??
                                            physGrabObject.GetComponentInParent<ValuableObject>();
            ValuableRef? enemyOrb = GameObjectRefs.TryCreateEnemyOrbRef(valuableObject);
            if (enemyOrb != null)
            {
                if (NuageReportPlugin.Recorder.TryRecordOrbSpawned(enemyOrb, EnemyOrbSize(enemyOrb), RunLifecyclePatches.CurrentLevelName()))
                {
                    recordedEvents++;
                }

                continue;
            }

            ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(valuableObject);
            if (valuable == null)
            {
                continue;
            }

            if (NuageReportPlugin.Recorder.TryRecordValuableSpawned(valuable, RunLifecyclePatches.CurrentLevelName()))
            {
                recordedEvents++;
            }

            if (valuableObject != null && GameAccess.BoolField(valuableObject, "discovered"))
            {
                if (NuageReportPlugin.Recorder.TryRecordValuableDiscovered(valuable, levelName: RunLifecyclePatches.CurrentLevelName()))
                {
                    recordedEvents++;
                }
            }
        }

        return recordedEvents;
    }

    private static int PollCarts()
    {
        int recordedEvents = 0;
        PhysGrabCart[] carts = Object.FindObjectsOfType<PhysGrabCart>();

        foreach (PhysGrabCart cart in carts)
        {
            recordedEvents += CartDetectionPatches.RecordObjectsInCartFromPolling(cart);
        }

        return recordedEvents;
    }

    private static int PollCashout(RoundDirector roundDirector)
    {
        int recordedEvents = 0;
        if (roundDirector.dollarHaulList == null || roundDirector.dollarHaulList.Count == 0)
        {
            return recordedEvents;
        }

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
                if (NuageReportPlugin.Recorder.TryRecordOrbExtracted(enemyOrb, EnemyOrbSize(enemyOrb), RunLifecyclePatches.CurrentLevelName()))
                {
                    recordedEvents++;
                }

                continue;
            }

            PhysGrabObject physGrabObject = GameObjectRefs.ValuablePhysGrabObject(valuableObject);
            PlayerRef? player = GameObjectRefs.TryCreatePlayerRef(physGrabObject);
            ValuableRef? valuable = GameObjectRefs.TryCreateValuableRef(valuableObject);
            if (valuable == null)
            {
                continue;
            }

            if (NuageReportPlugin.Recorder.TryRecordFirstCarted(
                    valuable,
                    player,
                    player == null ? ConfidenceLevel.High : ConfidenceLevel.Medium,
                    RunLifecyclePatches.CurrentLevelName()))
            {
                recordedEvents++;
            }
        }

        return recordedEvents;
    }

    private static int Count<T>(System.Collections.Generic.ICollection<T>? collection)
    {
        return collection == null ? 0 : collection.Count;
    }

    private static string? EnemyOrbSize(ValuableRef valuable)
    {
        const string marker = "Enemy Valuable - ";
        return valuable.Name.StartsWith(marker, System.StringComparison.OrdinalIgnoreCase)
            ? valuable.Name.Substring(marker.Length).Trim()
            : null;
    }
}
