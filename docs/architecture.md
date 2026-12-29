# How TermBlade draws a frame

A renderable owns state. Layout turns its size constraints into coordinates. The renderable then writes cells into a buffer. The renderer compares those cells with the previous frame and sends ANSI sequences to the terminal.

## Choose a renderer

Use `Renderer` when your application controls the loop. Call `Initialize()` to set up the terminal, draw into `GetFrameBuffer()`, then call `Render()`. The writable buffer keeps its contents between frames. The renderer copies the cells to a separate snapshot for comparison. An unchanged frame can still emit cursor controls. Dispose the renderer to restore the cursor and leave the alternate screen.

Use `CliRenderer` for a tree of renderables. It manages input, resize events, terminal modes and the render loop. The constructor validates and copies the settings. The loop clears a spare buffer, draws the tree and exchanges the buffers after a successful frame. Call `Stop()` to end the loop and dispose the renderer when done. If a renderable throws, `Start()` restores the terminal and rethrows the exception. Check `Exception.Data["TermBlade.Renderable"]` for the failing component's ID.

## Flex layout

Each container lays out one row or column. Children use coordinates relative to the parent. Absolute children are placed separately, with left and top taking precedence over right and bottom. They consume no flex space.

On the main axis the basis takes precedence over an explicit size. Auto starts at zero, so give visible text a height in a column or set a growth factor. Free space is divided by growth or shrink weights, then min/max constraints apply once. Justification distributes any space left over. Sizes and positions stay fractional until the final conversion to integer cells.

Reverse directions change the order of placement. Physical margins keep their sides, including unequal margins on reversed items. An automatic cross size fills the available space after margins and bottoms out at zero.

## Geometry and color

Buffer dimensions must be positive. The cell count must fit in a .NET array. Layout can give a child zero space, in which case it has nothing to draw. Coordinates start at zero. A clip includes its left and top edges and excludes its right and bottom edges. A nested `ScrollBox` intersects its viewport with the parent's clip and restores the previous clip even if a child throws.

A cell stores a code point, optional grapheme text, foreground, background and attributes. An `Rgba` value can represent RGB, an ANSI palette entry or the terminal default. Opaque rendering preserves this distinction.

`Opacity` multiplies down the tree. Two levels at 0.5 give the child an effective opacity of 0.25. Zero skips the subtree. For fractional opacity, each draw blends its background over the existing background and its foreground over the resulting color. Overlapping draws therefore accumulate even inside one parent.

## Editing and input

Terminal positions count columns. Editor offsets count UTF-16 code units. For example, `界` occupies one UTF-16 code unit and usually two columns. Use `KeyEvent.InputText` for text input that can include supplementary characters.

`TextBuffer` holds styled display text. `EditBuffer` uses a rope whose nodes track text length and newline count. Cursor movement can look up a row without splitting the whole document. `Textarea` wraps at whitespace and breaks long tokens in `"word"` mode. Set `WrapMode="none"` to scroll horizontally with the cursor.

## Events and Razor

`EventEmitter.Emit` takes a snapshot of the subscriptions and calls them in registration order on the emitting thread. Changes to subscriptions affect later emissions. Concurrent emissions may overlap. A `Once` callback runs at most once even if it emits the same event again. Exceptions propagate to the caller and stop that emission.

Keep Razor component updates on the Blazor dispatcher and await asynchronous work. Dispose subscriptions and JavaScript references with the component. The [interactive site](TermBlade.Docs.Wasm/README.md) mounts registered gallery demos by their .NET types so the trimmer can follow the references. The [MCP server](mcp.md) uses the same catalog and reads parameter metadata from the compiled Razor library.

## Update the API reference

Build the solution and regenerate the reference from the repository root after changing public signatures, XML documentation or gallery demos.

```sh
dotnet build TermBlade.slnx
dotnet run --file tools/ApiReference.cs
dotnet test TermBlade.slnx --no-build
```

The generator reads the compiled assemblies and XML comments in the test output. It also synchronizes the demo source blocks in [components.html](components.html) with the gallery. Edit the source comments for member descriptions. Keep manual page edits outside the generated section of [api.html](api.html).

## Chart coordinates and clipping

A line chart spaces samples by index. A time series uses elapsed time between the first and last samples. Both feed the same Braille rasterizer, which reuses its pixel grid across frames. A single finite value draws one dot. Missing or nonfinite values break the line.

Line charts, heat maps and candles use finite bounds from the data or explicit limits. Heat maps leave missing cells blank. A pie ignores nonpositive or nonfinite weights, so a single positive slice fills the circle. Each chart intersects its own drawing area with its parent's clip and restores that clip after painting.

## Browser terminal

The documentation site links the tutorial and gallery Razor files at build time. For each launch, `BrowserApplication` creates a service provider and mounts the selected component with a closed generic call. It uses an in-memory terminal without starting the native console loop. xterm.js sends keyboard data and resize events in order. The host parses keys with `StdinParser`, updates the focused control and calls `CliRenderer.RenderFrame`. Resizing invalidates the previous frame. An unchanged frame emits no ANSI output.

The workshop controls send key sequences to their own same-origin iframe. The gallery starts one application on request and keeps the static example visible until the terminal is ready. Leaving an app disposes its component tree and subscriptions. State is local to that launch. The `demo` command and `?preview=` route still capture a single frame for screenshots.
