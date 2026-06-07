namespace NuageReport.Core.Model;

public enum RunEventType
{
    Unknown = 0,
    LevelStarted,
    LevelEnded,
    ValuableSpawned,
    ValuableValueUpdated,
    ValuableDiscovered,
    ValuableFirstCarted,
    ValuableExtracted,
    ValuableDamaged,
    ValuableDestroyed,
    OrbSpawned,
    OrbExtracted,
    OrbDestroyed,
    CosmeticObjectExisting,
    CosmeticObjectFound,
    MonsterDamaged,
    MonsterKilled,
    PlayerDamaged,
    PlayerDied,
    PlayerDisconnected,
    ShopEntered,
    QuotaEvaluated
}
