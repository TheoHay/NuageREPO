using System;
using System.Collections.Generic;
using NuageReport.Plugin.Config;

namespace NuageReport.Plugin.Infrastructure;

internal static class PatchSafety
{
    private static readonly object SyncRoot = new object();
    private static readonly HashSet<string> WarnedHooks = new HashSet<string>(StringComparer.Ordinal);
    private static readonly Dictionary<string, int> HookHitCounts = new Dictionary<string, int>(StringComparer.Ordinal);

    public static void Run(string hookName, Action action)
    {
        if (action == null)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception ex)
        {
            LogException(hookName, ex);
        }
    }

    public static T Try<T>(string hookName, Func<T> action, T fallback)
    {
        if (action == null)
        {
            return fallback;
        }

        try
        {
            return action();
        }
        catch (Exception ex)
        {
            LogException(hookName, ex);
            return fallback;
        }
    }

    public static void LogHookHit(string hookName, string? detail = null, int maxLogs = 5)
    {
        if (!ShouldLogHookHits())
        {
            return;
        }

        int count;
        lock (SyncRoot)
        {
            HookHitCounts.TryGetValue(hookName, out count);
            count++;
            HookHitCounts[hookName] = count;
        }

        if (count > maxLogs)
        {
            return;
        }

        string suffix = string.IsNullOrWhiteSpace(detail) ? string.Empty : $" {detail}";
        NuageReportPlugin.Log?.LogInfo($"Hook hit {hookName} #{count}.{suffix}");
        if (count == maxLogs)
        {
            NuageReportPlugin.Log?.LogInfo($"Further hook-hit logs for {hookName} are suppressed.");
        }
    }

    private static void LogException(string hookName, Exception ex)
    {
        bool firstFailure;
        lock (SyncRoot)
        {
            firstFailure = WarnedHooks.Add(hookName);
        }

        try
        {
            if (firstFailure)
            {
                NuageReportPlugin.Log?.LogWarning(
                    $"Hook '{hookName}' failed and was skipped so the game can keep running. " +
                    $"Repeated failures for this hook are suppressed unless Diagnostics.VerboseLogging is enabled. {ex}");
                return;
            }

            if (IsVerboseLoggingEnabled())
            {
                NuageReportPlugin.Log?.LogDebug($"Hook '{hookName}' failed again and was skipped: {ex}");
            }
        }
        catch
        {
            // Never let diagnostics throw from inside a Harmony patch.
        }
    }

    private static bool IsVerboseLoggingEnabled()
    {
        try
        {
            return PluginConfig.Instance.VerboseLogging != null && PluginConfig.Instance.VerboseLogging.Value;
        }
        catch
        {
            return false;
        }
    }

    private static bool ShouldLogHookHits()
    {
        try
        {
            return PluginConfig.Instance.LogHookHits == null || PluginConfig.Instance.LogHookHits.Value;
        }
        catch
        {
            return true;
        }
    }
}
