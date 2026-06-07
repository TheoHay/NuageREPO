using System;
using NuageReport.Core.Model;

namespace NuageReport.Core.Reporting;

public sealed class LiveReportPayloadFormatter
{
    public string Format(RunReport report)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        return new JsonReportFormatter().Format(report);
    }
}
