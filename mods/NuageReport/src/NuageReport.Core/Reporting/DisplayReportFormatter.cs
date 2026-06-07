using System;
using System.Globalization;
using System.Text;
using NuageReport.Core.Model;

namespace NuageReport.Core.Reporting;

public sealed class DisplayReportFormatter
{
    public string Format(RunReport report, DisplayReportMode mode)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        RunReportSummary summary = report.Summary;
        GlobalReportSummary global = summary.Global;
        StringBuilder builder = new StringBuilder();

        AppendSection(builder, "Global data");
        AppendCountAndValue(builder, "Objects in map", global.ObjectsAtStart, global.ObjectsAtStartValue);
        AppendCountAndValue(builder, "Objects extracted", global.ObjectsExtracted, global.ObjectsExtractedValue);
        builder.Append("Objects detected: ")
            .Append(global.ObjectsDetected.ToString(CultureInfo.InvariantCulture))
            .Append(" / ")
            .Append(global.ObjectsAtStart.ToString(CultureInfo.InvariantCulture))
            .Append(" (")
            .Append(global.ObjectsDetectedPercent.ToString("0.##", CultureInfo.InvariantCulture))
            .AppendLine("%)");
        builder.Append("Objects missed: ")
            .AppendLine(global.ObjectsMissed.ToString(CultureInfo.InvariantCulture));
        builder.Append("Objects damaged: ")
            .AppendLine(global.ObjectsDamaged.ToString(CultureInfo.InvariantCulture));
        builder.Append("Objects destroyed: ")
            .AppendLine(global.ObjectsDestroyed.ToString(CultureInfo.InvariantCulture));
        AppendValue(builder, "Total value lost", global.ObjectsValueLost);
        builder.AppendLine();
        AppendCountAndValue(builder, "Monster loot orbs collected", global.OrbsCollected, global.OrbsExtractedValue);
        builder.Append("Monster loot orbs destroyed: ")
            .Append(global.OrbsDestroyed.ToString(CultureInfo.InvariantCulture))
            .Append(" ($")
            .Append(global.OrbsLostValue.ToString(CultureInfo.InvariantCulture))
            .AppendLine(" lost)");
        builder.AppendLine();
        builder.Append("Damage dealt to monsters: ")
            .AppendLine(global.MonsterDamageTaken.ToString(CultureInfo.InvariantCulture));
        builder.Append("Monsters killed: ")
            .AppendLine(global.MonstersKilled.ToString(CultureInfo.InvariantCulture));
        builder.Append("Damage taken by players: ")
            .AppendLine(global.PlayerDamageTaken.ToString(CultureInfo.InvariantCulture));

        AppendSection(builder, "Player data");
        if (summary.Players.Count == 0)
        {
            builder.AppendLine("No player-specific stats recorded yet.");
        }
        else
        {
            foreach (PlayerReportSummary player in summary.Players)
            {
                string playerName = string.IsNullOrWhiteSpace(player.DisplayName) ? player.PlayerId : player.DisplayName;
                builder.AppendLine(playerName);
                builder.Append("  Cart/cashout objects: ")
                    .Append(player.ObjectsPutInCartOrCashout.ToString(CultureInfo.InvariantCulture))
                    .Append(" ($")
                    .Append(player.ObjectsPutInCartOrCashoutValue.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(")");
                builder.Append("  Extracted weight: ")
                    .Append(player.ExtractedObjectWeight.ToString("0.##", CultureInfo.InvariantCulture))
                    .Append(" total, ")
                    .Append(player.AverageExtractedObjectWeight.ToString("0.##", CultureInfo.InvariantCulture))
                    .AppendLine(" avg/object");
                builder.Append("  Average extracted value: $")
                    .Append(player.AverageExtractedObjectValue.ToString(CultureInfo.InvariantCulture))
                    .AppendLine("/object");
                builder.Append("  Objects detected: ")
                    .Append(player.ObjectsDetected.ToString(CultureInfo.InvariantCulture))
                    .Append(" ($")
                    .Append(player.ObjectsDetectedValue.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(")");
                builder.Append("  Damage taken: ")
                    .AppendLine(player.DamageTaken.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine();
            }
        }

        return builder.ToString().TrimEnd();
    }

    private static void AppendSection(StringBuilder builder, string title)
    {
        if (builder.Length > 0)
        {
            builder.AppendLine();
        }

        builder.AppendLine(title.ToUpperInvariant());
        builder.AppendLine("----------------------------------------");
    }

    private static void AppendValue(StringBuilder builder, string label, int value)
    {
        builder.Append(label)
            .Append(": $")
            .AppendLine(value.ToString(CultureInfo.InvariantCulture));
    }

    private static void AppendCountAndValue(StringBuilder builder, string label, int count, int value)
    {
        builder.Append(label)
            .Append(": ")
            .Append(count.ToString(CultureInfo.InvariantCulture))
            .Append(" ($")
            .Append(value.ToString(CultureInfo.InvariantCulture))
            .AppendLine(")");
    }
}
