using System;
using System.Linq;
using NuageReport.Core.Model;
using NuageReport.Core.Reporting;

namespace NuageReport.Plugin.Reports;

internal sealed class ReportSnapshotFactory
{
    private readonly DisplayReportFormatter _displayFormatter = new DisplayReportFormatter();
    private readonly LiveReportPayloadFormatter _livePayloadFormatter = new LiveReportPayloadFormatter();

    public ReportSnapshot CreateFinalReport(RunReport report, string modVersion)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        return new ReportSnapshot(
            modVersion,
            report.RunId,
            levelIndex: null,
            LastLevelName(report),
            ReportKind.Summary,
            ReportSpoilerMode.Complete,
            DateTimeOffset.UtcNow,
            new JsonReportFormatter().Format(report),
            _displayFormatter.Format(report, DisplayReportMode.Summary));
    }

    public ReportSnapshot CreateLiveReport(RunReport report, string modVersion)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        return new ReportSnapshot(
            modVersion,
            report.RunId,
            levelIndex: null,
            LastLevelName(report),
            ReportKind.Live,
            ReportSpoilerMode.Complete,
            DateTimeOffset.UtcNow,
            _livePayloadFormatter.Format(report),
            _displayFormatter.Format(report, DisplayReportMode.Live));
    }

    private static string? LastLevelName(RunReport report)
    {
        return report.Events
            .Select(e => e.LevelName)
            .LastOrDefault(levelName => !string.IsNullOrWhiteSpace(levelName));
    }
}
