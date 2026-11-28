using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HavRate.Core.Models;

namespace HavRate.Core.Store
{
    public static class SimpleJson
    {
        public static string SerializeStringDictionary(IDictionary<string, string> values)
        {
            var sb = new StringBuilder();
            sb.Append('{');
            bool first = true;
            foreach (KeyValuePair<string, string> kv in values)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("\n  ");
                WriteEscapedString(sb, kv.Key);
                sb.Append(": ");
                WriteEscapedString(sb, kv.Value ?? string.Empty);
            }
            if (!first) sb.Append('\n');
            sb.Append('}');
            return sb.ToString();
        }

        public static Dictionary<string, string> DeserializeStringDictionary(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (HavRate.Core.Engine.Net35Compat.IsNullOrWhiteSpace(json)) return result;

            var parser = new Parser(json);
            parser.SkipWhitespace();
            if (!parser.TryConsume('{')) return result;

            parser.SkipWhitespace();
            if (parser.TryConsume('}')) return result;

            while (true)
            {
                parser.SkipWhitespace();
                string key;
                if (!parser.TryReadString(out key)) break;

                parser.SkipWhitespace();
                if (!parser.TryConsume(':')) break;

                parser.SkipWhitespace();
                string value;
                if (parser.TryReadScalarAsString(out value))
                {
                    result[key] = value;
                }
                else
                {
                    break;
                }

                parser.SkipWhitespace();
                if (parser.TryConsume(',')) continue;
                parser.TryConsume('}');
                break;
            }

            return result;
        }

        public static string SerializeHistoryEntries(IList<HistoryEntry> entries)
        {
            var sb = new StringBuilder();
            sb.Append('[');
            for (int i = 0; i < entries.Count; i++)
            {
                if (i > 0) sb.Append(',');
                HistoryEntry e = entries[i];
                sb.Append("{\"id\":");
                sb.Append(e.Id.ToString(CultureInfo.InvariantCulture));
                sb.Append(",\"timestampText\":");
                WriteEscapedString(sb, e.TimestampText);
                sb.Append(",\"rmbFormatted\":");
                WriteEscapedString(sb, e.RmbFormatted);
                sb.Append(",\"remark\":");
                WriteEscapedString(sb, e.Remark);
                sb.Append('}');
            }
            sb.Append(']');
            return sb.ToString();
        }

        public static List<HistoryEntry> DeserializeHistoryEntries(string json)
        {
            var list = new List<HistoryEntry>();
            if (HavRate.Core.Engine.Net35Compat.IsNullOrWhiteSpace(json)) return list;

            var parser = new Parser(json);
            parser.SkipWhitespace();
            if (!parser.TryConsume('[')) return list;

            parser.SkipWhitespace();
            if (parser.TryConsume(']')) return list;

            while (true)
            {
                parser.SkipWhitespace();
                if (!parser.TryConsume('{')) break;

                long id = 0;
                string timestampText = string.Empty;
                string rmbFormatted = string.Empty;
                string remark = string.Empty;

                parser.SkipWhitespace();
                if (!parser.TryConsume('}'))
                {
                    while (true)
                    {
                        parser.SkipWhitespace();
                        string key;
                        if (!parser.TryReadString(out key)) break;

                        parser.SkipWhitespace();
                        if (!parser.TryConsume(':')) break;

                        parser.SkipWhitespace();
                        string val;
                        if (!parser.TryReadScalarAsString(out val)) break;

                        switch (key)
                        {
                            case "id":
                                long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
                                break;
                            case "timestampText":
                                timestampText = val;
                                break;
                            case "rmbFormatted":
                                rmbFormatted = val;
                                break;
                            case "remark":
                                remark = val;
                                break;
                        }

                        parser.SkipWhitespace();
                        if (parser.TryConsume(',')) continue;
                        parser.TryConsume('}');
                        break;
                    }
                }

                if (!HavRate.Core.Engine.Net35Compat.IsNullOrWhiteSpace(remark))
                {
                    list.Add(new HistoryEntry(id, timestampText, rmbFormatted, remark));
                }

                parser.SkipWhitespace();
                if (parser.TryConsume(',')) continue;
                parser.TryConsume(']');
                break;
            }

            return list;
        }

        private static void WriteEscapedString(StringBuilder sb, string value)
        {
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private struct Parser
        {
            private readonly string _text;
            private int _pos;

            public Parser(string text)
            {
                _text = text;
                _pos = 0;
            }

            public void SkipWhitespace()
            {
                while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                {
                    _pos++;
                }
            }

            public bool TryConsume(char expected)
            {
                if (_pos < _text.Length && _text[_pos] == expected)
                {
                    _pos++;
                    return true;
                }
                return false;
            }

            public bool TryReadString(out string value)
            {
                value = string.Empty;
                if (!TryConsume('"')) return false;

                var sb = new StringBuilder();
                while (_pos < _text.Length)
                {
                    char ch = _text[_pos++];
                    if (ch == '"')
                    {
                        value = sb.ToString();
                        return true;
                    }
                    if (ch == '\\')
                    {
                        if (_pos >= _text.Length) return false;
                        char esc = _text[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 > _text.Length) return false;
                                string hex = _text.Substring(_pos, 4);
                                int code;
                                if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                    return false;
                                sb.Append((char)code);
                                _pos += 4;
                                break;
                            default:
                                sb.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
                return false;
            }

            public bool TryReadScalarAsString(out string value)
            {
                if (_pos < _text.Length && _text[_pos] == '"')
                {
                    return TryReadString(out value);
                }

                int start = _pos;
                while (_pos < _text.Length)
                {
                    char ch = _text[_pos];
                    if (ch == ',' || ch == '}' || ch == ']' || char.IsWhiteSpace(ch)) break;
                    _pos++;
                }

                if (_pos == start)
                {
                    value = string.Empty;
                    return false;
                }

                string raw = _text.Substring(start, _pos - start);
                value = string.Equals(raw, "null", StringComparison.Ordinal) ? string.Empty : raw;
                return true;
            }
        }
    }
}
