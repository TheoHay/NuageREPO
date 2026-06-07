using NuageReport.Core.Model;

namespace NuageReport.Core.Recording;

public interface IRunEventSink
{
    void Record(RunEvent runEvent);
}
