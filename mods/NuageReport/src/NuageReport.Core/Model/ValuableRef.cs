using System;

namespace NuageReport.Core.Model;

public sealed class ValuableRef
{
    public ValuableRef(string runtimeId, string name, int? valueAtEvent = null, float? weightAtEvent = null)
    {
        RuntimeId = string.IsNullOrWhiteSpace(runtimeId) ? throw new ArgumentException("Runtime id is required.", nameof(runtimeId)) : runtimeId;
        Name = string.IsNullOrWhiteSpace(name) ? runtimeId : name;
        ValueAtEvent = valueAtEvent;
        WeightAtEvent = weightAtEvent;
    }

    public string RuntimeId { get; }

    public string Name { get; }

    public int? ValueAtEvent { get; }

    public float? WeightAtEvent { get; }

    public override string ToString() => ValueAtEvent.HasValue ? $"{Name} (${ValueAtEvent.Value})" : Name;
}
