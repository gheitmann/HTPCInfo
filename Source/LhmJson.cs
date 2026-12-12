using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HTPCInfo
{
    /// <summary>
    /// Minimal JSON reader (objects, arrays, strings, numbers, literals).
    /// Kept dependency free so the plugin does not need to ship Newtonsoft.Json.
    /// </summary>
    internal static class LhmJson
    {
        internal static object Parse(string text)
        {
            if (text == null)
            {
                throw new FormatException("empty document");
            }
            int index = 0;
            object value = ParseValue(text, ref index);
            SkipWhitespace(text, ref index);
            return value;
        }

        private static object ParseValue(string text, ref int index)
        {
            SkipWhitespace(text, ref index);
            if (index >= text.Length)
            {
                throw new FormatException("unexpected end of document");
            }
            char c = text[index];
            if (c == '{')
            {
                return ParseObject(text, ref index);
            }
            if (c == '[')
            {
                return ParseArray(text, ref index);
            }
            if (c == '"')
            {
                return ParseString(text, ref index);
            }
            if (c == 't' && Matches(text, index, "true"))
            {
                index += 4;
                return true;
            }
            if (c == 'f' && Matches(text, index, "false"))
            {
                index += 5;
                return false;
            }
            if (c == 'n' && Matches(text, index, "null"))
            {
                index += 4;
                return null;
            }
            return ParseNumber(text, ref index);
        }

        private static Dictionary<string, object> ParseObject(string text, ref int index)
        {
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
            index++; // {
            while (true)
            {
                SkipWhitespace(text, ref index);
                if (index >= text.Length)
                {
                    throw new FormatException("unterminated object");
                }
                if (text[index] == '}')
                {
                    index++;
                    return result;
                }
                if (text[index] == ',')
                {
                    index++;
                    continue;
                }
                string key = ParseString(text, ref index);
                SkipWhitespace(text, ref index);
                if (index >= text.Length || text[index] != ':')
                {
                    throw new FormatException("expected ':' after key " + key);
                }
                index++;
                result[key] = ParseValue(text, ref index);
            }
        }

        private static List<object> ParseArray(string text, ref int index)
        {
            List<object> result = new List<object>();
            index++; // [
            while (true)
            {
                SkipWhitespace(text, ref index);
                if (index >= text.Length)
                {
                    throw new FormatException("unterminated array");
                }
                if (text[index] == ']')
                {
                    index++;
                    return result;
                }
                if (text[index] == ',')
                {
                    index++;
                    continue;
                }
                result.Add(ParseValue(text, ref index));
            }
        }

        private static string ParseString(string text, ref int index)
        {
            if (index >= text.Length || text[index] != '"')
            {
                throw new FormatException("expected string");
            }
            index++;
            StringBuilder builder = new StringBuilder();
            while (index < text.Length)
            {
                char c = text[index++];
                if (c == '"')
                {
                    return builder.ToString();
                }
                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }
                if (index >= text.Length)
                {
                    break;
                }
                char esc = text[index++];
                switch (esc)
                {
                    case '"':
                    case '\\':
                    case '/':
                        builder.Append(esc);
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
                        if (index + 4 <= text.Length)
                        {
                            string hex = text.Substring(index, 4);
                            int code;
                            if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                builder.Append((char)code);
                            }
                            index += 4;
                        }
                        break;
                    default:
                        builder.Append(esc);
                        break;
                }
            }
            throw new FormatException("unterminated string");
        }

        private static object ParseNumber(string text, ref int index)
        {
            int start = index;
            while (index < text.Length)
            {
                char c = text[index];
                if (char.IsDigit(c) || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E')
                {
                    index++;
                    continue;
                }
                break;
            }
            string token = text.Substring(start, index - start);
            double number;
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                throw new FormatException("bad number '" + token + "'");
            }
            return number;
        }

        private static bool Matches(string text, int index, string literal)
        {
            return string.CompareOrdinal(text, index, literal, 0, literal.Length) == 0;
        }

        private static void SkipWhitespace(string text, ref int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
            {
                index++;
            }
        }
    }
}
