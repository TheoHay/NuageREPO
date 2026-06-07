using System;
using System.Globalization;
using System.Text;
using NuageReport.Core.Model;

namespace NuageReport.Core.Reporting;

public sealed class JsonReportFormatter
{
    public string Format(RunReport report)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        RunReportSummary summary = report.Summary;
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("{");
        AppendProperty(builder, 1, "schemaVersion", "1", comma: true);
        AppendProperty(builder, 1, "runId", report.RunId, comma: true);
        AppendProperty(builder, 1, "startedAt", report.StartedAt.ToString("O", CultureInfo.InvariantCulture), comma: true);
        AppendProperty(builder, 1, "endedAt", report.EndedAt?.ToString("O", CultureInfo.InvariantCulture), comma: true);
        AppendGlobal(builder, summary.Global);
        builder.AppendLine(",");
        AppendPlayers(builder, summary);
        builder.AppendLine(",");
        AppendCosmeticObjects(builder, summary);

        builder.AppendLine();
        builder.AppendLine("}");
        return builder.ToString();
    }

    private static void AppendGlobal(StringBuilder builder, GlobalReportSummary global)
    {
        Indent(builder, 1).AppendLine("\"global\": {");
        AppendProperty(builder, 2, "objectsAtStart", global.ObjectsAtStart, comma: true);
        AppendProperty(builder, 2, "objectsAtStartValue", global.ObjectsAtStartValue, comma: true);
        AppendProperty(builder, 2, "objectsExtracted", global.ObjectsExtracted, comma: true);
        AppendProperty(builder, 2, "objectsExtractedValue", global.ObjectsExtractedValue, comma: true);
        AppendProperty(builder, 2, "objectsDetected", global.ObjectsDetected, comma: true);
        AppendProperty(builder, 2, "objectsDetectedPercent", global.ObjectsDetectedPercent, comma: true);
        AppendProperty(builder, 2, "objectsMissed", global.ObjectsMissed, comma: true);
        AppendProperty(builder, 2, "objectsDamaged", global.ObjectsDamaged, comma: true);
        AppendProperty(builder, 2, "objectsDestroyed", global.ObjectsDestroyed, comma: true);
        AppendProperty(builder, 2, "objectsValueLost", global.ObjectsValueLost, comma: true);
        AppendProperty(builder, 2, "orbsCollected", global.OrbsCollected, comma: true);
        AppendProperty(builder, 2, "orbsDestroyed", global.OrbsDestroyed, comma: true);
        AppendProperty(builder, 2, "orbsExtractedValue", global.OrbsExtractedValue, comma: true);
        AppendProperty(builder, 2, "orbsLostValue", global.OrbsLostValue, comma: true);
        AppendProperty(builder, 2, "cosmeticObjectsExisting", global.CosmeticObjectsExisting, comma: true);
        AppendProperty(builder, 2, "cosmeticObjectsFound", global.CosmeticObjectsFound, comma: true);
        AppendProperty(builder, 2, "monsterDamageTaken", global.MonsterDamageTaken, comma: true);
        AppendProperty(builder, 2, "monstersKilled", global.MonstersKilled, comma: true);
        AppendProperty(builder, 2, "playerDamageTaken", global.PlayerDamageTaken, comma: false);
        Indent(builder, 1).Append('}');
    }

    private static void AppendPlayers(StringBuilder builder, RunReportSummary summary)
    {
        Indent(builder, 1).AppendLine("\"players\": [");
        for (int i = 0; i < summary.Players.Count; i++)
        {
            PlayerReportSummary player = summary.Players[i];
            Indent(builder, 2).AppendLine("{");
            AppendProperty(builder, 3, "playerId", player.PlayerId, comma: true);
            AppendProperty(builder, 3, "displayName", player.DisplayName, comma: true);
            AppendProperty(builder, 3, "objectsPutInCartOrCashout", player.ObjectsPutInCartOrCashout, comma: true);
            AppendProperty(builder, 3, "objectsPutInCartOrCashoutValue", player.ObjectsPutInCartOrCashoutValue, comma: true);
            AppendProperty(builder, 3, "extractedObjectWeight", player.ExtractedObjectWeight, comma: true);
            AppendProperty(builder, 3, "averageExtractedObjectWeight", player.AverageExtractedObjectWeight, comma: true);
            AppendProperty(builder, 3, "averageExtractedObjectValue", player.AverageExtractedObjectValue, comma: true);
            AppendProperty(builder, 3, "objectsDetected", player.ObjectsDetected, comma: true);
            AppendProperty(builder, 3, "objectsDetectedValue", player.ObjectsDetectedValue, comma: true);
            AppendProperty(builder, 3, "damageDealt", player.DamageDealt, comma: true);
            AppendProperty(builder, 3, "damageTaken", player.DamageTaken, comma: false);
            Indent(builder, 2).Append('}');
            if (i < summary.Players.Count - 1)
            {
                builder.Append(',');
            }

            builder.AppendLine();
        }

        Indent(builder, 1).Append(']');
    }

    private static void AppendCosmeticObjects(StringBuilder builder, RunReportSummary summary)
    {
        Indent(builder, 1).AppendLine("\"cosmeticObjects\": {");
        AppendValuableList(builder, 2, "existing", summary.CosmeticObjectsExisting, comma: true);
        AppendValuableList(builder, 2, "found", summary.CosmeticObjectsFound, comma: false);
        Indent(builder, 1).Append('}');
    }

    private static void AppendValuableList(StringBuilder builder, int depth, string name, System.Collections.Generic.IReadOnlyList<ValuableRef> values, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).AppendLine("\": [");
        for (int i = 0; i < values.Count; i++)
        {
            ValuableRef value = values[i];
            Indent(builder, depth + 1).Append("{ ");
            AppendInlineProperty(builder, "runtimeId", value.RuntimeId, comma: true);
            AppendInlineProperty(builder, "name", value.Name, comma: true);
            AppendInlineProperty(builder, "valueAtEvent", value.ValueAtEvent, comma: true);
            AppendInlineProperty(builder, "weightAtEvent", value.WeightAtEvent, comma: false);
            builder.Append(" }");
            if (i < values.Count - 1)
            {
                builder.Append(',');
            }

            builder.AppendLine();
        }

        Indent(builder, depth).Append(']');
        if (comma)
        {
            builder.Append(',');
        }

        builder.AppendLine();
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, string? value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ");
        if (value == null)
        {
            builder.Append("null");
        }
        else
        {
            builder.Append('"').Append(Escape(value)).Append('"');
        }

        AppendLineEnding(builder, comma);
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, int? value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ");
        builder.Append(value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "null");
        AppendLineEnding(builder, comma);
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, int value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ").Append(value.ToString(CultureInfo.InvariantCulture));
        AppendLineEnding(builder, comma);
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, double value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ").Append(value.ToString("0.##", CultureInfo.InvariantCulture));
        AppendLineEnding(builder, comma);
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, float value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ").Append(value.ToString("0.###", CultureInfo.InvariantCulture));
        AppendLineEnding(builder, comma);
    }

    private static void AppendProperty(StringBuilder builder, int depth, string name, bool value, bool comma)
    {
        Indent(builder, depth).Append('"').Append(Escape(name)).Append("\": ").Append(value ? "true" : "false");
        AppendLineEnding(builder, comma);
    }

    private static void AppendInlineProperty(StringBuilder builder, string name, string? value, bool comma)
    {
        builder.Append('"').Append(Escape(name)).Append("\": ");
        if (value == null)
        {
            builder.Append("null");
        }
        else
        {
            builder.Append('"').Append(Escape(value)).Append('"');
        }

        if (comma)
        {
            builder.Append(", ");
        }
    }

    private static void AppendInlineProperty(StringBuilder builder, string name, int? value, bool comma)
    {
        builder.Append('"').Append(Escape(name)).Append("\": ");
        builder.Append(value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "null");
        if (comma)
        {
            builder.Append(", ");
        }
    }

    private static void AppendInlineProperty(StringBuilder builder, string name, float? value, bool comma)
    {
        builder.Append('"').Append(Escape(name)).Append("\": ");
        builder.Append(value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) : "null");
        if (comma)
        {
            builder.Append(", ");
        }
    }

    private static void AppendLineEnding(StringBuilder builder, bool comma)
    {
        if (comma)
        {
            builder.Append(',');
        }

        builder.AppendLine();
    }

    private static StringBuilder Indent(StringBuilder builder, int depth)
    {
        return builder.Append(' ', depth * 2);
    }

    private static string Escape(string value)
    {
        StringBuilder builder = new StringBuilder(value.Length + 8);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (char.IsControl(c))
                    {
                        builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(c);
                    }

                    break;
            }
        }

        return builder.ToString();
    }
}
