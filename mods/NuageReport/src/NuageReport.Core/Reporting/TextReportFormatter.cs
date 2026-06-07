using System;
using System.Text;
using NuageReport.Core.Model;

namespace NuageReport.Core.Reporting;

public sealed class TextReportFormatter
{
    public string Format(RunReport report)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        StringBuilder builder = new StringBuilder();
        builder.AppendLine($"Run: {report.RunId}");
        builder.AppendLine($"Started: {report.StartedAt:u}");
        builder.AppendLine($"Ended: {(report.EndedAt.HasValue ? report.EndedAt.Value.ToString("u") : "active")}");
        builder.AppendLine($"Objects at start: {report.Summary.Global.ObjectsAtStart} (${report.Summary.Global.ObjectsAtStartValue})");
        builder.AppendLine($"Discovered valuables: {report.Summary.Global.ObjectsDetected} ({report.Summary.Global.ObjectsDetectedPercent:0.##}%)");
        builder.AppendLine($"First carted valuables: {report.FirstCartedCount}");
        builder.AppendLine($"Extracted value: ${report.Summary.Global.ObjectsExtractedValue}");
        builder.AppendLine($"Lost/destroyed value: ${report.Summary.Global.ObjectsValueLost}");
        builder.AppendLine($"Monster damage taken: {report.Summary.Global.MonsterDamageTaken}");
        builder.AppendLine($"Player damage taken: {report.Summary.Global.PlayerDamageTaken}");
        builder.AppendLine();
        builder.AppendLine("Events:");

        foreach (RunEvent runEvent in report.Events)
        {
            builder.Append("- ");
            builder.Append(runEvent.Timestamp.ToString("u"));
            builder.Append(' ');
            builder.Append(runEvent.Type);
            builder.Append(" [");
            builder.Append(runEvent.Confidence);
            builder.Append(']');

            if (runEvent.Valuable != null)
            {
                builder.Append(" valuable=");
                builder.Append(runEvent.Valuable);
            }

            if (runEvent.Player != null)
            {
                builder.Append(" player=");
                builder.Append(runEvent.Player);
            }

            if (!string.IsNullOrWhiteSpace(runEvent.Message))
            {
                builder.Append(" — ");
                builder.Append(runEvent.Message);
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }
}
