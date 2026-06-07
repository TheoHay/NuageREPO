namespace NuageReport.Core.Model;

public sealed class PlayerReportSummary
{
    public string PlayerId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public int ObjectsPutInCartOrCashout { get; set; }

    public int ObjectsPutInCartOrCashoutValue { get; set; }

    public float ExtractedObjectWeight { get; set; }

    public float AverageExtractedObjectWeight { get; set; }

    public int AverageExtractedObjectValue { get; set; }

    public int ObjectsDetected { get; set; }

    public int ObjectsDetectedValue { get; set; }

    public int DamageDealt { get; set; }

    public int DamageTaken { get; set; }
}
