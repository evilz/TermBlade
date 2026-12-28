# Measuring frame allocations

Run the benchmark from the repository root with the .NET 10 SDK.

```sh
dotnet run -c Release --file benchmarks/Frames.cs
```

Each scenario warms up for 500 iterations, then measures 2,000 iterations. The program reports elapsed microseconds and managed bytes allocated on the calling thread per iteration. Compare runs on the same machine and SDK.

## Results on Windows, .NET 10

The baseline used the same benchmark with the renderer from commit `ac20056`. Values are mean bytes per iteration, rounded down to whole bytes.

| Scenario | Baseline | After buffer and traversal reuse |
| --- | ---: | ---: |
| Unchanged 80 × 24 frame | 38,512 | 0 |
| One alternating cell | 38,616 | 0 |
| Alternating full background | 117,356 | 0 |
| Traverse 50 zero-size children and draw one rounded border | 11,368 | 0 |

The first three scenarios use `Renderer` with `TextWriter.Null`. This runs the diff and ANSI formatting without terminal I/O. The last measures tree traversal and border drawing separately. These numbers exclude initialization, resizing, text reflow, full layout, Razor updates and terminal latency. They do not predict application frame rates.

## What to preserve

- Compare cells before formatting. Append cursor moves, attributes, colors and graphemes to the reusable builder. When attributes change, reset them before reapplying colors.
- Keep the caller's writable buffer stable in `Renderer`. In `CliRenderer`, reuse the previous frame as scratch space only after the diff completes.
- Rebuild the ordered child list when children or their stacking order change. Preserve insertion order for equal `ZIndex` values.
- Use the rope's line and offset queries for cursor movement. Request the whole document only when a caller needs the text.
- Test both the exact first frame and a repeated frame. For application measurements, use a real terminal and include layout, input and scrolling.

See [the rendering pipeline](architecture.md) for buffer ownership and event ordering.

The additional scroll scenario puts that tree in a bordered `ScrollBox` with its vertical scrollbar. Before changing hex parsing, it allocated 680 bytes per iteration. Reading the color channels directly from a span reduced that to zero after warmup.

## Font lookup

Run `dotnet run -c Release --file benchmarks/FontLookup.cs` with `DOTNET_TieredCompilation=0` for a comparison without mid-run JIT tier changes. On the same machine the 37- and 44-key font tables took 23.0–23.8 ms per lookup batch using dictionaries and 9.0–10.4 ms with frozen dictionaries. Each batch looks up the same string 100,000 times and includes a glyph missing from the tiny font. The renderer freezes these tables once at initialization. The benchmark excludes construction.
