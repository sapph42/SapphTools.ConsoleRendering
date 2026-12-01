using Markdig;

namespace SapphTools.ConsoleRendering;

public static class ConsoleRendererPipelineExtensions {
    public static MarkdownPipelineBuilder UseConsoleRenderer(this MarkdownPipelineBuilder builder, bool useColor = true) {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Extensions.ReplaceOrAdd<ConsoleRendererExtension>(new ConsoleRendererExtension(useColor));
        return builder;
    }
}