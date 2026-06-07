using BepInEx.Configuration;
using UnityEngine;

namespace NuageReport.Plugin.Config;

internal sealed class PluginConfig
{
    public const float LiveReportSyncIntervalMinimumSeconds = 0.5f;
    public const float LiveReportSyncIntervalMaximumSeconds = 10f;

    public static PluginConfig Instance { get; } = new PluginConfig();

    private PluginConfig()
    {
    }

    public ConfigEntry<bool> EnableRecording { get; private set; } = null!;

    public ConfigEntry<bool> EnableJsonOutput { get; private set; } = null!;

    public ConfigEntry<bool> VerboseLogging { get; private set; } = null!;

    public ConfigEntry<bool> LogHookHits { get; private set; } = null!;

    public ConfigEntry<bool> LogRecordedEvents { get; private set; } = null!;

    public ConfigEntry<float> CartConfirmationSeconds { get; private set; } = null!;

    public ConfigEntry<KeyCode> ReportMenuKeybind { get; private set; } = null!;

    public ConfigEntry<bool> EnableLiveReport { get; private set; } = null!;

    public ConfigEntry<bool> ShareReports { get; private set; } = null!;

    public ConfigEntry<float> LiveReportSyncIntervalSeconds { get; private set; } = null!;

    public void Bind(ConfigFile config)
    {
        EnableRecording = config.Bind("General", "EnableRecording", true, "Enable NuageReport. When disabled, recording, report UI, polling, and multiplayer sync stay inactive.");
        EnableLiveReport = config.Bind("General", "EnableLiveReport", false, "Enable the live report tab and live report sharing when Multiplayer.ShareReports is enabled.");
        EnableJsonOutput = config.Bind("General", "EnableJsonOutput", true, "Write completed run reports as JSON files under the NuageReport runs folder.");
        CartConfirmationSeconds = config.Bind("General", "CartConfirmationSeconds", 0.5f, "How long an item must remain detected in a cart before first-carted is recorded.");
        ReportMenuKeybind = config.Bind("Keybinds", "ReportMenuKeybind", KeyCode.O, "Key used to open or close the NuageReport menu.");
        ShareReports = config.Bind("Multiplayer", "ShareReports", true, "Share finalized reports with modded clients. Live reports are shared too when General.EnableLiveReport is enabled.");
        LiveReportSyncIntervalSeconds = config.Bind(
            "Multiplayer",
            "LiveReportSyncIntervalSeconds",
            2f,
            new ConfigDescription(
                "Minimum seconds between live report sync packets.",
                new AcceptableValueRange<float>(
                    LiveReportSyncIntervalMinimumSeconds,
                    LiveReportSyncIntervalMaximumSeconds)));
        VerboseLogging = config.Bind("Diagnostics", "VerboseLogging", false, "Enable extra debug logs while developing hooks.");
        LogHookHits = config.Bind("Diagnostics", "LogHookHits", false, "Log capped hook-hit diagnostics during hook smoke testing.");
        LogRecordedEvents = config.Bind("Diagnostics", "LogRecordedEvents", false, "Log each accepted recorder event to the BepInEx console.");
    }

    public bool IsModActive()
    {
        return EnableRecording.Value;
    }

    public KeyboardShortcut EffectiveReportMenuShortcut()
    {
        return new KeyboardShortcut(ReportMenuKeybind.Value);
    }

    public bool IsLiveReportEnabled()
    {
        return IsModActive() && EnableLiveReport.Value;
    }

    public bool ShouldWriteJsonOutput()
    {
        return IsModActive() && EnableJsonOutput.Value;
    }

    public bool ShouldShareReports()
    {
        return IsModActive() && ShareReports.Value;
    }

    public bool ShouldShareLiveReport()
    {
        return ShouldShareReports() && IsLiveReportEnabled();
    }

    public bool ShouldLogVerbose()
    {
        return VerboseLogging != null && VerboseLogging.Value;
    }
}
