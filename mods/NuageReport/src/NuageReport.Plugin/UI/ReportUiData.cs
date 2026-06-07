using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NuageReport.Plugin.UI;

#pragma warning disable 0649

[Serializable]
internal sealed class ReportUiData
{
    public int schemaVersion;
    public string runId = string.Empty;
    public string startedAt = string.Empty;
    public string endedAt = string.Empty;
    public ReportUiGlobal? global;
    public ReportUiPlayer[]? players;
    public ReportUiCosmeticObjects? cosmeticObjects;

    public static bool TryParse(string json, out ReportUiData? data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            object? root = new ReportJsonReader(json).Read();
            if (root is not Dictionary<string, object?> map)
            {
                return false;
            }

            data = FromMap(map);
            return data.global != null;
        }
        catch
        {
            data = null;
            return false;
        }
    }

    private static ReportUiData FromMap(Dictionary<string, object?> map)
    {
        return new ReportUiData
        {
            schemaVersion = IntValue(map, "schemaVersion"),
            runId = StringValue(map, "runId"),
            startedAt = StringValue(map, "startedAt"),
            endedAt = StringValue(map, "endedAt"),
            global = GlobalFromMap(ObjectValue(map, "global")),
            players = PlayersFromArray(ArrayValue(map, "players")),
            cosmeticObjects = CosmeticObjectsFromMap(ObjectValue(map, "cosmeticObjects"))
        };
    }

    private static ReportUiGlobal? GlobalFromMap(Dictionary<string, object?>? map)
    {
        if (map == null)
        {
            return null;
        }

        return new ReportUiGlobal
        {
            objectsAtStart = IntValue(map, "objectsAtStart"),
            objectsAtStartValue = IntValue(map, "objectsAtStartValue"),
            objectsExtracted = IntValue(map, "objectsExtracted"),
            objectsExtractedValue = IntValue(map, "objectsExtractedValue"),
            objectsDetected = IntValue(map, "objectsDetected"),
            objectsDetectedPercent = FloatValue(map, "objectsDetectedPercent"),
            objectsMissed = IntValue(map, "objectsMissed"),
            objectsDamaged = IntValue(map, "objectsDamaged"),
            objectsDestroyed = IntValue(map, "objectsDestroyed"),
            objectsValueLost = IntValue(map, "objectsValueLost"),
            orbsCollected = IntValue(map, "orbsCollected"),
            orbsDestroyed = IntValue(map, "orbsDestroyed"),
            orbsExtractedValue = IntValue(map, "orbsExtractedValue"),
            orbsLostValue = IntValue(map, "orbsLostValue"),
            cosmeticObjectsExisting = IntValue(map, "cosmeticObjectsExisting"),
            cosmeticObjectsFound = IntValue(map, "cosmeticObjectsFound"),
            monsterDamageTaken = IntValue(map, "monsterDamageTaken"),
            monstersKilled = IntValue(map, "monstersKilled"),
            playerDamageTaken = IntValue(map, "playerDamageTaken")
        };
    }

    private static ReportUiPlayer[] PlayersFromArray(List<object?>? values)
    {
        if (values == null || values.Count == 0)
        {
            return Array.Empty<ReportUiPlayer>();
        }

        List<ReportUiPlayer> players = new List<ReportUiPlayer>(values.Count);
        foreach (object? value in values)
        {
            if (value is not Dictionary<string, object?> map)
            {
                continue;
            }

            players.Add(new ReportUiPlayer
            {
                playerId = StringValue(map, "playerId"),
                displayName = StringValue(map, "displayName"),
                objectsPutInCartOrCashout = IntValue(map, "objectsPutInCartOrCashout"),
                objectsPutInCartOrCashoutValue = IntValue(map, "objectsPutInCartOrCashoutValue"),
                extractedObjectWeight = FloatValue(map, "extractedObjectWeight"),
                averageExtractedObjectWeight = FloatValue(map, "averageExtractedObjectWeight"),
                averageExtractedObjectValue = IntValue(map, "averageExtractedObjectValue"),
                objectsDetected = IntValue(map, "objectsDetected"),
                objectsDetectedValue = IntValue(map, "objectsDetectedValue"),
                damageDealt = IntValue(map, "damageDealt"),
                damageTaken = IntValue(map, "damageTaken")
            });
        }

        return players.ToArray();
    }

    private static ReportUiCosmeticObjects? CosmeticObjectsFromMap(Dictionary<string, object?>? map)
    {
        if (map == null)
        {
            return null;
        }

        return new ReportUiCosmeticObjects
        {
            existing = ValuablesFromArray(ArrayValue(map, "existing")),
            found = ValuablesFromArray(ArrayValue(map, "found"))
        };
    }

    private static ReportUiValuable[] ValuablesFromArray(List<object?>? values)
    {
        if (values == null || values.Count == 0)
        {
            return Array.Empty<ReportUiValuable>();
        }

        List<ReportUiValuable> valuables = new List<ReportUiValuable>(values.Count);
        foreach (object? value in values)
        {
            if (value is not Dictionary<string, object?> map)
            {
                continue;
            }

            valuables.Add(new ReportUiValuable
            {
                runtimeId = StringValue(map, "runtimeId"),
                name = StringValue(map, "name"),
                valueAtEvent = IntValue(map, "valueAtEvent"),
                weightAtEvent = FloatValue(map, "weightAtEvent")
            });
        }

        return valuables.ToArray();
    }

    private static Dictionary<string, object?>? ObjectValue(Dictionary<string, object?> map, string key)
    {
        return map.TryGetValue(key, out object? value) ? value as Dictionary<string, object?> : null;
    }

    private static List<object?>? ArrayValue(Dictionary<string, object?> map, string key)
    {
        return map.TryGetValue(key, out object? value) ? value as List<object?> : null;
    }

    private static string StringValue(Dictionary<string, object?> map, string key)
    {
        return map.TryGetValue(key, out object? value) ? value as string ?? string.Empty : string.Empty;
    }

    private static int IntValue(Dictionary<string, object?> map, string key)
    {
        if (!map.TryGetValue(key, out object? value))
        {
            return 0;
        }

        return value switch
        {
            int intValue => intValue,
            double doubleValue => (int)doubleValue,
            float floatValue => (int)floatValue,
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) => parsed,
            _ => 0
        };
    }

    private static float FloatValue(Dictionary<string, object?> map, string key)
    {
        if (!map.TryGetValue(key, out object? value))
        {
            return 0f;
        }

        return value switch
        {
            float floatValue => floatValue,
            double doubleValue => (float)doubleValue,
            int intValue => intValue,
            string text when float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) => parsed,
            _ => 0f
        };
    }

    private static bool BoolValue(Dictionary<string, object?> map, string key)
    {
        return map.TryGetValue(key, out object? value) && value switch
        {
            bool boolValue => boolValue,
            string text when bool.TryParse(text, out bool parsed) => parsed,
            _ => false
        };
    }
}

[Serializable]
internal sealed class ReportUiGlobal
{
    public int objectsAtStart;
    public int objectsAtStartValue;
    public int objectsExtracted;
    public int objectsExtractedValue;
    public int objectsDetected;
    public float objectsDetectedPercent;
    public int objectsMissed;
    public int objectsDamaged;
    public int objectsDestroyed;
    public int objectsValueLost;
    public int orbsCollected;
    public int orbsDestroyed;
    public int orbsExtractedValue;
    public int orbsLostValue;
    public int cosmeticObjectsExisting;
    public int cosmeticObjectsFound;
    public int monsterDamageTaken;
    public int monstersKilled;
    public int playerDamageTaken;
}

[Serializable]
internal sealed class ReportUiPlayer
{
    public string playerId = string.Empty;
    public string displayName = string.Empty;
    public int objectsPutInCartOrCashout;
    public int objectsPutInCartOrCashoutValue;
    public float extractedObjectWeight;
    public float averageExtractedObjectWeight;
    public int averageExtractedObjectValue;
    public int objectsDetected;
    public int objectsDetectedValue;
    public int damageDealt;
    public int damageTaken;
}

[Serializable]
internal sealed class ReportUiCosmeticObjects
{
    public ReportUiValuable[]? existing;
    public ReportUiValuable[]? found;
}

[Serializable]
internal sealed class ReportUiValuable
{
    public string runtimeId = string.Empty;
    public string name = string.Empty;
    public int valueAtEvent;
    public float weightAtEvent;
}

internal sealed class ReportJsonReader
{
    private readonly string _json;
    private int _index;

    public ReportJsonReader(string json)
    {
        _json = json;
    }

    public object? Read()
    {
        object? value = ReadValue();
        SkipWhitespace();
        return value;
    }

    private object? ReadValue()
    {
        SkipWhitespace();
        if (_index >= _json.Length)
        {
            throw new FormatException("Unexpected end of JSON.");
        }

        char c = _json[_index];
        return c switch
        {
            '{' => ReadObject(),
            '[' => ReadArray(),
            '"' => ReadString(),
            't' => ReadLiteral("true", true),
            'f' => ReadLiteral("false", false),
            'n' => ReadLiteral("null", null),
            '-' or >= '0' and <= '9' => ReadNumber(),
            _ => throw new FormatException("Unexpected JSON token.")
        };
    }

    private Dictionary<string, object?> ReadObject()
    {
        Dictionary<string, object?> map = new Dictionary<string, object?>(StringComparer.Ordinal);
        Expect('{');
        SkipWhitespace();
        if (TryConsume('}'))
        {
            return map;
        }

        while (true)
        {
            string key = ReadString();
            SkipWhitespace();
            Expect(':');
            map[key] = ReadValue();
            SkipWhitespace();
            if (TryConsume('}'))
            {
                return map;
            }

            Expect(',');
        }
    }

    private List<object?> ReadArray()
    {
        List<object?> values = new List<object?>();
        Expect('[');
        SkipWhitespace();
        if (TryConsume(']'))
        {
            return values;
        }

        while (true)
        {
            values.Add(ReadValue());
            SkipWhitespace();
            if (TryConsume(']'))
            {
                return values;
            }

            Expect(',');
        }
    }

    private string ReadString()
    {
        Expect('"');
        StringBuilder builder = new StringBuilder();
        while (_index < _json.Length)
        {
            char c = _json[_index++];
            if (c == '"')
            {
                return builder.ToString();
            }

            if (c != '\\')
            {
                builder.Append(c);
                continue;
            }

            if (_index >= _json.Length)
            {
                throw new FormatException("Unexpected end of JSON escape.");
            }

            char escaped = _json[_index++];
            switch (escaped)
            {
                case '"':
                case '\\':
                case '/':
                    builder.Append(escaped);
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'u':
                    builder.Append(ReadUnicodeEscape());
                    break;
                default:
                    throw new FormatException("Unsupported JSON escape.");
            }
        }

        throw new FormatException("Unterminated JSON string.");
    }

    private char ReadUnicodeEscape()
    {
        if (_index + 4 > _json.Length)
        {
            throw new FormatException("Incomplete JSON unicode escape.");
        }

        string hex = _json.Substring(_index, 4);
        _index += 4;
        return (char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private object ReadNumber()
    {
        int start = _index;
        if (_json[_index] == '-')
        {
            _index++;
        }

        while (_index < _json.Length && char.IsDigit(_json[_index]))
        {
            _index++;
        }

        bool isFloat = false;
        if (_index < _json.Length && _json[_index] == '.')
        {
            isFloat = true;
            _index++;
            while (_index < _json.Length && char.IsDigit(_json[_index]))
            {
                _index++;
            }
        }

        if (_index < _json.Length && (_json[_index] == 'e' || _json[_index] == 'E'))
        {
            isFloat = true;
            _index++;
            if (_index < _json.Length && (_json[_index] == '+' || _json[_index] == '-'))
            {
                _index++;
            }

            while (_index < _json.Length && char.IsDigit(_json[_index]))
            {
                _index++;
            }
        }

        string text = _json.Substring(start, _index - start);
        if (!isFloat && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
        {
            return intValue;
        }

        return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private object? ReadLiteral(string literal, object? value)
    {
        if (_index + literal.Length > _json.Length ||
            string.CompareOrdinal(_json, _index, literal, 0, literal.Length) != 0)
        {
            throw new FormatException("Unexpected JSON literal.");
        }

        _index += literal.Length;
        return value;
    }

    private bool TryConsume(char expected)
    {
        SkipWhitespace();
        if (_index >= _json.Length || _json[_index] != expected)
        {
            return false;
        }

        _index++;
        return true;
    }

    private void Expect(char expected)
    {
        SkipWhitespace();
        if (_index >= _json.Length || _json[_index] != expected)
        {
            throw new FormatException("Unexpected JSON token.");
        }

        _index++;
    }

    private void SkipWhitespace()
    {
        while (_index < _json.Length && char.IsWhiteSpace(_json[_index]))
        {
            _index++;
        }
    }
}

#pragma warning restore 0649
