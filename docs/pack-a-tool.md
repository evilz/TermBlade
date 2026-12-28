# Package a TermBlade command as a .NET tool

Build a command named `tbnote` that prints one line inside a border. It exits immediately, so its output also works in a pipeline. Start in an empty directory with the .NET 10 SDK.

## Define the package

Save this project as `Note.csproj`. The package ID identifies the package in a feed. The tool command name is what users type.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <PackAsTool>true</PackAsTool>
    <ToolCommandName>tbnote</ToolCommandName>
    <PackageId>Example.TermBlade.Note</PackageId>
    <Version>1.0.0</Version>
    <Authors>Example</Authors>
    <Description>Print a bordered terminal note.</Description>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TermBlade.Core" Version="0.1.1" />
  </ItemGroup>
</Project>
```

## Handle arguments and draw the note

Save this as `Program.cs`. The two options become the text and width passed to the drawing function. The width includes the border. The command accepts printable ASCII so the length check matches terminal columns and excludes terminal control sequences.

```csharp
using System.Text;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;

if (args is not ["--width", var size, "--text", var message] ||
    !int.TryParse(size, out int width) || width is < 4 or > 200 ||
    message.Length > width - 2 || message.Any(c => c is < ' ' or > '~'))
{
  Console.Error.WriteLine("Usage: tbnote --width 4..200 --text \"message\"");
  return 2;
}

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine(DrawNote(width, message));
return 0;

static string DrawNote(int width, string message)
{
  using var buffer = CellBuffer.Create(width, 3);
  var fg = Rgba.FromInts(255, 255, 255);
  var bg = Rgba.FromInts(0, 0, 0);
  buffer.DrawBox(0, 0, width, 3, fg, bg);
  buffer.DrawText(message, 1, 1, fg, bg);
  return Encoding.UTF8.GetString(buffer.GetRealCharBytes(true));
}
```

The function owns and disposes its buffer. The process uses the default Ctrl+C behavior. It never switches screen modes or starts a keyboard reader.

## Test both exit paths

```sh
dotnet run -- --width 8 --text Ready
```

Expect exit code 0 and three lines.

```text
┌──────┐
│Ready │
└──────┘
```

Run `dotnet run -- --width 4 --text Ready`. Expect usage on stderr and exit code 2. Check `$LASTEXITCODE` in PowerShell or `$?` in a POSIX shell immediately after the command.

## Install from a local feed

```sh
dotnet pack -c Release -o ./feed
dotnet tool install Example.TermBlade.Note --tool-path ./tools --source ./feed --version 1.0.0
./tools/tbnote --width 8 --text Ready
```

The installed command prints the same three lines. On Windows you can also invoke `./tools/tbnote.exe`. To test an upgrade and remove the installation, run the following from the same directory.

```sh
dotnet pack -c Release -o ./feed -p:Version=1.0.1
dotnet tool update Example.TermBlade.Note --tool-path ./tools --source ./feed --version 1.0.1
./tools/tbnote --width 8 --text Ready
dotnet tool uninstall Example.TermBlade.Note --tool-path ./tools
```

If restore cannot find TermBlade.Core, check `dotnet nuget list source` for nuget.org. If the border wraps, choose a width smaller than the terminal. If the corners look wrong, use a UTF-8 terminal with a monospace font. For an interactive command, see the [CSV viewer](../src/TermBlade.CsvViewer) and its Razor host.
