using System;

namespace NuageReport.Core.Recording;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
