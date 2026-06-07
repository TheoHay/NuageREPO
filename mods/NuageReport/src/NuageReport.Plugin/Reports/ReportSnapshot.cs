using System;
using System.Globalization;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

namespace NuageReport.Plugin.Reports;

internal sealed class ReportSnapshot
{
    private const string SchemaVersionKey = "schemaVersion";
    private const string ModVersionKey = "modVersion";
    private const string RunIdKey = "runId";
    private const string LevelIndexKey = "levelIndex";
    private const string LevelNameKey = "levelName";
    private const string ReportKindKey = "reportKind";
    private const string SpoilerModeKey = "spoilerMode";
    private const string GeneratedAtUtcKey = "generatedAtUtc";
    private const string JsonPayloadKey = "jsonPayload";
    private const string DisplayTextKey = "displayText";
    private const string ContentHashKey = "contentHash";

    public ReportSnapshot(
        string modVersion,
        string runId,
        int? levelIndex,
        string? levelName,
        ReportKind reportKind,
        ReportSpoilerMode spoilerMode,
        DateTimeOffset generatedAtUtc,
        string jsonPayload,
        string displayText)
    {
        ModVersion = string.IsNullOrWhiteSpace(modVersion) ? "unknown" : modVersion;
        RunId = string.IsNullOrWhiteSpace(runId) ? "unknown" : runId;
        LevelIndex = levelIndex;
        LevelName = levelName;
        ReportKind = reportKind;
        SpoilerMode = spoilerMode;
        GeneratedAtUtc = generatedAtUtc;
        JsonPayload = jsonPayload ?? string.Empty;
        DisplayText = displayText ?? string.Empty;
        ContentHash = CalculateContentHash(
            ModVersion,
            RunId,
            LevelIndex,
            LevelName,
            ReportKind,
            SpoilerMode,
            JsonPayload,
            DisplayText);
    }

    public int SchemaVersion => 1;

    public string ModVersion { get; }

    public string RunId { get; }

    public int? LevelIndex { get; }

    public string? LevelName { get; }

    public ReportKind ReportKind { get; }

    public ReportSpoilerMode SpoilerMode { get; }

    public DateTimeOffset GeneratedAtUtc { get; }

    public string JsonPayload { get; }

    public string DisplayText { get; }

    public string ContentHash { get; }

    public PhotonHashtable ToHashtable()
    {
        PhotonHashtable table = new PhotonHashtable
        {
            [SchemaVersionKey] = SchemaVersion,
            [ModVersionKey] = ModVersion,
            [RunIdKey] = RunId,
            [ReportKindKey] = ReportKind.ToString(),
            [SpoilerModeKey] = SpoilerMode.ToString(),
            [GeneratedAtUtcKey] = GeneratedAtUtc.ToString("O", CultureInfo.InvariantCulture),
            [JsonPayloadKey] = JsonPayload,
            [DisplayTextKey] = DisplayText,
            [ContentHashKey] = ContentHash
        };

        if (LevelIndex.HasValue)
        {
            table[LevelIndexKey] = LevelIndex.Value;
        }

        if (!string.IsNullOrWhiteSpace(LevelName))
        {
            table[LevelNameKey] = LevelName;
        }

        return table;
    }

    public static bool TryFromHashtable(object? value, out ReportSnapshot? snapshot)
    {
        snapshot = null;
        if (value is not PhotonHashtable table)
        {
            return false;
        }

        string? runId = ReadString(table, RunIdKey);
        string? reportKindText = ReadString(table, ReportKindKey);
        string? spoilerModeText = ReadString(table, SpoilerModeKey);
        string? generatedAtText = ReadString(table, GeneratedAtUtcKey);
        if (string.IsNullOrWhiteSpace(runId) ||
            !Enum.TryParse(reportKindText, ignoreCase: true, out ReportKind reportKind) ||
            !Enum.TryParse(spoilerModeText, ignoreCase: true, out ReportSpoilerMode spoilerMode) ||
            !DateTimeOffset.TryParse(generatedAtText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset generatedAtUtc))
        {
            return false;
        }

        snapshot = new ReportSnapshot(
            ReadString(table, ModVersionKey) ?? "unknown",
            runId,
            ReadInt(table, LevelIndexKey),
            ReadString(table, LevelNameKey),
            reportKind,
            spoilerMode,
            generatedAtUtc,
            ReadString(table, JsonPayloadKey) ?? string.Empty,
            ReadString(table, DisplayTextKey) ?? string.Empty);
        return true;
    }

    private static string? ReadString(PhotonHashtable table, string key)
    {
        return table.TryGetValue(key, out object? value) ? value as string : null;
    }

    private static int? ReadInt(PhotonHashtable table, string key)
    {
        if (!table.TryGetValue(key, out object? value))
        {
            return null;
        }

        return value switch
        {
            int intValue => intValue,
            short shortValue => shortValue,
            byte byteValue => byteValue,
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) => parsed,
            _ => null
        };
    }

    private static string CalculateContentHash(
        string modVersion,
        string runId,
        int? levelIndex,
        string? levelName,
        ReportKind reportKind,
        ReportSpoilerMode spoilerMode,
        string jsonPayload,
        string displayText)
    {
        ulong hash = 14695981039346656037;
        Add(ref hash, modVersion);
        Add(ref hash, runId);
        Add(ref hash, levelIndex?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
        Add(ref hash, levelName ?? string.Empty);
        Add(ref hash, reportKind.ToString());
        Add(ref hash, spoilerMode.ToString());
        Add(ref hash, jsonPayload);
        Add(ref hash, displayText);
        return hash.ToString("x16", CultureInfo.InvariantCulture);
    }

    private static void Add(ref ulong hash, string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            hash ^= value[i];
            hash *= 1099511628211;
        }

        hash ^= 31;
        hash *= 1099511628211;
    }
}
