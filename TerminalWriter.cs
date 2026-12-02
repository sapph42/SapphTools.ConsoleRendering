using System.Text;

namespace SapphTools.ConsoleRendering;

internal sealed class TerminalWriter(TextWriter destination) : TextWriter {
    internal TextWriter Destination { get; } = destination ?? throw new ArgumentNullException(nameof(destination));

    public override Encoding Encoding => Destination.Encoding;

    public override void Flush() => Destination.Flush();

    public override void Write(char value) => Destination.Write(Printable(value));

    public override void Write(string? value) => Write(value.AsSpan());

    public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));

    public override void Write(ReadOnlySpan<char> buffer) {
        int start = 0;
        for (int index = 0; index < buffer.Length; index++) {
            char safe = Printable(buffer[index]);
            if (safe != buffer[index]) {
                Destination.Write(buffer[start..index]);
                Destination.Write(safe);
                start = index + 1;
            }
        }

        Destination.Write(buffer[start..]);
    }

    internal void WriteToken(ReadOnlySpan<char> value, TokenColor color) {
        if (value.IsEmpty) {
            return;
        }
        Destination.Write(color switch {
            TokenColor.Keyword => "\u001b[95m",
            TokenColor.String => "\u001b[92m",
            TokenColor.Number => "\u001b[96m",
            TokenColor.Comment => "\u001b[90m",
            TokenColor.Name => "\u001b[94m",
            TokenColor.Type => "\u001b[93m",
            _ => throw new ArgumentOutOfRangeException(nameof(color))
        });
        Destination.Flush();
        Write(value);
        Destination.Flush();
        Destination.Write("\u001b[39m");
        Destination.Flush();
    }

    private static char Printable(char value) =>
        char.IsControl(value) && value is not ('\t' or '\n') ? '\ufffd' : value;
}