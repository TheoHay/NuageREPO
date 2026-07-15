using System;
using System.Collections.Generic;
using System.Linq;

namespace NuageReport.Core.Model;

public sealed class RunReport
{
    private RunReportSummary? _summary;

    public RunReport(string runId, DateTimeOffset startedAt, DateTimeOffset? endedAt, IReadOnlyList<RunEvent> events)
    {
        RunId = string.IsNullOrWhiteSpace(runId) ? throw new ArgumentException("Run id is required.", nameof(runId)) : runId;
        StartedAt = startedAt;
        EndedAt = endedAt;
        Events = events?.ToArray() ?? throw new ArgumentNullException(nameof(events));
    }

    public string RunId { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset? EndedAt { get; }

    public IReadOnlyList<RunEvent> Events { get; }

    public RunReportSummary Summary => _summary ??= RunReportSummary.Build(this);

    public int DiscoveredCount => Events.Count(e => e.Type == RunEventType.ValuableDiscovered);

    public int FirstCartedCount => Events.Count(e => e.Type == RunEventType.ValuableFirstCarted);

    public int ExtractedValue => Events.Where(e => e.Type == RunEventType.ValuableExtracted).Sum(e => e.Valuable?.ValueAtEvent ?? e.DeltaValue ?? 0);

    public int LostOrDestroyedValue => Events
        .Where(e => e.Type == RunEventType.ValuableDestroyed || e.Type == RunEventType.ValuableDamaged)
        .Where(e => e.DeltaValue.HasValue && e.DeltaValue.Value < 0)
        .Sum(e => -e.DeltaValue!.Value);
}
