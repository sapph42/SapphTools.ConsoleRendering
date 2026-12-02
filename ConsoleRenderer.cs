using System.Diagnostics;
using System.Text;
using Markdig.Renderers.Normalize;
using Markdig.Syntax;

namespace SapphTools.ConsoleRendering;

public sealed class ConsoleRenderer : NormalizeRenderer {
    private char fenceMarker;
    private int fenceLength;
    private int fenceIndent;
    private CodeHighlighter? highlighter;
    private TerminalWriter Output {
        get {
            if (Writer is not TerminalWriter output) {
                output = new TerminalWriter(Writer);
                Writer = output;
            }
            return output;
        }
    }

    public bool UseColor { get; set; }
    public ConsoleColor DefaultForeground { get; set; } = ConsoleColor.Gray;

    public ConsoleRenderer(TextWriter writer, bool useColor = true) : base(new TerminalWriter(writer)) {
        UseColor = useColor;
        ObjectRenderers.Insert(0, new ConsoleFenceRenderer());
    }

    public void RenderLine(ReadOnlySpan<char> line) {
        if (line.ContainsAny('\r', '\n')) {
            throw new ArgumentException("Supply one line without a newline", nameof(line));
        }
        TerminalWriter output = Output;
        if (TryReadFence(line, out int indent, out char marker, out int length, out ReadOnlySpan<char> info)) {
            if (fenceLength == 0 && (marker != '`' || !info.Contains('`'))) {
                fenceMarker = marker;
                fenceLength = length;
                fenceIndent = indent;
                highlighter = CodeHighlighter.ForFence(info);
                return;
            }
            if (fenceLength != 0 && marker == fenceMarker && length >= fenceLength && info.IsEmpty) {
                ResetStream();
                return;
            }
        }
        if (fenceLength != 0) {
            int removed = 0;
            Console.ForegroundColor = ConsoleColor.Gray;
            while (removed < fenceIndent && removed < line.Length && line[removed] == ' ') {
                removed++;
            }
            WriteCode(output, line[removed..], highlighter);
        } else {
            Console.ForegroundColor = DefaultForeground;
            output.Write(line);
            Debug.WriteLine($"UNFORMATTED: {line}");
        }
        Console.ForegroundColor = DefaultForeground;
        output.WriteLine();
        output.Flush();
    }
    public void Render(TextReader reader) {
        ArgumentNullException.ThrowIfNull(reader);
        ResetStream();
        try {
            while (reader.ReadLine() is { } line) {
                RenderLine(line);
            }
        } finally {
            ResetStream();
        }
    }
    public override object Render(MarkdownObject markdownObject) {
        TerminalWriter output = Output;
        base.Render(markdownObject);
        output.Flush();
        return output.Destination;
    }
    public void ResetStream() {
        fenceLength = 0;
        highlighter = null;
        Console.ForegroundColor = DefaultForeground;
    }

    public static void RenderUtf8(TextReader reader, Stream destination, bool useColor = true) {
        using StreamWriter writer = new(destination, new UTF8Encoding(false), leaveOpen: true);
        new ConsoleRenderer(writer, useColor).Render(reader);
    }

    private void WriteCode(TerminalWriter output, ReadOnlySpan<char> line, CodeHighlighter? lexer) {
        if (UseColor && lexer is not null) {
            lexer.WriteLine(output, line);
        } else {
            output.Write(line);
            Debug.WriteLine($"UNFORMATTED: {line}");
        }
    }

    private static bool TryReadFence(ReadOnlySpan<char> line, out int indent, out char marker, out int length, out ReadOnlySpan<char> info) {
        indent = 0;
        marker = '\0';
        length = 0;
        info = default;
        while (indent < line.Length && line[indent] == ' ') {
            if (++indent == 4) {
                return false;
            }
            if (indent == line.Length || line[indent] is not ('`' or '~')) {
                return false;
            }
            marker = line[indent];
            int end = indent + 1;
            while (end < line.Length && line[end] == marker) {
                end++;
            }
            length = end - indent;
            info = line[end..].Trim(" \t");
            return length >= 3;
        }
        return false;
    }
    private sealed class ConsoleFenceRenderer : NormalizeObjectRenderer<FencedCodeBlock> {
        protected override void Write(NormalizeRenderer renderer, FencedCodeBlock obj) {
            ConsoleRenderer console = (ConsoleRenderer)renderer;
            CodeHighlighter? lexer = CodeHighlighter.ForFence(obj.Info.AsSpan());
            for (int i = 0; i < obj.Lines.Count; i++) {
                console.Write(string.Empty);
                console.WriteCode(console.Output, obj.Lines.Lines[i].Slice.AsSpan(), lexer);
                console.WriteLine();
            }
            console.FinishBlock(console.Options.EmptyLineAfterCodeBlock);
        }
    }
}
