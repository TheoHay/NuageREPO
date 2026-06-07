using System;
using System.IO;
using UnityEngine;

namespace NuageReport.Plugin.Infrastructure;

internal static class PluginPaths
{
    public static string RootDirectory { get; private set; } = string.Empty;

    public static string ReportsDirectory { get; private set; } = string.Empty;

    public static string StartupMarkerPath { get; private set; } = string.Empty;

    public static void Initialize(string pluginName)
    {
        string safeName = string.IsNullOrWhiteSpace(pluginName) ? "NuageReport" : pluginName;
        RootDirectory = Path.Combine(UserDataRoot(), safeName);
        ReportsDirectory = Path.Combine(RootDirectory, "runs");
        StartupMarkerPath = Path.Combine(RootDirectory, "last-startup.txt");
        Directory.CreateDirectory(ReportsDirectory);
    }

    private static string UserDataRoot()
    {
        string persistentDataPath = Application.persistentDataPath;
        if (!string.IsNullOrWhiteSpace(persistentDataPath))
        {
            return persistentDataPath;
        }

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrWhiteSpace(localAppData)
            ? Path.Combine(Path.GetTempPath(), "NuageReport")
            : localAppData;
    }
}
