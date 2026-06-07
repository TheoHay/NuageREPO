namespace NuageReport.Core.Model;

public sealed class GlobalReportSummary
{
    public int ObjectsAtStart { get; set; }

    public int ObjectsAtStartValue { get; set; }

    public int ObjectsExtracted { get; set; }

    public int ObjectsExtractedValue { get; set; }

    public int ObjectsDetected { get; set; }

    public double ObjectsDetectedPercent { get; set; }

    public int ObjectsMissed { get; set; }

    public int ObjectsDamaged { get; set; }

    public int ObjectsDestroyed { get; set; }

    public int ObjectsValueLost { get; set; }

    public int OrbsCollected { get; set; }

    public int OrbsDestroyed { get; set; }

    public int OrbsExtractedValue { get; set; }

    public int OrbsLostValue { get; set; }

    public int CosmeticObjectsExisting { get; set; }

    public int CosmeticObjectsFound { get; set; }

    public int MonsterDamageTaken { get; set; }

    public int MonstersKilled { get; set; }

    public int PlayerDamageTaken { get; set; }
}
