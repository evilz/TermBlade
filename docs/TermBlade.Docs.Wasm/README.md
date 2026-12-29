# Interactive documentation

The site runs a Blazor WebAssembly app inside the browser. The terminal route accepts a fixed set of commands and has no access to the operating system shell. The preview route mounts the selected gallery demo in an isolated Razor host, captures one 54 × 18 frame and writes ANSI output to xterm.js.

## Local Development

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 24](https://nodejs.org/)

### Build and Run

```bash
# 1. Install npm dependencies
cd docs/TermBlade.Docs.Wasm
npm ci
npm run typecheck

# 2. Build the JS bundle
npm run build

# 3. Run the Blazor WASM app
dotnet run
```

Open the URL printed by the host. Append `?app=todo` for the task manager or `?app=dashboard` for the keyboard selector. Click inside the terminal to type. Press Ctrl+C to dispose the current app and return to the command prompt. Changing demos discards the session.

At the prompt, type `help` and press Enter. Use Backspace to correct a command and Ctrl+C to cancel it. The shell ignores arrow and navigation keys.

### Rebuild JS after TypeScript changes

```bash
cd docs/TermBlade.Docs.Wasm
npm run build
```

## Available Commands

| Command | Description |
|---------|-------------|
| `help` | Show available commands |
| `clear` | Clear the terminal screen |
| `components` | List all TermBlade components |
| `run todo` | Add, edit, filter, pin and undo tasks |
| `run starter` | Show the first layout in Learn |
| `run dashboard` | Move the selection with the arrow keys |
| `run <component>` | Mount a gallery component, for example `run Slider`. Static demos have no key bindings. |
| `demo <name>` | Render the first frame of a gallery demo, for example `demo Table` |
| `about` | Show information about TermBlade |

## Adding New Commands

1. Create a class implementing `ITerminalCommand` in `Terminal/Commands/`.
2. Register it in `TerminalPage.razor`'s `OnAfterRenderAsync`.

```csharp
public class MyCommand : ITerminalCommand
{
    public string Name => "mycommand";
    public string Description => "Print a greeting";

    public async Task ExecuteAsync(string[] args, ITerminalOutput output)
    {
        await output.WriteLineAsync("\x1b[1;33mHello from my command!\x1b[0m");
    }
}
```

## Add a preview

Add the demo to the gallery and its catalog. Register its closed generic mount call in `Terminal/Previews/ComponentPreviewService.cs`. The explicit reference keeps the Razor component available after trimming. The gallery tests check every demo for visible output.

## Deployment

The [Pages workflow](../../.github/workflows/deploy.yml) builds the bundle, publishes the app and copies its static files into `wasm/`. Open `?preview=Table` at the app root to check the table headers and rows after publishing. The static component examples remain available when the WebAssembly application is absent.

## Verify the published site and refresh screenshots

From this directory, build the bundle as above. Set `CHROME_BIN` to an installed Chrome or Chromium executable. Run the following commands.

```sh
dotnet publish -c Release -o obj/site
node verify.mjs
node verify.mjs --capture
node verify.mjs --workshop
```

The default check exercises the shell, resize, gallery launches, keyboard input, touch controls and the five guided replays. Use `--workshop` to refresh the terminal screenshots in `docs/assets/workshop/`. From the repository root, run `python tools/workshop.py` after changing a tutorial component. It refreshes Learn and the source ZIP. Run `python tests/check-examples.py` to build the checkpoints and downloaded project.

The default check includes four representative previews. The capture option visits every showcase and writes its first frame to `docs/assets/components/<Name>.png`. Review the images before committing them. The tests check that each section links to its own PNG.
