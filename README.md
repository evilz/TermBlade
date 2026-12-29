# TermBlade

<div align="center">
    <img src="/assets/TermBlade.png" alt="TermBlade" height="120" />
    <br/><br/>
    <a href="https://www.nuget.org/packages/TermBlade.Core"><img alt="NuGet" src="https://img.shields.io/nuget/v/TermBlade.Core?style=flat-square" /></a>
    <a href="https://github.com/evilz/TermBlade/actions/workflows/build-dotnet.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/evilz/TermBlade/build-dotnet.yml?style=flat-square&branch=main" /></a>
</div>

Build terminal interfaces in C# with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Use **TermBlade.Core** for direct control over cells and ANSI output. Use **TermBlade.Razor** for components, layout and keyboard events.

[Introduction en français](docs/demarrage.fr.md) · [Razor tutorial](https://www.evilznet.com/TermBlade/learn.html) · [Component gallery](https://www.evilznet.com/TermBlade/components.html) · [MCP setup](docs/mcp.md) · [llms.txt](docs/llms.txt)

## Quick Start

Create a console project in a new directory.

```sh
dotnet new console -n HelloBlade -f net10.0
cd HelloBlade
dotnet add package TermBlade.Core
```

Replace the contents of `Program.cs` with this example.

```csharp
using System.Text;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;

Console.OutputEncoding = Encoding.UTF8;
using var buffer = CellBuffer.Create(26, 3);
var fg = Rgba.FromInts(255, 255, 255);
var bg = Rgba.FromInts(0, 0, 0);
buffer.DrawBox(0, 0, 26, 3, fg, bg);
buffer.DrawText("Hello from TermBlade!", 2, 1, fg, bg);
Console.WriteLine(Encoding.UTF8.GetString(buffer.GetRealCharBytes(true)));
```

Run `dotnet run`. The terminal should show a three-line frame.

```text
┌────────────────────────┐
│ Hello from TermBlade!  │
└────────────────────────┘
```

This prints the buffer as plain text. For an interactive screen with colors and keyboard input, follow the [Razor tutorial](https://www.evilznet.com/TermBlade/learn.html). To install a command locally, see [Package a .NET tool](docs/pack-a-tool.md).

## Solution Layout

```
src/TermBlade.Core/            # Core library (NuGet package)
  Ansi/                        # Rgba, AnsiCodes, TextAttributes, ColorIntent
  Buffer/                      # CellBuffer, Cell, BorderStyle
  Text/                        # TextBuffer, EditBuffer, Rope, StyledText
  Rendering/                   # Renderer (diff-based, alternate screen)
  Syntax/                      # SyntaxStyle, StyleDefinition
  Events/                      # EventEmitter
  Plugins/                     # IPlugin, PluginRegistry
src/TermBlade.Razor/           # Razor host + component wrappers for renderables
src/TermBlade.FileManager/     # Terminal file manager
src/TermBlade.Chess/           # Chess command
src/TermBlade.Mcp/             # Local read-only MCP server for Razor component design
src/TermBlade.CsvViewer/       # Global dotnet tool: command-line CSV viewer
tests/TermBlade.Tests/         # xUnit test project
samples/TermBlade.Gallery/     # Razor demos used by the site and MCP server
samples/TermBlade.Samples/     # Sample console applications
samples/TermBlade.Razor.Samples/ # Razor-hosted sample console applications
docs/TermBlade.Docs.Wasm/     # Interactive docs (Blazor WASM + xterm.js)
```

## Build & Test

Run these commands from the repository root. Node.js is only needed to rebuild the interactive documentation bundle.

```bash
dotnet restore
dotnet build
dotnet test
```

## Run Samples

```bash
dotnet run --project samples/TermBlade.Samples -- layout   # simple box layout
dotnet run --project samples/TermBlade.Samples -- styled   # text attributes
dotnet run --project samples/TermBlade.Samples -- editor   # edit buffer demo
dotnet run --project samples/TermBlade.Samples -- scroll   # scrolling content
dotnet run --project samples/TermBlade.Samples -- input    # keyboard input
dotnet run --project samples/TermBlade.Razor.Samples -- todo     # Interactive task manager
dotnet run --project samples/TermBlade.Razor.Samples -- layout   # Razor-hosted layout demo
dotnet run --project samples/TermBlade.Razor.Samples -- editor   # Razor-hosted editor demo
dotnet run --project samples/TermBlade.Razor.Samples -- console  # Razor-hosted overlay demo
dotnet run --project samples/TermBlade.Razor.Samples -- calendar # Razor-hosted calendar demo
dotnet run --project samples/TermBlade.Gallery                 # Interactive component gallery (includes Calendar demo)
```

## Browse an API or a GitHub repository

```sh
dotnet run --project samples/TermBlade.Razor.Samples -- openapi
dotnet run --project samples/TermBlade.Razor.Samples -- openapi ./openapi.json
dotnet run --project samples/TermBlade.Razor.Samples -- github evilz/TermBlade
```

The OpenAPI viewer starts with a small library API. Pass a local OpenAPI 3 or Swagger 2 JSON file to browse its operations, parameters and response codes. It displays references as written and makes no HTTP requests.

The GitHub viewer uses the authenticated GitHub CLI (`gh auth status`). Omit the repository to use the current checkout. It displays a read-only snapshot of up to 100 open issues and pull requests with their authors, labels and descriptions.

Use Up and Down to select an entry, and Page Up or Page Down to read details. Press `/` to filter by text, Enter to keep the filter or Esc to clear it while typing. Press `q` outside the filter to quit.

## Chess

Run `dotnet run --project samples/TermBlade.Razor.Samples -- chess` for two local players with five-minute clocks. The standalone `dotnet run --project src/TermBlade.Chess` uses the same rules and adds an optional bot for Black. Press `b` in the standalone app to toggle it.

## TermBlade.CsvViewer

Install the CSV viewer as a global .NET tool:

```bash
dotnet tool install --global TermBlade.CsvViewer
tbcsv ./data.csv
```

`tbcsv` is an independent command-line application packaged from `src/TermBlade.CsvViewer`.
It uses a Razor-hosted `Table` component from `TermBlade.Razor` and behaves like `less` for CSV files: it renders a fixed-width table, keeps headers visible,
auto-detects common delimiters (comma, semicolon, tab, and pipe), and supports keyboard
scrolling with arrows, Page Up/Down, Home/End, `q`, or `Esc`. Use `--delimiter <char>` to
force a separator and `--no-header` when the first row contains data instead of headers.

## TermBlade.FileManager

Install the terminal file manager as a global .NET tool:

```bash
dotnet tool install --global TermBlade.FileManager
tbfm
```

You can also start it in a specific directory:

```bash
tbfm ./src
```

The file manager is a Razor-hosted terminal UI with multiple file panels, sidebar,
metadata, clipboard, preview, command bar, shell prompt, and SPF commands such as
`split`, `open <PATH>`, `cd <PATH>`, `mkdir`, `touch`, `rename`, `copy`, `cut`,
`paste`, `delete`, and `refresh`. Destructive actions require confirmation.

Navigation uses `Up`/`Down` or `k`/`j` to move the cursor, `Enter` or `l` to
open the selected directory or file, and `h` or `Backspace` to go to the parent
directory. Press `s` to focus the sidebar, move through Home/Pinned/Disks entries,
and press `Enter` to jump to the selected location. Press `P` to focus the preview;
then use arrows or `h`/`j`/`k`/`l` to scroll it vertically and horizontally.
Readable text files render through the `Code` component with syntax highlighting.

Press `n` to split the file panel, `Tab` or `H` to move between panels and `w` to close one.
Toggle the preview with `f` and the footer with `F`. Press `p` for processes or `m` for metadata.
Press `q` or `Esc` to quit from the file panel.

Press `>` for SPF commands. Try `cd ~`, `open ${HOME}` or `split`.
For `cd` and `open`, a whole argument of the form `$(command)` runs in the active directory.
For example, `open $(dirname $(which bash))` opens Bash's directory on Unix with those utilities installed.
On Windows, try `open $(cd)`. The command must succeed and print one directory path.

Press `:` to run a noninteractive command in `cmd.exe` on Windows or `/bin/sh` on Unix.
The status bar shows its exit code. Press `Esc` or `Ctrl+C` to cancel.
Only enter commands you trust. Both shell mode and `$(...)` run with your permissions and bypass file-operation confirmations.

## Documentation

Visit the [TermBlade documentation site](https://www.evilznet.com/TermBlade/) for detailed guides and API reference.

### Interactive Documentation (xterm.js + Blazor WASM)

[Open the task manager](https://www.evilznet.com/TermBlade/wasm/?app=todo) and press **a** to add a task. Press **p** to pin it, **Space** to finish it or **u** to undo the last change. Tasks stay in memory until you leave the app.

[Build it step by step](https://www.evilznet.com/TermBlade/learn.html), [replay the keyboard exercises](https://www.evilznet.com/TermBlade/guides.html) or [download the .NET 10 project](https://www.evilznet.com/TermBlade/assets/workshop/MyTerminalApp.zip) and run `dotnet run` in the extracted folder. The browser runs the bundled Razor components in WebAssembly and displays ANSI output through xterm.js. Press **Ctrl+C** for the browser command prompt and try `run dashboard` or `run Slider`. The prompt has no access to the operating system shell.

```bash
# Run locally
cd docs/TermBlade.Docs.Wasm
npm ci
npm run typecheck
npm run build
dotnet run
```

The interactive docs are automatically deployed to GitHub Pages. To enable deployment:

1. Go to **Settings → Pages** in your repository.
2. Under **Source**, select **GitHub Actions**.

See [`docs/TermBlade.Docs.Wasm/README.md`](docs/TermBlade.Docs.Wasm/README.md) for details.

For maintainers, [`docs/architecture.md`](docs/architecture.md) describes the rendering pipeline and [`docs/performance.md`](docs/performance.md) records the ANSI and text-buffer hot-path invariants.

## Key Types

| Type | Description |
|---|---|
| `Rgba` | Packed color: RGB, ANSI-256 indexed, or terminal-default intent |
| `CellBuffer` | 2D terminal cell grid with text, borders, blitting, alpha blend |
| `TextBuffer` | Styled text storage (read-only display) |
| `EditBuffer` | Rope-backed editor: cursor, insert/delete, undo/redo |
| `Renderer` | Diff-based ANSI terminal renderer with alternate-screen support |
| `SyntaxStyle` | Named style definitions with priority-aware merging |
| `EventEmitter` | Simple on/off/once/emit event bus |
| `PluginRegistry` | `IPlugin` registration and lifecycle |
