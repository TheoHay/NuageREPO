using System;
using System.Collections.Generic;

namespace NuageReport.Core.Model;

public sealed class RunEvent
{
    public RunEvent(RunEventType type, DateTimeOffset timestamp, ConfidenceLevel confidence)
    {
        Type = type;
        Timestamp = timestamp;
        Confidence = confidence;
    }

    public RunEventType Type { get; }

    public DateTimeOffset Timestamp { get; }

    public ConfidenceLevel Confidence { get; }

    public string? LevelName { get; set; }

    public string? Message { get; set; }

    public ValuableRef? Valuable { get; set; }

    public PlayerRef? Player { get; set; }

    public int? DeltaValue { get; set; }

    public int? DamageAmount { get; set; }

    public IDictionary<string, string> Tags { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
