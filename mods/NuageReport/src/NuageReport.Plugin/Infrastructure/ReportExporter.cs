using System;
using System.Globalization;
using System.IO;
using NuageReport.Core.Model;
using NuageReport.Core.Reporting;

namespace NuageReport.Plugin.Infrastructure;

internal sealed class ReportExporter
{
    public string Export(RunReport report)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        Directory.CreateDirectory(PluginPaths.ReportsDirectory);
        string path = Path.Combine(PluginPaths.ReportsDirectory, BuildFileName(report));
        File.WriteAllText(path, new JsonReportFormatter().Format(report));
        return path;
    }

    private static string BuildFileName(RunReport report)
    {
        string timestamp = report.StartedAt.UtcDateTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return $"{timestamp}-{SafeFilePart(report.RunId)}.json";
    }

    private static string SafeFilePart(string value)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        char[] output = value.ToCharArray();
        for (int i = 0; i < output.Length; i++)
        {
            for (int j = 0; j < invalid.Length; j++)
            {
                if (output[i] == invalid[j])
                {
                    output[i] = '-';
                    break;
                }
            }
        }

        return new string(output);
    }
}
