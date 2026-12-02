# ConsoleRenderer

A .NET 10 library for displaying Markdown in a terminal. It writes ordinary text and ANSI SGR foreground colors. It highlights fenced code blocks and removes the opening and closing fences from the output. Unknown and unlabeled code blocks display in plain text.

## Stream Markdown one line at a time

```csharp
using SapphTools.ConsoleRendering;

ConsoleRenderer.RenderUtf8(Console.In, Console.OpenStandardOutput());
```

`RenderUtf8` writes UTF-8 without a byte-order mark and leaves both input and output open. Pass `useColor: false` for plain output. If your application already receives lines, create one `ConsoleRenderer` per input and call `RenderLine` with each line as it arrives.

```csharp
var renderer = new ConsoleRenderer(outputWriter, useColor: true);
renderer.RenderLine("~~~powershell");
renderer.RenderLine("Get-ChildItem | Where-Object { $_.Length -gt 100 }");
renderer.RenderLine("~~~");
```

The streaming renderer flushes each output line and keeps only the open fence and lexer state between lines. It accepts top-level backtick and tilde fences, including fences of four or more markers and fences indented by up to three spaces. Other lines pass through as text with their Markdown punctuation, and output uses LF line endings. An unclosed fence runs through end of input. If you reuse an instance with `RenderLine`, call `ResetStream()` between inputs. Source control characters other than tabs and line endings are replaced with U+FFFD.

## Render a Markdig document

Use this mode when you need Markdig to recognize fenced code blocks inside lists and block quotes. The renderer reuses Markdig's Markdown normalization for surrounding text, so whitespace and Markdown punctuation can be normalized.

```csharp
using Markdig;
using SapphTools.ConsoleRendering;

var pipeline = new MarkdownPipelineBuilder().UseConsoleRenderer().Build();
var renderer = new ConsoleRenderer(Console.Out);
Markdown.Convert(markdown, renderer, pipeline);
```

`UseConsoleRenderer(useColor: false)` configures color for the console renderer in that pipeline. `Markdown.ToHtml` continues to produce HTML. For a UTF-8 byte destination in document mode, supply a `StreamWriter` constructed with `new UTF8Encoding(false)`.

## Languages

| Language | Fence labels |
| --- | --- |
| C# | `csharp`, `c#`, `cs` |
| CSS | `css` |
| HTML | `html`, `htm` |
| JavaScript | `javascript`, `js`, `mjs` |
| JSON | `json` |
| PowerShell | `powershell`, `pwsh`, `ps`, `ps1` |
| Python | `python`, `py` |
| Splunk SPL | `spl`, `splunk` |
| SQL | `sql`, `tsql`, `t-sql`, `pgsql`, `postgresql`, `mysql`, `sqlite` |

Use a tilde fence or at least four backticks for SPL blocks that contain standalone triple-backtick comments. The lexers carry multiline state for constructs such as block comments, PowerShell here-strings, C# verbatim and raw strings, and JavaScript template literals. Highlighting is lexical. Interpolation is colored as string text, SQL uses a shared keyword and token set across dialects, and HTML does not lex embedded scripts or styles. Streaming fence detection does not parse list, quote, or HTML block structure.

## Build

```sh
dotnet build SapphTools.ConsoleRendering/SapphTools.ConsoleRendering.csproj
```
