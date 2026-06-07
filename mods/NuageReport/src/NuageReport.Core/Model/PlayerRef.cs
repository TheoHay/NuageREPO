using System;

namespace NuageReport.Core.Model;

public sealed class PlayerRef
{
    public PlayerRef(string id, string displayName)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Player id is required.", nameof(id)) : id;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public override string ToString() => DisplayName;
}
