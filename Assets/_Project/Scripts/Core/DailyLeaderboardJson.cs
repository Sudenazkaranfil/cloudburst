using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Cloudburst.Core
{
    public static class DailyLeaderboardJson
    {
        public static string Serialize(DailyLeaderboardData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var builder = new StringBuilder();
            builder.Append("{\"date\":");
            AppendString(builder, data.Date);
            builder.Append(",\"boothTotalAltitude\":").Append(data.BoothTotalAltitude);
            builder.Append(",\"spaceReached\":").Append(data.SpaceReached ? "true" : "false");
            builder.Append(",\"entries\":[");
            for (int index = 0; index < data.Entries.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                LeaderboardEntry entry = data.Entries[index];
                builder.Append("{\"initials\":");
                AppendString(builder, entry.Initials);
                builder.Append(",\"altitude\":").Append(entry.Altitude);
                builder.Append(",\"time\":");
                AppendString(builder, entry.Time);
                builder.Append('}');
            }

            return builder.Append("]}").ToString();
        }

        public static DailyLeaderboardData Deserialize(string json, string expectedDate, int capacity)
        {
            if (string.IsNullOrWhiteSpace(json) || capacity <= 0)
            {
                return DailyLeaderboardRules.CreateEmpty(expectedDate);
            }

            try
            {
                var reader = new JsonReader(json);
                if (!reader.TryReadData(out string date, out int total, out bool spaceReached, out List<LeaderboardEntry> entries) ||
                    !string.Equals(date, expectedDate, StringComparison.Ordinal) || total < 0)
                {
                    return DailyLeaderboardRules.CreateEmpty(expectedDate);
                }

                DailyLeaderboardData data = new(date, total, spaceReached, Array.Empty<LeaderboardEntry>());
                for (int index = 0; index < entries.Count; index++)
                {
                    data = LeaderboardRules.AddEntry(data, entries[index], capacity);
                }

                return new DailyLeaderboardData(date, total, spaceReached, data.Entries);
            }
            catch (FormatException)
            {
                return DailyLeaderboardRules.CreateEmpty(expectedDate);
            }
            catch (OverflowException)
            {
                return DailyLeaderboardRules.CreateEmpty(expectedDate);
            }
        }

        private static void AppendString(StringBuilder builder, string value)
        {
            builder.Append('"');
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                switch (character)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (character < ' ')
                        {
                            builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(character);
                        }
                        break;
                }
            }

            builder.Append('"');
        }

        private sealed class JsonReader
        {
            private readonly string _json;
            private int _index;

            public JsonReader(string json)
            {
                _json = json;
            }

            public bool TryReadData(out string date, out int total, out bool spaceReached, out List<LeaderboardEntry> entries)
            {
                date = string.Empty;
                total = 0;
                spaceReached = false;
                entries = new List<LeaderboardEntry>();
                if (!Consume('{') || !ReadProperty("date") || !ReadString(out date) || !Consume(',') ||
                    !ReadProperty("boothTotalAltitude") || !ReadInteger(out total) || !Consume(',') ||
                    !ReadProperty("spaceReached") || !ReadBoolean(out spaceReached) || !Consume(',') ||
                    !ReadProperty("entries") || !ReadEntries(entries) || !Consume('}'))
                {
                    return false;
                }

                SkipWhitespace();
                return _index == _json.Length;
            }

            private bool ReadEntries(List<LeaderboardEntry> entries)
            {
                if (!Consume('['))
                {
                    return false;
                }

                SkipWhitespace();
                if (Consume(']'))
                {
                    return true;
                }

                while (true)
                {
                    if (!Consume('{') || !ReadProperty("initials") || !ReadString(out string initials) || !Consume(',') ||
                        !ReadProperty("altitude") || !ReadInteger(out int altitude) || !Consume(',') ||
                        !ReadProperty("time") || !ReadString(out string time) || !Consume('}'))
                    {
                        return false;
                    }

                    entries.Add(new LeaderboardEntry(initials, altitude, time));
                    if (Consume(']'))
                    {
                        return true;
                    }

                    if (!Consume(','))
                    {
                        return false;
                    }
                }
            }

            private bool ReadProperty(string name)
            {
                return ReadString(out string property) && string.Equals(property, name, StringComparison.Ordinal) && Consume(':');
            }

            private bool ReadString(out string value)
            {
                value = string.Empty;
                if (!Consume('"'))
                {
                    return false;
                }

                var builder = new StringBuilder();
                while (_index < _json.Length)
                {
                    char character = _json[_index++];
                    if (character == '"')
                    {
                        value = builder.ToString();
                        return true;
                    }

                    if (character < ' ')
                    {
                        return false;
                    }

                    if (character != '\\')
                    {
                        builder.Append(character);
                        continue;
                    }

                    if (_index >= _json.Length)
                    {
                        return false;
                    }

                    char escape = _json[_index++];
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (_index + 4 > _json.Length ||
                                !int.TryParse(_json.Substring(_index, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int codePoint))
                            {
                                return false;
                            }

                            builder.Append((char)codePoint);
                            _index += 4;
                            break;
                        default: return false;
                    }
                }

                return false;
            }

            private bool ReadInteger(out int value)
            {
                value = 0;
                SkipWhitespace();
                int start = _index;
                if (_index < _json.Length && _json[_index] == '-')
                {
                    _index++;
                }

                while (_index < _json.Length && char.IsDigit(_json[_index]))
                {
                    _index++;
                }

                return start != _index && int.TryParse(_json.Substring(start, _index - start), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out value);
            }

            private bool ReadBoolean(out bool value)
            {
                SkipWhitespace();
                if (StartsWith("true"))
                {
                    _index += 4;
                    value = true;
                    return true;
                }

                if (StartsWith("false"))
                {
                    _index += 5;
                    value = false;
                    return true;
                }

                value = false;
                return false;
            }

            private bool Consume(char expected)
            {
                SkipWhitespace();
                if (_index >= _json.Length || _json[_index] != expected)
                {
                    return false;
                }

                _index++;
                return true;
            }

            private bool StartsWith(string value)
            {
                return _index + value.Length <= _json.Length &&
                       string.Compare(_json, _index, value, 0, value.Length, StringComparison.Ordinal) == 0;
            }

            private void SkipWhitespace()
            {
                while (_index < _json.Length && char.IsWhiteSpace(_json[_index]))
                {
                    _index++;
                }
            }
        }
    }
}