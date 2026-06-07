using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using NuageReport.Core.Model;
using NuageReport.Core.Recording;
using NuageReport.Plugin.Config;
using NuageReport.Plugin.Infrastructure;
using NuageReport.Plugin.Networking;
using NuageReport.Plugin.Patches;
using NuageReport.Plugin.Reports;
using NuageReport.Plugin.UI;
using UnityEngine;

namespace NuageReport.Plugin;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class NuageReportPlugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.theohay.nuagereport";
    public const string PluginName = "NuageReport";
    public const string PluginVersion = "1.0.0";
    private const float InitialReportCatchupDelaySeconds = 3f;
    private const float ReportCatchupIntervalSeconds = 2f;

    private Harmony? _harmony;
    private static bool _initialObjectBackfillDone;
    private static readonly PollingRecorder SharedPollingRecorder = new PollingRecorder();
    private static readonly ReportSnapshotFactory SnapshotFactory = new ReportSnapshotFactory();
    private static GameObject? _runnerObject;
    private static float _nextLiveReportSyncAt;
    private static float _nextReportCatchupRequestAt;
    private static string? _lastLiveReportRunId;
    private static int _lastLiveReportVersionPublished = -1;
    private bool _isQuitting;

    internal static ManualLogSource Log { get; private set; } = null!;

    internal static RunRecorder Recorder { get; private set; } = null!;

    internal static ReportExporter Exporter { get; private set; } = null!;

    internal static ReportSyncService? ReportSync { get; private set; }

    internal static ReportUiController? ReportUi { get; private set; }

    internal static bool CanRecord => PatchSafety.Try(
        "NuageReport Plugin.CanRecord",
        () =>
            PluginConfig.Instance.EnableRecording != null &&
            PluginConfig.Instance.IsModActive() &&
            HostAuthority.IsAuthoritativeHost(),
        false);

    private void Awake()
    {
        Log = Logger;
        DontDestroyOnLoad(gameObject);
        PluginConfig.Instance.Bind(Config);
        PluginPaths.Initialize(PluginName);
        Recorder = new RunRecorder(new NuageReport.Core.Recording.SystemClock());
        Recorder.EventRecorded += LogRecordedEvent;
        Exporter = new ReportExporter();
        ReportSync = new ReportSyncService();
        ReportUi = new ReportUiController(ReportSync, CreateLiveReportSnapshot);
        ReportSync.FinalReportReceived += HandleFinalReportReceived;
        ReportSync.LiveReportReceived += HandleLiveReportReceived;
        ReportUi.Initialize();

        _harmony = new Harmony(PluginGuid);
        WriteStartupMarker();
        InstallPatchFamilies();

        Log.LogInfo(
            $"{PluginName} {PluginVersion} loaded. " +
            $"Recording={PluginConfig.Instance.EnableRecording.Value}, " +
            $"JsonOutput={PluginConfig.Instance.EnableJsonOutput.Value}, " +
            $"RecordingAuthority=Host, " +
            $"LiveReport={PluginConfig.Instance.IsLiveReportEnabled()}, " +
            $"ShareReports={PluginConfig.Instance.ShouldShareReports()}, " +
            $"VerboseLogging={PluginConfig.Instance.ShouldLogVerbose()}, " +
            $"LogHookHits={PluginConfig.Instance.LogHookHits.Value}, " +
            $"LogRecordedEvents={PluginConfig.Instance.LogRecordedEvents.Value}, " +
            $"CartConfirmation={PluginConfig.Instance.CartConfirmationSeconds.Value:0.###}s, " +
            $"LiveReportSyncInterval={EffectiveLiveReportSyncIntervalSeconds():0.###}s, " +
            $"ReportMenuKeybind={PluginConfig.Instance.EffectiveReportMenuShortcut()}, " +
            $"Reports path: {PluginPaths.ReportsDirectory}");

        CreatePollingRunner();
        StartCoroutine(PollingLoop());
        LogVerbose("Polling coroutine requested from Awake.");
    }

    private void CreatePollingRunner()
    {
        try
        {
            if (_runnerObject != null)
            {
                LogVerbose("NuageReport polling runner already exists.");
                return;
            }

            _runnerObject = new GameObject("NuageReport Polling Runner");
            _runnerObject.AddComponent<PollingRunner>();
            LogVerbose("NuageReport polling runner GameObject created.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to create NuageReport polling runner: {ex}");
        }
    }

    private void OnEnable()
    {
        LogVerbose("NuageReport OnEnable reached.");
    }

    private void Start()
    {
        LogVerbose("NuageReport Start reached.");
    }

    private void InstallPatchFamilies()
    {
        if (_harmony == null)
        {
            return;
        }

        Type[] patchTypes =
        {
            typeof(RunLifecyclePatches),
            typeof(ValuableLifecyclePatches),
            typeof(CosmeticObjectLifecyclePatches),
            typeof(CartDetectionPatches),
            typeof(DamagePatches),
            typeof(InputManagerPatches)
        };

        int installed = 0;
        foreach (Type patchType in patchTypes)
        {
            string familyName = patchType.Name;
            try
            {
                int before = CountInstalledPatches();
                _harmony.PatchAll(patchType);
                int after = CountInstalledPatches();
                installed++;
                Log.LogInfo($"Installed patch family: {familyName} ({after - before} patch methods, {after} total owned patch methods).");
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to install patch family '{familyName}'. Other patch families will still be attempted. {ex}");
            }
        }

        Log.LogInfo($"Installed {installed}/{patchTypes.Length} NuageReport patch families.");
    }

    private static void WriteStartupMarker()
    {
        try
        {
            Directory.CreateDirectory(PluginPaths.RootDirectory);
            File.WriteAllText(
                PluginPaths.StartupMarkerPath,
                $"{PluginName} {PluginVersion} reached Awake at {DateTimeOffset.UtcNow:O}.{Environment.NewLine}" +
                $"JSON output enabled: {PluginConfig.Instance.EnableJsonOutput.Value}{Environment.NewLine}" +
                $"Reports path: {PluginPaths.ReportsDirectory}{Environment.NewLine}");
        }
        catch (Exception ex)
        {
            Log?.LogWarning($"Failed to write startup marker: {ex}");
        }
    }

    private void OnDestroy()
    {
        Log?.LogWarning($"NuageReport OnDestroy reached. isQuitting={_isQuitting}. Keeping patches/runner alive unless the app is quitting.");
        if (!_isQuitting)
        {
            CreatePollingRunner();
            return;
        }

        try
        {
            RunRecorder? recorder = Recorder;
            if (recorder != null && recorder.IsActive)
            {
                EndRunIfActive(null);
            }

            if (recorder != null)
            {
                recorder.EventRecorded -= LogRecordedEvent;
            }

            if (ReportSync != null)
            {
                ReportSync.FinalReportReceived -= HandleFinalReportReceived;
                ReportSync.LiveReportReceived -= HandleLiveReportReceived;
                ReportSync.Dispose();
            }

            if (_runnerObject != null)
            {
                Destroy(_runnerObject);
                _runnerObject = null;
            }

            _harmony?.UnpatchSelf();
        }
        catch (Exception ex)
        {
            Log?.LogWarning($"Failed to unpatch Harmony cleanly: {ex}");
        }
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
        LogVerbose("NuageReport OnApplicationQuit reached.");
    }

    private void Update()
    {
        TickSurvivingSystems("Plugin.Update");
    }

    private void OnGUI()
    {
        Event current = Event.current;
        if (!PluginConfig.Instance.IsModActive() ||
            current == null ||
            current.type != EventType.KeyDown)
        {
            return;
        }

        if (ReportUi != null && ReportUi.HandleKeyEvent(current.keyCode, "Plugin.OnGUI"))
        {
            current.Use();
        }
    }

    internal static void TickSurvivingSystems(string source, bool forcePoll = false)
    {
        PatchSafety.LogHookHit("NuageReport TickSurvivingSystems", source, 3);
        if (!PluginConfig.Instance.IsModActive())
        {
            ReportUi?.Deactivate();
            ReportSync?.Dispose();
            return;
        }

        ReportUi?.Tick(source);
        EnsureReportSyncSubscribedIfSafe();
        RequestReportCatchupIfDue();
        PublishLiveReportIfDue();
        SharedPollingRecorder.Tick(forcePoll);
    }

    private static void EnsureReportSyncSubscribedIfSafe()
    {
        if (ReportSync == null ||
            !PluginConfig.Instance.ShouldShareReports())
        {
            return;
        }

        string? levelName = RunLifecyclePatches.CurrentLevelName();
        if (!RunLifecyclePatches.IsRecordableLevel(levelName))
        {
            return;
        }

        ReportSync.EnsureSubscribed();
    }

    private static void PublishLiveReportIfDue()
    {
        if (ReportSync == null ||
            !PluginConfig.Instance.ShouldShareLiveReport() ||
            !Recorder.IsActive ||
            !ReportSync.IsRoomReady ||
            !CanRecord ||
            !HostAuthority.IsAuthoritativeHost())
        {
            return;
        }

        float interval = EffectiveLiveReportSyncIntervalSeconds();
        if (Time.unscaledTime < _nextLiveReportSyncAt)
        {
            return;
        }

        string? activeRunId = Recorder.ActiveRunId;
        int eventVersion = Recorder.EventVersion;
        if (_lastLiveReportRunId == activeRunId && _lastLiveReportVersionPublished == eventVersion)
        {
            _nextLiveReportSyncAt = Time.unscaledTime + interval;
            return;
        }

        _nextLiveReportSyncAt = Time.unscaledTime + interval;
        ReportSnapshot? snapshot = CreateLiveReportSnapshot();
        if (snapshot != null)
        {
            ReportSync.PublishLiveReport(snapshot);
            _lastLiveReportRunId = activeRunId;
            _lastLiveReportVersionPublished = eventVersion;
        }
    }

    private static void RequestReportCatchupIfDue()
    {
        if (ReportSync == null ||
            !PluginConfig.Instance.ShouldShareReports())
        {
            return;
        }

        string? levelName = RunLifecyclePatches.CurrentLevelName();
        if (!RunLifecyclePatches.IsRecordableLevel(levelName) ||
            !ReportSync.IsRoomReady ||
            HostAuthority.IsAuthoritativeHost())
        {
            return;
        }

        bool needsFinalReport = ReportSync.LatestFinalReport == null;
        bool wantsLiveReport = PluginConfig.Instance.IsLiveReportEnabled() && ReportSync.LatestLiveReport == null;
        if (!needsFinalReport && !wantsLiveReport)
        {
            return;
        }

        if (_nextReportCatchupRequestAt <= 0f)
        {
            _nextReportCatchupRequestAt = Time.unscaledTime + InitialReportCatchupDelaySeconds;
            return;
        }

        if (Time.unscaledTime < _nextReportCatchupRequestAt)
        {
            return;
        }

        _nextReportCatchupRequestAt = Time.unscaledTime + ReportCatchupIntervalSeconds;
        ReportSync.RequestLatestReport(needsFinalReport, wantsLiveReport);
    }

    private static float EffectiveLiveReportSyncIntervalSeconds()
    {
        return Mathf.Clamp(
            PluginConfig.Instance.LiveReportSyncIntervalSeconds.Value,
            PluginConfig.LiveReportSyncIntervalMinimumSeconds,
            PluginConfig.LiveReportSyncIntervalMaximumSeconds);
    }

    private IEnumerator PollingLoop()
    {
        LogVerbose("NuageReport polling coroutine started.");
        while (true)
        {
            TickSurvivingSystems("Plugin.PollingLoop", forcePoll: true);
            float resumeAt = Time.unscaledTime + 0.5f;
            while (Time.unscaledTime < resumeAt)
            {
                yield return null;
            }
        }
    }

    private static void HandleFinalReportReceived(ReportSnapshot snapshot)
    {
        ReportUi?.SetLatestFinalReport(snapshot);
        Log.LogInfo(
            $"Received NuageReport final report sync. " +
            $"runId={snapshot.RunId} level={Quote(snapshot.LevelName ?? "unknown")} modVersion={snapshot.ModVersion}");
    }

    private static void HandleLiveReportReceived(ReportSnapshot snapshot)
    {
        ReportUi?.SetLatestLiveReport(snapshot);
    }

    private static ReportSnapshot? CreateLiveReportSnapshot()
    {
        return PatchSafety.Try<ReportSnapshot?>(
            "NuageReport Plugin.CreateLiveReportSnapshot",
            () =>
            {
                if (!Recorder.IsActive)
                {
                    return null;
                }

                return SnapshotFactory.CreateLiveReport(
                    Recorder.Snapshot(),
                    PluginVersion);
            },
            null);
    }

    internal static void StartRunIfNeeded(string? levelName)
    {
        if (!CanRecord || Recorder.IsActive)
        {
            return;
        }

        if (!RunLifecyclePatches.IsRecordableLevel(levelName))
        {
            PatchSafety.LogHookHit("NuageReportPlugin.StartRunIfNeeded", $"ignored non-run level={levelName ?? "unknown"}", 5);
            return;
        }

        string runId = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmssfff");
        _initialObjectBackfillDone = false;
        Recorder.StartRun(runId, levelName);
        Log.LogInfo($"Run recording started. runId={runId} level={Quote(levelName ?? "unknown")}");
    }

    internal static bool EnsureRunActiveFromHook(string hookName)
    {
        if (!CanRecord)
        {
            PatchSafety.LogHookHit(hookName, "recording gate is closed", 5);
            return false;
        }

        string? levelName = RunLifecyclePatches.CurrentLevelName();
        if (!RunLifecyclePatches.IsRecordableLevel(levelName))
        {
            PatchSafety.LogHookHit(hookName, $"ignored non-run level={levelName ?? "unknown"}", 5);
            return false;
        }

        if (!Recorder.IsActive)
        {
            LogVerbose($"No active run when {hookName} fired; starting a fallback run.");
            StartRunIfNeeded(levelName);
            BackfillInitialObjectsIfAvailable(hookName);
        }

        return Recorder.IsActive;
    }

    internal static void BackfillInitialObjectsIfAvailable(string source)
    {
        if (_initialObjectBackfillDone || !Recorder.IsActive)
        {
            return;
        }

        RoundDirector? roundDirector = RoundDirector.instance;
        if (roundDirector == null)
        {
            LogVerbose($"Initial object backfill skipped from {source}: RoundDirector.instance is null.");
            return;
        }

        int valuableCount = 0;
        int cosmeticCount = 0;
        System.Collections.Generic.List<PhysGrabObject>? physGrabObjects =
            GameAccess.Field<System.Collections.Generic.List<PhysGrabObject>>(roundDirector, "physGrabObjects");
        if (physGrabObjects != null)
        {
            foreach (PhysGrabObject physGrabObject in physGrabObjects)
            {
                if (ValuableLifecyclePatches.RecordPhysGrabObject(physGrabObject))
                {
                    valuableCount++;
                }
            }
        }

        System.Collections.Generic.List<CosmeticWorldObject>? cosmeticWorldObjects =
            GameAccess.Field<System.Collections.Generic.List<CosmeticWorldObject>>(roundDirector, "cosmeticWorldObjects");
        if (cosmeticWorldObjects != null)
        {
            foreach (CosmeticWorldObject cosmeticObject in cosmeticWorldObjects)
            {
                if (CosmeticObjectLifecyclePatches.RecordCosmeticObjectExisting(cosmeticObject))
                {
                    cosmeticCount++;
                }
            }
        }

        _initialObjectBackfillDone = true;
        LogVerbose($"Initial object backfill from {source}: valuables={valuableCount}, cosmeticObjects={cosmeticCount}.");
    }

    internal static void EndRunIfActive(string? levelName)
    {
        if (!Recorder.IsActive)
        {
            return;
        }

        try
        {
            RunReport report = Recorder.EndRun(levelName);
            if (!ReportContainsRecordableLevel(report, levelName))
            {
                _initialObjectBackfillDone = false;
                Log.LogInfo(
                    $"Discarded non-run report. runId={report.RunId} " +
                    $"level={Quote(ReportLevelName(report, levelName) ?? "unknown")}.");
                return;
            }

            string exportStatus = ExportJsonReportStatus(report);
            ReportSnapshot snapshot = SnapshotFactory.CreateFinalReport(report, PluginVersion);
            ReportUi?.SetLatestFinalReport(snapshot);
            ReportSync?.PublishFinalReport(snapshot);
            _initialObjectBackfillDone = false;
            GlobalReportSummary global = report.Summary.Global;
            Log.LogInfo(
                $"{exportStatus} " +
                $"Objects {global.ObjectsExtracted}/{global.ObjectsAtStart}, " +
                $"value ${global.ObjectsExtractedValue}/${global.ObjectsAtStartValue}, " +
                $"lost ${global.ObjectsValueLost}.");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to end/export run report: {ex}");
        }
    }

    private static string ExportJsonReportStatus(RunReport report)
    {
        if (!PluginConfig.Instance.ShouldWriteJsonOutput())
        {
            return "Run report completed with JSON output disabled.";
        }

        try
        {
            string path = Exporter.Export(report);
            return $"Run report exported: {path}.";
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to export JSON run report: {ex}");
            return "Run report completed, but JSON export failed.";
        }
    }

    private static bool ReportContainsRecordableLevel(RunReport report, string? fallbackLevelName)
    {
        if (RunLifecyclePatches.IsRecordableLevel(fallbackLevelName))
        {
            return true;
        }

        foreach (RunEvent runEvent in report.Events)
        {
            if (RunLifecyclePatches.IsRecordableLevel(runEvent.LevelName))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ReportLevelName(RunReport report, string? fallbackLevelName)
    {
        if (!string.IsNullOrWhiteSpace(fallbackLevelName))
        {
            return fallbackLevelName;
        }

        foreach (RunEvent runEvent in report.Events)
        {
            if (!string.IsNullOrWhiteSpace(runEvent.LevelName))
            {
                return runEvent.LevelName;
            }
        }

        return null;
    }

    private static void LogRecordedEvent(RunEvent runEvent)
    {
        if (PluginConfig.Instance.LogRecordedEvents != null && !PluginConfig.Instance.LogRecordedEvents.Value)
        {
            return;
        }

        PatchSafety.Run("Recorder.EventRecordedLog", () =>
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("Recorded ")
                .Append(runEvent.Type)
                .Append(" [")
                .Append(runEvent.Confidence)
                .Append(']');

            if (!string.IsNullOrWhiteSpace(runEvent.LevelName))
            {
                builder.Append(" level=").Append(Quote(runEvent.LevelName));
            }

            if (runEvent.Valuable != null)
            {
                builder.Append(" valuable=").Append(Quote(runEvent.Valuable.Name))
                    .Append(" valuableId=").Append(runEvent.Valuable.RuntimeId);

                if (runEvent.Valuable.ValueAtEvent.HasValue)
                {
                    builder.Append(" value=$").Append(runEvent.Valuable.ValueAtEvent.Value);
                }

                if (runEvent.Valuable.WeightAtEvent.HasValue)
                {
                    builder.Append(" weight=").Append(runEvent.Valuable.WeightAtEvent.Value.ToString("0.###"));
                }
            }

            if (runEvent.Player != null)
            {
                builder.Append(" player=").Append(Quote(runEvent.Player.DisplayName))
                    .Append(" playerId=").Append(runEvent.Player.Id);
            }

            if (runEvent.DamageAmount.HasValue)
            {
                builder.Append(" damage=").Append(runEvent.DamageAmount.Value);
            }

            if (runEvent.DeltaValue.HasValue)
            {
                builder.Append(" deltaValue=").Append(runEvent.DeltaValue.Value);
            }

            foreach (System.Collections.Generic.KeyValuePair<string, string> tag in runEvent.Tags)
            {
                builder.Append(' ').Append(tag.Key).Append('=').Append(Quote(tag.Value));
            }

            if (!string.IsNullOrWhiteSpace(runEvent.Message))
            {
                builder.Append(" note=").Append(Quote(runEvent.Message));
            }

            Log.LogInfo(builder.ToString());
        });
    }

    private static string Quote(string value)
    {
        return "\"" + value.Replace("\"", "'") + "\"";
    }

    internal static void LogVerbose(string message)
    {
        if (PluginConfig.Instance.ShouldLogVerbose())
        {
            Log?.LogInfo(message);
        }
    }

    private static int CountInstalledPatches()
    {
        int count = 0;
        foreach (MethodBase method in Harmony.GetAllPatchedMethods())
        {
            HarmonyLib.Patches? patchInfo = Harmony.GetPatchInfo(method);
            if (patchInfo == null)
            {
                continue;
            }

            count += CountOwnedPatches(patchInfo.Prefixes);
            count += CountOwnedPatches(patchInfo.Postfixes);
            count += CountOwnedPatches(patchInfo.Transpilers);
            count += CountOwnedPatches(patchInfo.Finalizers);
        }

        return count;
    }

    private static int CountOwnedPatches(IEnumerable<Patch> patches)
    {
        int count = 0;
        foreach (Patch patch in patches)
        {
            if (patch.owner == PluginGuid)
            {
                count++;
            }
        }

        return count;
    }
}
