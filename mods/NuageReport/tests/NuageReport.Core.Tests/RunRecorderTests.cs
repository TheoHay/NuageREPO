using NuageReport.Core.Model;
using NuageReport.Core.Recording;
using NuageReport.Core.Reporting;
using Xunit;

namespace NuageReport.Core.Tests;

public sealed class RunRecorderTests
{
    [Fact]
    public void TryRecordFirstCarted_DeduplicatesValuableRuntimeId()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        recorder.StartRun("run-1", "level");

        ValuableRef valuable = new ValuableRef("runtime-1", "Vase", 1200);

        bool first = recorder.TryRecordFirstCarted(valuable);
        bool second = recorder.TryRecordFirstCarted(valuable);

        RunReport report = recorder.Snapshot();

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(1, report.FirstCartedCount);
    }

    [Fact]
    public void Summary_UsesFirstCartedPlayerForLaterExtraction()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        PlayerRef firstPlayer = new PlayerRef("player-1", "Ada");
        PlayerRef laterPlayer = new PlayerRef("player-2", "Grace");
        ValuableRef valuable = new ValuableRef("valuable-1", "Vase", 100, 2.5f);

        recorder.StartRun("run-attribution", "level");
        recorder.TryRecordValuableSpawned(valuable);
        recorder.TryRecordFirstCarted(valuable, firstPlayer);
        recorder.TryRecordValuableExtracted(valuable, laterPlayer);

        RunReportSummary summary = recorder.EndRun("level").Summary;

        Assert.Single(summary.Players);
        PlayerReportSummary firstPlayerSummary = Assert.Single(summary.Players, player => player.PlayerId == firstPlayer.Id);

        Assert.Equal(1, firstPlayerSummary.ObjectsPutInCartOrCashout);
        Assert.Equal(2.5f, firstPlayerSummary.ExtractedObjectWeight);
        Assert.DoesNotContain(summary.Players, player => player.PlayerId == laterPlayer.Id);
    }

    [Fact]
    public void Summary_CalculatesGlobalAndPlayerStats()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        PlayerRef player = new PlayerRef("player-1", "Ada");
        ValuableRef vase = new ValuableRef("valuable-1", "Vase", 100, 2.5f);
        ValuableRef statue = new ValuableRef("valuable-2", "Statue", 1000, 8f);

        recorder.StartRun("run-2", "level");
        recorder.TryRecordValuableSpawned(vase);
        recorder.TryRecordValuableSpawned(statue);
        recorder.TryRecordValuableDiscovered(vase, player, ConfidenceLevel.Medium);
        recorder.TryRecordFirstCarted(vase, player);
        recorder.TryRecordValuableExtracted(vase, player);
        recorder.RecordValuableDamaged(new ValuableRef("valuable-2", "Statue", 800, 8f), 200);
        recorder.TryRecordValuableDestroyed(new ValuableRef("valuable-2", "Statue", 800, 8f));
        recorder.TryRecordOrbExtracted(new ValuableRef("orb-1", "Common Orb"), "Common");
        recorder.RecordMonsterDamaged("monster-1", "Enemy", 40);
        recorder.TryRecordMonsterKilled("monster-1", "Enemy");
        recorder.RecordPlayerDamaged(player, 15);

        RunReport report = recorder.EndRun("level");
        RunReportSummary summary = report.Summary;

        Assert.Equal(2, summary.Global.ObjectsAtStart);
        Assert.Equal(1100, summary.Global.ObjectsAtStartValue);
        Assert.Equal(1, summary.Global.ObjectsExtracted);
        Assert.Equal(100, summary.Global.ObjectsExtractedValue);
        Assert.Equal(1, summary.Global.ObjectsDetected);
        Assert.Equal(50, summary.Global.ObjectsDetectedPercent);
        Assert.Equal(1, summary.Global.ObjectsMissed);
        Assert.Equal(1, summary.Global.ObjectsDamaged);
        Assert.Equal(1, summary.Global.ObjectsDestroyed);
        Assert.Equal(1000, summary.Global.ObjectsValueLost);
        Assert.Equal(1, summary.Global.OrbsCollected);
        Assert.Equal(40, summary.Global.MonsterDamageTaken);
        Assert.Equal(1, summary.Global.MonstersKilled);
        Assert.Equal(15, summary.Global.PlayerDamageTaken);

        PlayerReportSummary playerSummary = Assert.Single(summary.Players);
        Assert.Equal("Ada", playerSummary.DisplayName);
        Assert.Equal(1, playerSummary.ObjectsPutInCartOrCashout);
        Assert.Equal(100, playerSummary.ObjectsPutInCartOrCashoutValue);
        Assert.Equal(2.5f, playerSummary.ExtractedObjectWeight);
        Assert.Equal(100, playerSummary.AverageExtractedObjectValue);
        Assert.Equal(1, playerSummary.ObjectsDetected);
        Assert.Equal(100, playerSummary.ObjectsDetectedValue);
        Assert.Equal(15, playerSummary.DamageTaken);
    }

    [Fact]
    public void JsonReportFormatter_WritesSummaryWithoutRawEvents()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        recorder.StartRun("run-json", "level");
        recorder.TryRecordValuableSpawned(new ValuableRef("valuable-1", "Vase", 100));

        RunReport report = recorder.EndRun("level");
        string json = new JsonReportFormatter().Format(report);

        Assert.Contains("\"global\"", json);
        Assert.Contains("\"objectsAtStart\": 1", json);
        Assert.DoesNotContain("\"events\"", json);
        Assert.DoesNotContain("\"ValuableSpawned\"", json);
    }

    [Fact]
    public void DisplayReportFormatter_RendersRequestedGlobalAndPlayerData()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        PlayerRef player = new PlayerRef("player-1", "Ada");
        ValuableRef valuable = new ValuableRef("valuable-1", "Vase", 1234, 2.5f);
        ValuableRef extractedOrb = new ValuableRef("orb-1", "Common Orb", 250);
        ValuableRef destroyedOrb = new ValuableRef("orb-2", "Rare Orb", 50);

        recorder.StartRun("run-live-debug", "level");
        recorder.TryRecordValuableSpawned(valuable);
        recorder.TryRecordValuableDiscovered(valuable, player);
        recorder.TryRecordFirstCarted(valuable, player);
        recorder.TryRecordValuableExtracted(valuable, player);
        recorder.TryRecordOrbExtracted(extractedOrb, "Common");
        recorder.TryRecordOrbDestroyed(destroyedOrb, "Rare");
        recorder.RecordMonsterDamaged("monster-1", "Enemy", 40);
        recorder.TryRecordMonsterKilled("monster-1", "Enemy");
        recorder.RecordPlayerDamaged(player, 15);

        string liveReport = new DisplayReportFormatter().Format(recorder.Snapshot(), DisplayReportMode.Live);

        Assert.Contains("GLOBAL DATA", liveReport);
        Assert.Contains("Objects in map: 1 ($1234)", liveReport);
        Assert.Contains("Objects extracted: 1 ($1234)", liveReport);
        Assert.Contains("Objects detected: 1 / 1 (100%)", liveReport);
        Assert.Contains("Objects missed: 0", liveReport);
        Assert.Contains("Objects damaged: 0", liveReport);
        Assert.Contains("Objects destroyed: 0", liveReport);
        Assert.Contains("Total value lost: $0", liveReport);
        Assert.Contains("Monster loot orbs collected: 1 ($250)", liveReport);
        Assert.Contains("Monster loot orbs destroyed: 1 ($50 lost)", liveReport);
        Assert.Contains("Damage dealt to monsters: 40", liveReport);
        Assert.Contains("Monsters killed: 1", liveReport);
        Assert.Contains("Damage taken by players: 15", liveReport);
        Assert.Contains("PLAYER DATA", liveReport);
        Assert.Contains("Ada", liveReport);
        Assert.Contains("Cart/cashout objects: 1 ($1234)", liveReport);
        Assert.Contains("Extracted weight: 2.5 total, 2.5 avg/object", liveReport);
        Assert.Contains("Average extracted value: $1234/object", liveReport);
        Assert.Contains("Objects detected: 1 ($1234)", liveReport);
        Assert.Contains("Damage taken: 15", liveReport);
        Assert.DoesNotContain("RUN INFO", liveReport);
        Assert.DoesNotContain("Report: Live report", liveReport);
        Assert.DoesNotContain("Run: run-live-debug", liveReport);
        Assert.DoesNotContain("Damage dealt/taken", liveReport);
    }

    [Fact]
    public void LiveReportPayloadFormatter_IncludesValueTotals()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        ValuableRef valuable = new ValuableRef("valuable-1", "Vase", 1234);

        recorder.StartRun("run-live-payload", "level");
        recorder.TryRecordValuableSpawned(valuable);
        recorder.TryRecordValuableExtracted(valuable);

        string json = new LiveReportPayloadFormatter().Format(recorder.Snapshot());

        Assert.Contains("\"objectsExtractedValue\": 1234", json);
        Assert.DoesNotContain("\"events\"", json);
    }

    [Fact]
    public void Summary_TracksDestroyedOrbLostValueSeparately()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());

        recorder.StartRun("run-orbs", "level");
        recorder.TryRecordOrbExtracted(new ValuableRef("orb-1", "Enemy Valuable - Small", 125), "Small");
        recorder.TryRecordOrbDestroyed(new ValuableRef("orb-2", "Enemy Valuable - Medium", 250), "Medium");

        RunReportSummary summary = recorder.EndRun("level").Summary;

        Assert.Equal(1, summary.Global.OrbsCollected);
        Assert.Equal(1, summary.Global.OrbsDestroyed);
        Assert.Equal(125, summary.Global.OrbsExtractedValue);
        Assert.Equal(250, summary.Global.OrbsLostValue);
        Assert.Equal(0, summary.Global.ObjectsValueLost);
    }

    [Fact]
    public void Summary_CountsDamageForUnspawnedGeneratedValuable()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());

        recorder.StartRun("run-surplus-damage", "level");
        recorder.RecordValuableDamaged(new ValuableRef("surplus-1", "Surplus Valuable", 500), 75);

        RunReportSummary summary = recorder.EndRun("level").Summary;

        Assert.Equal(0, summary.Global.ObjectsAtStart);
        Assert.Equal(1, summary.Global.ObjectsDamaged);
        Assert.Equal(75, summary.Global.ObjectsValueLost);
    }

    [Fact]
    public void Summary_TracksCosmeticObjectsSeparately()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        ValuableRef cosmeticOne = new ValuableRef("cosmetic-1", "Cosmetic World Object - Common", null, 3.5f);
        ValuableRef cosmeticTwo = new ValuableRef("cosmetic-2", "Cosmetic World Object - Rare", null, 3.5f);

        recorder.StartRun("run-cosmetics", "level");
        recorder.TryRecordCosmeticObjectExisting(cosmeticOne, "Common");
        recorder.TryRecordCosmeticObjectExisting(cosmeticTwo, "Rare");
        recorder.TryRecordCosmeticObjectFound(cosmeticTwo, "Rare");

        RunReport report = recorder.EndRun("level");
        string json = new JsonReportFormatter().Format(report);

        Assert.Equal(2, report.Summary.Global.CosmeticObjectsExisting);
        Assert.Equal(1, report.Summary.Global.CosmeticObjectsFound);
        Assert.Equal(2, report.Summary.CosmeticObjectsExisting.Count);
        Assert.Single(report.Summary.CosmeticObjectsFound);
        Assert.Contains("\"cosmeticObjects\"", json);
        Assert.Contains("\"existing\"", json);
        Assert.Contains("\"found\"", json);
    }

    [Fact]
    public void Summary_IsCachedForSnapshotLifetime()
    {
        RunRecorder recorder = new RunRecorder(new SystemClock());
        recorder.StartRun("run-summary-cache", "level");
        recorder.TryRecordValuableSpawned(new ValuableRef("valuable-1", "Vase", 100));

        RunReport report = recorder.Snapshot();

        Assert.Same(report.Summary, report.Summary);
    }

    [Fact]
    public void Constructor_DefensivelyCopiesEventListBeforeCachingSummary()
    {
        List<RunEvent> events = new List<RunEvent>
        {
            new RunEvent(RunEventType.ValuableSpawned, DateTimeOffset.UtcNow, ConfidenceLevel.High)
            {
                Valuable = new ValuableRef("valuable-1", "Vase", 100)
            }
        };
        RunReport report = new RunReport("run-defensive-copy", DateTimeOffset.UtcNow, null, events);

        events.Add(new RunEvent(RunEventType.ValuableSpawned, DateTimeOffset.UtcNow, ConfidenceLevel.High)
        {
            Valuable = new ValuableRef("valuable-2", "Statue", 200)
        });

        Assert.Single(report.Events);
        Assert.Equal(1, report.Summary.Global.ObjectsAtStart);
        Assert.Equal(100, report.Summary.Global.ObjectsAtStartValue);
    }
}
