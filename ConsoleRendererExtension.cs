using Markdig;
using Markdig.Renderers;

namespace SapphTools.ConsoleRendering;

public sealed class ConsoleRendererExtension(bool useColor = true) : IMarkdownExtension {
    public void Setup(MarkdownPipelineBuilder pipeline) { }

    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) {
        if (renderer is ConsoleRenderer console) {
            console.UseColor = useColor;
        }
    }
}