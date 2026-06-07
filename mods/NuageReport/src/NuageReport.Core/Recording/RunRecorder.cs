using System;
using System.Collections.Generic;
using NuageReport.Core.Model;

namespace NuageReport.Core.Recording;

public sealed class RunRecorder : IRunEventSink
{
    private readonly IClock _clock;
    private readonly List<RunEvent> _events = new List<RunEvent>();
    private readonly Dictionary<string, ValuableRef> _spawnedValuables = new Dictionary<string, ValuableRef>(StringComparer.Ordinal);
    private readonly HashSet<string> _discoveredValuables = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _firstCartedValuables = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _extractedValuables = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _destroyedValuables = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string, PlayerRef> _lockedValuableAttribution = new Dictionary<string, PlayerRef>(StringComparer.Ordinal);
    private readonly HashSet<string> _spawnedOrbs = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _extractedOrbs = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _destroyedOrbs = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _cosmeticObjectsExisting = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _cosmeticObjectsFound = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _killedMonsters = new HashSet<string>(StringComparer.Ordinal);
    private string? _activeRunId;
    private DateTimeOffset _startedAt;
    private DateTimeOffset? _endedAt;

    public RunRecorder(IClock clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public event Action<RunEvent>? EventRecorded;

    public bool IsActive => _activeRunId != null;

    public string? ActiveRunId => _activeRunId;

    public int EventVersion { get; private set; }

    public void StartRun(string runId, string? levelName)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new ArgumentException("Run id is required.", nameof(runId));
        }

        _activeRunId = runId;
        _startedAt = _clock.UtcNow;
        _endedAt = null;
        EventVersion = 0;
        _events.Clear();
        _spawnedValuables.Clear();
        _discoveredValuables.Clear();
        _firstCartedValuables.Clear();
        _extractedValuables.Clear();
        _destroyedValuables.Clear();
        _lockedValuableAttribution.Clear();
        _spawnedOrbs.Clear();
        _extractedOrbs.Clear();
        _destroyedOrbs.Clear();
        _cosmeticObjectsExisting.Clear();
        _cosmeticObjectsFound.Clear();
        _killedMonsters.Clear();

        Record(new RunEvent(RunEventType.LevelStarted, _startedAt, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Message = "Level started."
        });
    }

    public bool TryRecordValuableSpawned(ValuableRef valuable, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive)
        {
            return false;
        }

        if (_spawnedValuables.TryGetValue(valuable.RuntimeId, out ValuableRef? previous))
        {
            _spawnedValuables[valuable.RuntimeId] = Merge(previous, valuable);
            if ((valuable.ValueAtEvent != null && previous.ValueAtEvent != valuable.ValueAtEvent) ||
                (valuable.WeightAtEvent != null && previous.WeightAtEvent != valuable.WeightAtEvent))
            {
                Record(new RunEvent(RunEventType.ValuableValueUpdated, _clock.UtcNow, ConfidenceLevel.High)
                {
                    LevelName = levelName,
                    Valuable = _spawnedValuables[valuable.RuntimeId],
                    Message = "Valuable value/weight updated."
                });
            }

            return false;
        }

        _spawnedValuables.Add(valuable.RuntimeId, valuable);
        Record(new RunEvent(RunEventType.ValuableSpawned, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = valuable,
            Message = "Valuable spawned."
        });

        return true;
    }

    public bool TryRecordValuableDiscovered(ValuableRef valuable, PlayerRef? player = null, ConfidenceLevel confidence = ConfidenceLevel.High, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive || !_discoveredValuables.Add(valuable.RuntimeId))
        {
            return false;
        }

        Record(new RunEvent(RunEventType.ValuableDiscovered, _clock.UtcNow, confidence)
        {
            LevelName = levelName,
            Valuable = valuable,
            Player = player,
            Message = player == null ? "Valuable discovered." : "Valuable discovered by player."
        });

        return true;
    }

    public bool TryRecordFirstCarted(ValuableRef valuable, string? levelName = null)
    {
        return TryRecordFirstCarted(valuable, null, ConfidenceLevel.High, levelName);
    }

    public bool TryRecordFirstCarted(ValuableRef valuable, PlayerRef? player, ConfidenceLevel confidence = ConfidenceLevel.Medium, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive || !_firstCartedValuables.Add(valuable.RuntimeId))
        {
            return false;
        }

        LockAttributionIfAvailable(valuable.RuntimeId, player);

        Record(new RunEvent(RunEventType.ValuableFirstCarted, _clock.UtcNow, confidence)
        {
            LevelName = levelName,
            Valuable = valuable,
            Player = GetLockedAttribution(valuable.RuntimeId) ?? player,
            Message = "Valuable entered a cart or cashout zone for the first confirmed time."
        });

        return true;
    }

    public bool TryRecordValuableExtracted(ValuableRef valuable, PlayerRef? player = null, ConfidenceLevel confidence = ConfidenceLevel.High, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive || !_extractedValuables.Add(valuable.RuntimeId))
        {
            return false;
        }

        LockAttributionIfAvailable(valuable.RuntimeId, player);

        Record(new RunEvent(RunEventType.ValuableExtracted, _clock.UtcNow, confidence)
        {
            LevelName = levelName,
            Valuable = valuable,
            Player = GetLockedAttribution(valuable.RuntimeId) ?? player,
            Message = player == null ? "Valuable extracted." : "Valuable extracted with player attribution."
        });

        return true;
    }

    public void RecordValuableDamaged(ValuableRef valuable, int valueLost, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive)
        {
            return;
        }

        int normalizedValueLost = Math.Max(0, valueLost);
        Record(new RunEvent(RunEventType.ValuableDamaged, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = valuable,
            DeltaValue = normalizedValueLost == 0 ? 0 : -normalizedValueLost,
            Message = normalizedValueLost == 0 ? "Valuable damaged." : "Valuable lost value from damage."
        });
    }

    public bool TryRecordValuableDestroyed(ValuableRef valuable, string? levelName = null)
    {
        if (valuable == null)
        {
            throw new ArgumentNullException(nameof(valuable));
        }

        if (!IsActive || !_destroyedValuables.Add(valuable.RuntimeId))
        {
            return false;
        }

        Record(new RunEvent(RunEventType.ValuableDestroyed, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = valuable,
            Message = "Valuable destroyed."
        });

        return true;
    }

    public bool TryRecordOrbSpawned(ValuableRef orb, string? rarity = null, string? levelName = null)
    {
        if (orb == null)
        {
            throw new ArgumentNullException(nameof(orb));
        }

        if (!IsActive || !_spawnedOrbs.Add(orb.RuntimeId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.OrbSpawned, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = orb,
            Message = "Monster loot orb spawned."
        };
        AddTag(runEvent, "rarity", rarity);
        Record(runEvent);

        return true;
    }

    public bool TryRecordOrbExtracted(ValuableRef orb, string? rarity = null, string? levelName = null)
    {
        if (orb == null)
        {
            throw new ArgumentNullException(nameof(orb));
        }

        if (!IsActive || !_extractedOrbs.Add(orb.RuntimeId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.OrbExtracted, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = orb,
            Message = "Monster loot orb extracted."
        };
        AddTag(runEvent, "rarity", rarity);
        Record(runEvent);

        return true;
    }

    public bool TryRecordOrbDestroyed(ValuableRef orb, string? rarity = null, string? levelName = null)
    {
        if (orb == null)
        {
            throw new ArgumentNullException(nameof(orb));
        }

        if (!IsActive || !_destroyedOrbs.Add(orb.RuntimeId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.OrbDestroyed, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = orb,
            Message = "Monster loot orb destroyed."
        };
        AddTag(runEvent, "rarity", rarity);
        Record(runEvent);

        return true;
    }

    public bool TryRecordCosmeticObjectExisting(ValuableRef cosmeticObject, string? rarity = null, string? levelName = null)
    {
        if (cosmeticObject == null)
        {
            throw new ArgumentNullException(nameof(cosmeticObject));
        }

        if (!IsActive || !_cosmeticObjectsExisting.Add(cosmeticObject.RuntimeId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.CosmeticObjectExisting, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = cosmeticObject,
            Message = "Cosmetic object existed in the level."
        };
        AddTag(runEvent, "rarity", rarity);
        Record(runEvent);

        return true;
    }

    public bool TryRecordCosmeticObjectFound(ValuableRef cosmeticObject, string? rarity = null, string? levelName = null)
    {
        if (cosmeticObject == null)
        {
            throw new ArgumentNullException(nameof(cosmeticObject));
        }

        if (!IsActive || !_cosmeticObjectsFound.Add(cosmeticObject.RuntimeId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.CosmeticObjectFound, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Valuable = cosmeticObject,
            Message = "Cosmetic object was found/extracted."
        };
        AddTag(runEvent, "rarity", rarity);
        Record(runEvent);

        return true;
    }

    public void RecordMonsterDamaged(string monsterId, string monsterName, int damageAmount, string? levelName = null)
    {
        if (string.IsNullOrWhiteSpace(monsterId) || damageAmount <= 0 || !IsActive)
        {
            return;
        }

        RunEvent runEvent = new RunEvent(RunEventType.MonsterDamaged, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            DamageAmount = damageAmount,
            Message = "Monster took damage."
        };
        AddTag(runEvent, "monsterId", monsterId);
        AddTag(runEvent, "monsterName", string.IsNullOrWhiteSpace(monsterName) ? monsterId : monsterName);
        Record(runEvent);
    }

    public bool TryRecordMonsterKilled(string monsterId, string monsterName, string? levelName = null)
    {
        if (string.IsNullOrWhiteSpace(monsterId) || !IsActive || !_killedMonsters.Add(monsterId))
        {
            return false;
        }

        RunEvent runEvent = new RunEvent(RunEventType.MonsterKilled, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Message = "Monster killed."
        };
        AddTag(runEvent, "monsterId", monsterId);
        AddTag(runEvent, "monsterName", string.IsNullOrWhiteSpace(monsterName) ? monsterId : monsterName);
        Record(runEvent);

        return true;
    }

    public void RecordPlayerDamaged(PlayerRef player, int damageAmount, string? levelName = null)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (damageAmount <= 0 || !IsActive)
        {
            return;
        }

        Record(new RunEvent(RunEventType.PlayerDamaged, _clock.UtcNow, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Player = player,
            DamageAmount = damageAmount,
            Message = "Player took damage."
        });
    }

    public void Record(RunEvent runEvent)
    {
        if (runEvent == null)
        {
            throw new ArgumentNullException(nameof(runEvent));
        }

        _events.Add(runEvent);
        EventVersion++;
        EventRecorded?.Invoke(runEvent);
    }

    public RunReport EndRun(string? levelName = null)
    {
        if (_activeRunId == null)
        {
            throw new InvalidOperationException("Cannot end a run before StartRun has been called.");
        }

        _endedAt = _clock.UtcNow;
        Record(new RunEvent(RunEventType.LevelEnded, _endedAt.Value, ConfidenceLevel.High)
        {
            LevelName = levelName,
            Message = "Level ended."
        });

        RunReport report = Snapshot();
        _activeRunId = null;
        return report;
    }

    public RunReport Snapshot()
    {
        if (_activeRunId == null)
        {
            throw new InvalidOperationException("No active run is available.");
        }

        return new RunReport(_activeRunId, _startedAt, _endedAt, _events.ToArray());
    }

    private void LockAttributionIfAvailable(string runtimeId, PlayerRef? player)
    {
        if (player != null && !_lockedValuableAttribution.ContainsKey(runtimeId))
        {
            _lockedValuableAttribution.Add(runtimeId, player);
        }
    }

    private PlayerRef? GetLockedAttribution(string runtimeId)
    {
        return _lockedValuableAttribution.TryGetValue(runtimeId, out PlayerRef? player) ? player : null;
    }

    private static ValuableRef Merge(ValuableRef previous, ValuableRef next)
    {
        return new ValuableRef(
            previous.RuntimeId,
            string.IsNullOrWhiteSpace(next.Name) ? previous.Name : next.Name,
            next.ValueAtEvent ?? previous.ValueAtEvent,
            next.WeightAtEvent ?? previous.WeightAtEvent);
    }

    private static void AddTag(RunEvent runEvent, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            runEvent.Tags[key] = value;
        }
    }
}
