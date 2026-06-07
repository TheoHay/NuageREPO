using System;
using System.Collections.Generic;
using System.Linq;

namespace NuageReport.Core.Model;

public sealed class RunReportSummary
{
    private RunReportSummary(
        GlobalReportSummary global,
        IReadOnlyList<PlayerReportSummary> players,
        IReadOnlyList<ValuableRef> cosmeticObjectsExisting,
        IReadOnlyList<ValuableRef> cosmeticObjectsFound)
    {
        Global = global;
        Players = players;
        CosmeticObjectsExisting = cosmeticObjectsExisting;
        CosmeticObjectsFound = cosmeticObjectsFound;
    }

    public GlobalReportSummary Global { get; }

    public IReadOnlyList<PlayerReportSummary> Players { get; }

    public IReadOnlyList<ValuableRef> CosmeticObjectsExisting { get; }

    public IReadOnlyList<ValuableRef> CosmeticObjectsFound { get; }

    public static RunReportSummary Build(RunReport report)
    {
        if (report == null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        Dictionary<string, ValuableRef> initialValuables = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);
        Dictionary<string, ValuableRef> latestValuables = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);
        HashSet<string> extractedValuables = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> detectedValuables = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> damagedValuables = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> destroyedValuables = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> extractedOrbs = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> destroyedOrbs = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, ValuableRef> cosmeticObjectsExisting = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);
        Dictionary<string, ValuableRef> cosmeticObjectsFound = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);
        HashSet<string> killedMonsters = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, PlayerAccumulator> players = new Dictionary<string, PlayerAccumulator>(StringComparer.Ordinal);
        Dictionary<string, PlayerRef> cartedBy = new Dictionary<string, PlayerRef>(StringComparer.Ordinal);
        Dictionary<string, PlayerRef> extractedBy = new Dictionary<string, PlayerRef>(StringComparer.Ordinal);
        Dictionary<string, int> valueLostByValuable = new Dictionary<string, int>(StringComparer.Ordinal);
        int orbExtractedValue = 0;
        int orbLostValue = 0;
        int monsterDamageTaken = 0;
        int playerDamageTaken = 0;

        foreach (RunEvent runEvent in report.Events)
        {
            if (runEvent.Valuable != null)
            {
                latestValuables[runEvent.Valuable.RuntimeId] = Merge(latestValuables, runEvent.Valuable);
            }

            switch (runEvent.Type)
            {
                case RunEventType.ValuableSpawned:
                    if (runEvent.Valuable != null)
                    {
                        initialValuables[runEvent.Valuable.RuntimeId] = Merge(initialValuables, runEvent.Valuable);
                    }
                    break;
                case RunEventType.ValuableValueUpdated:
                    if (runEvent.Valuable != null && initialValuables.ContainsKey(runEvent.Valuable.RuntimeId))
                    {
                        initialValuables[runEvent.Valuable.RuntimeId] = Merge(initialValuables, runEvent.Valuable);
                    }
                    break;
                case RunEventType.ValuableDiscovered:
                    if (runEvent.Valuable != null)
                    {
                        detectedValuables.Add(runEvent.Valuable.RuntimeId);
                        if (runEvent.Player != null)
                        {
                            PlayerAccumulator player = GetPlayer(players, runEvent.Player);
                            player.DetectedValuables[runEvent.Valuable.RuntimeId] = runEvent.Valuable;
                        }
                    }
                    break;
                case RunEventType.ValuableFirstCarted:
                    if (runEvent.Valuable != null && runEvent.Player != null)
                    {
                        cartedBy[runEvent.Valuable.RuntimeId] = runEvent.Player;
                    }
                    break;
                case RunEventType.ValuableExtracted:
                    if (runEvent.Valuable != null)
                    {
                        extractedValuables.Add(runEvent.Valuable.RuntimeId);
                        if (runEvent.Player != null)
                        {
                            extractedBy[runEvent.Valuable.RuntimeId] = runEvent.Player;
                        }
                    }
                    break;
                case RunEventType.ValuableDamaged:
                    if (runEvent.Valuable != null)
                    {
                        damagedValuables.Add(runEvent.Valuable.RuntimeId);
                    }

                    if (runEvent.DeltaValue.HasValue && runEvent.DeltaValue.Value < 0)
                    {
                        AddValueLost(valueLostByValuable, runEvent.Valuable?.RuntimeId, -runEvent.DeltaValue.Value);
                    }
                    break;
                case RunEventType.ValuableDestroyed:
                    if (runEvent.Valuable != null)
                    {
                        destroyedValuables.Add(runEvent.Valuable.RuntimeId);
                        AddValueLost(valueLostByValuable, runEvent.Valuable.RuntimeId, ValueFor(latestValuables, runEvent.Valuable.RuntimeId));
                    }
                    break;
                case RunEventType.OrbExtracted:
                    if (runEvent.Valuable != null && extractedOrbs.Add(runEvent.Valuable.RuntimeId))
                    {
                        orbExtractedValue += runEvent.Valuable.ValueAtEvent ?? 0;
                    }
                    break;
                case RunEventType.OrbDestroyed:
                    if (runEvent.Valuable != null && destroyedOrbs.Add(runEvent.Valuable.RuntimeId))
                    {
                        orbLostValue += runEvent.Valuable.ValueAtEvent ?? 0;
                    }
                    break;
                case RunEventType.CosmeticObjectExisting:
                    if (runEvent.Valuable != null)
                    {
                        cosmeticObjectsExisting[runEvent.Valuable.RuntimeId] = Merge(cosmeticObjectsExisting, runEvent.Valuable);
                    }
                    break;
                case RunEventType.CosmeticObjectFound:
                    if (runEvent.Valuable != null)
                    {
                        cosmeticObjectsFound[runEvent.Valuable.RuntimeId] = Merge(cosmeticObjectsFound, runEvent.Valuable);
                    }
                    break;
                case RunEventType.MonsterDamaged:
                    monsterDamageTaken += runEvent.DamageAmount ?? 0;
                    break;
                case RunEventType.MonsterKilled:
                    killedMonsters.Add(TagValue(runEvent, "monsterId", runEvent.Message ?? runEvent.Timestamp.ToUnixTimeMilliseconds().ToString()));
                    break;
                case RunEventType.PlayerDamaged:
                    playerDamageTaken += runEvent.DamageAmount ?? 0;
                    if (runEvent.Player != null)
                    {
                        GetPlayer(players, runEvent.Player).DamageTaken += runEvent.DamageAmount ?? 0;
                    }
                    break;
            }
        }

        foreach (KeyValuePair<string, PlayerRef> attribution in cartedBy)
        {
            PlayerAccumulator player = GetPlayer(players, attribution.Value);
            player.CartOrCashoutValuables.Add(attribution.Key);
        }

        foreach (KeyValuePair<string, PlayerRef> attribution in extractedBy)
        {
            PlayerRef playerRef = cartedBy.TryGetValue(attribution.Key, out PlayerRef? lockedPlayer) ? lockedPlayer : attribution.Value;
            PlayerAccumulator player = GetPlayer(players, playerRef);
            player.ExtractedValuables.Add(attribution.Key);
            if (!cartedBy.ContainsKey(attribution.Key))
            {
                player.CartOrCashoutValuables.Add(attribution.Key);
            }
        }

        GlobalReportSummary global = new GlobalReportSummary
        {
            ObjectsAtStart = initialValuables.Count,
            ObjectsAtStartValue = initialValuables.Values.Sum(v => v.ValueAtEvent ?? 0),
            ObjectsExtracted = extractedValuables.Count,
            ObjectsExtractedValue = extractedValuables.Sum(id => ValueFor(latestValuables, id)),
            ObjectsDetected = detectedValuables.Count,
            ObjectsDetectedPercent = initialValuables.Count == 0 ? 0 : Math.Round((double)detectedValuables.Count / initialValuables.Count * 100, 2),
            ObjectsMissed = Math.Max(0, initialValuables.Count - detectedValuables.Count),
            ObjectsDamaged = damagedValuables.Count,
            ObjectsDestroyed = destroyedValuables.Count,
            ObjectsValueLost = valueLostByValuable.Sum(pair => Math.Min(pair.Value, ValueFor(initialValuables, pair.Key) == 0 ? pair.Value : ValueFor(initialValuables, pair.Key))),
            OrbsCollected = extractedOrbs.Count,
            OrbsDestroyed = destroyedOrbs.Count,
            OrbsExtractedValue = orbExtractedValue,
            OrbsLostValue = orbLostValue,
            CosmeticObjectsExisting = cosmeticObjectsExisting.Count,
            CosmeticObjectsFound = cosmeticObjectsFound.Count,
            MonsterDamageTaken = monsterDamageTaken,
            MonstersKilled = killedMonsters.Count,
            PlayerDamageTaken = playerDamageTaken
        };

        List<PlayerReportSummary> playerSummaries = players.Values
            .OrderBy(p => p.Player.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(p => p.ToSummary(latestValuables))
            .ToList();

        return new RunReportSummary(
            global,
            playerSummaries,
            cosmeticObjectsExisting.Values.OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            cosmeticObjectsFound.Values.OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static void AddValueLost(Dictionary<string, int> values, string? runtimeId, int valueLost)
    {
        if (string.IsNullOrWhiteSpace(runtimeId) || valueLost <= 0)
        {
            return;
        }

        values[runtimeId] = values.TryGetValue(runtimeId, out int previous) ? previous + valueLost : valueLost;
    }

    private static PlayerAccumulator GetPlayer(Dictionary<string, PlayerAccumulator> players, PlayerRef playerRef)
    {
        if (!players.TryGetValue(playerRef.Id, out PlayerAccumulator? player))
        {
            player = new PlayerAccumulator(playerRef);
            players.Add(playerRef.Id, player);
        }

        return player;
    }

    private static ValuableRef Merge(Dictionary<string, ValuableRef> refs, ValuableRef next)
    {
        if (!refs.TryGetValue(next.RuntimeId, out ValuableRef? previous))
        {
            return next;
        }

        return new ValuableRef(
            next.RuntimeId,
            string.IsNullOrWhiteSpace(next.Name) ? previous.Name : next.Name,
            next.ValueAtEvent ?? previous.ValueAtEvent,
            next.WeightAtEvent ?? previous.WeightAtEvent);
    }

    private static int ValueFor(Dictionary<string, ValuableRef> refs, string runtimeId)
    {
        return refs.TryGetValue(runtimeId, out ValuableRef? valuable) ? valuable.ValueAtEvent ?? 0 : 0;
    }

    private static float WeightFor(Dictionary<string, ValuableRef> refs, string runtimeId)
    {
        return refs.TryGetValue(runtimeId, out ValuableRef? valuable) ? valuable.WeightAtEvent ?? 0 : 0;
    }

    private static string TagValue(RunEvent runEvent, string key, string fallback)
    {
        return runEvent.Tags.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;
    }

    private sealed class PlayerAccumulator
    {
        public PlayerAccumulator(PlayerRef player)
        {
            Player = player;
        }

        public PlayerRef Player { get; }

        public HashSet<string> CartOrCashoutValuables { get; } = new HashSet<string>(StringComparer.Ordinal);

        public HashSet<string> ExtractedValuables { get; } = new HashSet<string>(StringComparer.Ordinal);

        public Dictionary<string, ValuableRef> DetectedValuables { get; } = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);

        public int DamageTaken { get; set; }

        public PlayerReportSummary ToSummary(Dictionary<string, ValuableRef> latestValuables)
        {
            int cartOrCashoutValue = CartOrCashoutValuables.Sum(id => ValueFor(latestValuables, id));
            int extractedValue = ExtractedValuables.Sum(id => ValueFor(latestValuables, id));
            float extractedWeight = ExtractedValuables.Sum(id => WeightFor(latestValuables, id));

            return new PlayerReportSummary
            {
                PlayerId = Player.Id,
                DisplayName = Player.DisplayName,
                ObjectsPutInCartOrCashout = CartOrCashoutValuables.Count,
                ObjectsPutInCartOrCashoutValue = cartOrCashoutValue,
                ExtractedObjectWeight = extractedWeight,
                AverageExtractedObjectWeight = ExtractedValuables.Count == 0 ? 0 : extractedWeight / ExtractedValuables.Count,
                AverageExtractedObjectValue = ExtractedValuables.Count == 0 ? 0 : extractedValue / ExtractedValuables.Count,
                ObjectsDetected = DetectedValuables.Count,
                ObjectsDetectedValue = DetectedValuables.Values.Sum(v => v.ValueAtEvent ?? ValueFor(latestValuables, v.RuntimeId)),
                DamageDealt = 0,
                DamageTaken = DamageTaken
            };
        }
    }
}
