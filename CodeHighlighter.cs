using System.Diagnostics;

namespace SapphTools.ConsoleRendering;

internal sealed class CodeHighlighter {
    private readonly record struct Region(
        string Close,
        TokenColor Color,
        bool Multiline,
        char Escape = '\0',
        bool DoubledClose = false,
        bool LineStartOnly = false,
        string? NestedOpen = null
    );
    private readonly Language language;
    private readonly LanguageRules rules;
    private Region? activeRegion;
    private int regionDepth;
    private bool insideTag;
    private bool needTagName;
    private bool needAttributeValue;

    private CodeHighlighter(Language language) {
        this.language = language;
        rules = LanguageRules.For(language);
    }

    internal static CodeHighlighter? ForFence(ReadOnlySpan<char> info) {
        info = info.TrimStart();
        int end = 0;
        while (end < info.Length && !char.IsWhiteSpace(info[end])) {
            end++;
        }
        Language? language = Language.FromInfoString(info[..end]);
        return language is { } selected ? new CodeHighlighter(selected) : null;
    }
    internal void WriteLine(TerminalWriter output, ReadOnlySpan<char> line) {
        int index = 0;
        while (index < line.Length) {
            if (activeRegion is not null) {
                index = WriteRegion(output, line, index, index);
                continue;
            }
            int start = index;
            ReadOnlySpan<char> rest = line[index..];
            char current = rest[0];
            if (rules.LineComment is not null && StartsWith(rest, rules.LineComment)) {
                output.WriteToken(rest, TokenColor.Comment);
                Debug.WriteLine($"COMMENT    : {rest}");
                break;
            }
            if (rules.BlockComment is (string open, string close) && StartsWith(rest, open)) {
                Region region = new(close, TokenColor.Comment, Multiline: true, NestedOpen: language == Language.Sql ? open : null);
                index = OpenRegion(output, line, start, open.Length, region);
                continue;
            }
            if (language == Language.Html) {
                index = WriteHtml(output, line, index);
                continue;
            }
            if (TryOpenString(rest, index == 0 || line[index - 1] != '$', out int openingLength, out Region quote)) {
                index = OpenRegion(output, line, start, openingLength, quote);
                continue;
            }
            if (IsNumberStart(rest)) {
                index = NumberEnd(line, index);
                output.WriteToken(line[start..index], TokenColor.Number);
                Debug.WriteLine($"NUMBER     : {line[start..index]}");
                continue;
            }
            if (language == Language.Css &&
                    (current is '.' or '#' or '@') &&
                    rest.Length > 1 && (
                        IsIdentifierStart(rest[1]) ||
                        rest[1] == '-' ||
                        (current == '#' &&
                            char.IsAsciiHexDigit(rest[1])
                        )
                    )) {
                index = IdentifierEnd(line, index + 1, allowHyphens: true);
                TokenColor color = current == '@' ? TokenColor.Keyword : TokenColor.Name;
                output.WriteToken(line[start..index], color);
                Debug.WriteLine($"{color,-11}: {line[start..index]}");
                continue;
            }
            if ((language == Language.PowerShell
                        && current == '$') ||
                    (language == Language.Sql &&
                        current == '@')
                    ) {
                index = VariableEnd(line, index);
                output.WriteToken(line[start..index], TokenColor.Name);
                Debug.WriteLine($"NAME       : {line[start..index]}");
                continue;
            }
            if (IsIdentifierStart(current) || (language == Language.Css && current == '-')) {
                index = IdentifierEnd(line, index + 1, language is Language.Css or Language.PowerShell);
                ReadOnlySpan<char> word = line[start..index];
                ReadOnlySpan<char> after = line[index..].TrimStart();
                TokenColor? color = rules.Keywords.Contains(word.ToString()) ? TokenColor.Keyword : null;
                color ??= rules.Types.Contains(word.ToString()) ? TokenColor.Type : null;
                if (color is null && ((language == Language.Css && after.StartsWith(":")) ||
                                      (language == Language.PowerShell && word.Contains('-')) ||
                                      (language == Language.Spl && after.StartsWith("(")))) {
                    color = TokenColor.Name;
                }

                if (color is TokenColor tokenColor) {
                    output.WriteToken(word, tokenColor);
                    Debug.WriteLine($"{color,-11}: {word}");
                } else {
                    output.Write(word);
                    Debug.WriteLine($"UNFORMATTED: {word}");
                }

                continue;
            }
            output.Write(current);
            Debug.WriteLine($"UNFORMATTED: {current}");
            index++;
        }
    }

    private int DecimalEnd(ReadOnlySpan<char> line, int index) {
        while (index < line.Length && (char.IsAsciiDigit(line[index]) || (language != Language.Json && line[index] == '_'))) {
            index++;
        }

        return index;
    }
    private static int IdentifierEnd(ReadOnlySpan<char> line, int index, bool allowHyphens) {
        while (index < line.Length && (IsIdentifierPart(line[index]) || (allowHyphens && line[index] == '-'))) {
            index++;
        }

        return index;
    }
    private static bool IsIdentifierPart(char character) => char.IsLetterOrDigit(character) || character == '_';
    private static bool IsIdentifierStart(char character) => char.IsLetter(character) || character == '_';
    private bool IsNumberStart(ReadOnlySpan<char> rest) =>
        char.IsAsciiDigit(rest[0]) ||
        (rest.Length > 1 &&
            char.IsAsciiDigit(rest[1]) &&
            ((rest[0] == '-' &&
                    language == Language.Json
                ) ||
                (rest[0] == '.' &&
                    language != Language.Json)
            )
        );
    private int NumberEnd(ReadOnlySpan<char> line, int index) {
        if (line[index] == '-') {
            index++;
        }

        if (index + 2 < line.Length && line[index] == '0' && language != Language.Json) {
            char prefix = char.ToLowerInvariant(line[index + 1]);
            int digits = index + 2;
            int end = digits;
            if (prefix is 'x' or 'b' or 'o') {
                while (end < line.Length && (line[end] == '_' || (prefix switch {
                    'x' => char.IsAsciiHexDigit(line[end]),
                    'b' => line[end] is '0' or '1',
                    _ => line[end] is >= '0' and <= '7'
                }))) {
                    end++;
                }

                if (end > digits) {
                    return end;
                }
            }
        }

        index = DecimalEnd(line, index);
        if (index < line.Length && line[index] == '.' && index + 1 < line.Length && char.IsAsciiDigit(line[index + 1])) {
            index = DecimalEnd(line, index + 1);
        }

        if (index < line.Length && line[index] is 'e' or 'E') {
            int exponent = index + 1;
            if (exponent < line.Length && line[exponent] is '+' or '-') {
                exponent++;
            }

            if (exponent < line.Length && char.IsAsciiDigit(line[exponent])) {
                index = DecimalEnd(line, exponent);
            }
        }

        return index;
    }
    private int OpenRegion(TerminalWriter output, ReadOnlySpan<char> line, int start, int openingLength, Region region) {
        activeRegion = region;
        regionDepth = 1;
        return WriteRegion(output, line, start, start + openingLength);
    }
    private static bool StartsWith(ReadOnlySpan<char> text, string prefix) =>
        text.StartsWith(prefix.AsSpan(), StringComparison.Ordinal);
    private bool TryOpenString(ReadOnlySpan<char> rest, bool startOfDollarRun, out int opening, out Region region) {
        opening = 1;
        region = default;
        char first = rest[0];
        if (language == Language.PowerShell && (rest.SequenceEqual("@\"") || rest.SequenceEqual("@'"))) {
            opening = 2;
            region = new Region(rest[1] == '"' ? "\"@" : "'@", TokenColor.String, true, LineStartOnly: true);
            return true;
        }

        if (language == Language.CSharp && (first != '$' || startOfDollarRun)) {
            int dollars = 0;
            while (dollars < rest.Length && rest[dollars] == '$') {
                dollars++;
            }

            int quotes = dollars;
            while (quotes < rest.Length && rest[quotes] == '"') {
                quotes++;
            }

            if (quotes - dollars >= 3) {
                opening = quotes;
                region = new Region(new string('"', quotes - dollars), TokenColor.String, true);
                return true;
            }

            if (StartsWith(rest, "@\"") || StartsWith(rest, "$@\"") || StartsWith(rest, "@$\"")) {
                opening = first == '@' && rest[1] == '"' ? 2 : 3;
                region = new Region("\"", TokenColor.String, true, DoubledClose: true);
                return true;
            }

            if (StartsWith(rest, "$\"")) {
                opening = 2;
                region = new Region("\"", TokenColor.String, false, Escape: '\\');
                return true;
            }
        }

        if (language == Language.JavaScript && first == '`') {
            region = new Region("`", TokenColor.String, true, Escape: '\\');
            return true;
        }

        if (language == Language.Sql && first == '[') {
            region = new Region("]", TokenColor.Name, true, DoubledClose: true);
            return true;
        }

        if (first is not ('\'' or '"') || (language == Language.Json && first != '"')) {
            return false;
        }

        region = language switch {
            Language.Sql => new Region(first.ToString(), first == '\'' ? TokenColor.String : TokenColor.Name,
                true, DoubledClose: true),
            Language.PowerShell => new Region(first.ToString(), TokenColor.String, true,
                Escape: first == '"' ? '`' : '\0', DoubledClose: true),
            _ => new Region(first.ToString(), TokenColor.String, false, Escape: '\\')
        };
        return true;
    }
    private static int VariableEnd(ReadOnlySpan<char> line, int start) {
        if (start + 1 < line.Length && line[start + 1] == '{') {
            int close = line[(start + 2)..].IndexOf('}');
            if (close >= 0) {
                return start + close + 3;
            }
        }

        int end = start + 1;
        while (end < line.Length && (IsIdentifierPart(line[end]) || line[end] is ':' or '?' or '$' or '@')) {
            end++;
        }

        return end;
    }
    private int WriteHtml(TerminalWriter output, ReadOnlySpan<char> line, int index) {
        ReadOnlySpan<char> rest = line[index..];
        char current = rest[0];
        if (!insideTag) {
            int prefixLength = StartsWith(rest, "</") || StartsWith(rest, "<!") || StartsWith(rest, "<?") ? 2 : 1;
            if (current == '<' && rest.Length > prefixLength && char.IsLetter(rest[prefixLength])) {
                insideTag = needTagName = true;
                output.WriteToken(rest[..prefixLength], TokenColor.Keyword);
                Debug.WriteLine($"KEYWORD    : {rest[..prefixLength]}");
                return index + prefixLength;
            }

            output.Write(current);
            Debug.WriteLine($"UNFORMATTED: {current}");
            return index + 1;
        }

        if (StartsWith(rest, "/>") || StartsWith(rest, "?>") || current == '>') {
            int length = current == '>' ? 1 : 2;
            insideTag = needAttributeValue = false;
            output.WriteToken(rest[..length], TokenColor.Keyword);
            Debug.WriteLine($"KEYWORD    : {rest[..length]}");
            return index + length;
        }

        if (char.IsWhiteSpace(current)) {
            output.Write(current);
            Debug.WriteLine($"UNFORMATTED: {current}");
            return index + 1;
        }

        if (current == '=') {
            needAttributeValue = true;
            output.Write(current);
            Debug.WriteLine($"UNFORMATTED: {current}");
            return index + 1;
        }

        if (needAttributeValue) {
            needAttributeValue = false;
            if (current is '\'' or '"') {
                return OpenRegion(output, line, index, 1, new Region(current.ToString(), TokenColor.String, true));
            }

            int end = index + 1;
            while (end < line.Length && !char.IsWhiteSpace(line[end]) && line[end] != '>' &&
                   !StartsWith(line[end..], "/>")) {
                end++;
            }

            output.WriteToken(line[index..end], TokenColor.String);
            Debug.WriteLine($"STRING     : {line[index..end]}");
            return end;
        }

        int nameEnd = index + 1;
        while (nameEnd < line.Length && (IsIdentifierPart(line[nameEnd]) || line[nameEnd] is '-' or ':' or '.')) {
            nameEnd++;
        }
        TokenColor color = needTagName ? TokenColor.Keyword : TokenColor.Name;
        output.WriteToken(line[index..nameEnd], color);
        Debug.WriteLine($"{color,-11}: {line[index..nameEnd]}");
        needTagName = false;
        return nameEnd;
    }
    private int WriteRegion(TerminalWriter output, ReadOnlySpan<char> line, int start, int index) {
        Region region = activeRegion!.Value;
        while (index < line.Length) {
            ReadOnlySpan<char> rest = line[index..];
            if (region.Escape != '\0' && rest[0] == region.Escape && rest.Length > 1) {
                index += 2;
                continue;
            }

            if (region.NestedOpen is { } nested && StartsWith(rest, nested)) {
                regionDepth++;
                index += nested.Length;
                continue;
            }

            if ((!region.LineStartOnly || index == 0) && StartsWith(rest, region.Close)) {
                index += region.Close.Length;
                if (region.DoubledClose && StartsWith(line[index..], region.Close)) {
                    index += region.Close.Length;
                    continue;
                }

                if (--regionDepth == 0) {
                    activeRegion = null;
                    break;
                }

                continue;
            }

            index++;
        }

        if (!region.Multiline) {
            activeRegion = null;
        }

        TokenColor color = language == Language.Json && region.Color == TokenColor.String &&
            activeRegion is null && line[index..].TrimStart().StartsWith(":") ? TokenColor.Name : region.Color;
        output.WriteToken(line[start..index], color);
        Debug.WriteLine($"{color,-11}: {line[start..index]}");
        return index;
    }
}
