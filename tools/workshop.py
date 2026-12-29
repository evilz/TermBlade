"""Sync compiled checkpoints with Learn and package the standalone .NET example."""
import html
import re
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
learn = root / "docs/learn.html"
page = learn.read_text(encoding="utf-8")
samples = root / "samples/TermBlade.Razor.Samples/Components"
sources = {
    "dashboard-code": root / "docs/TermBlade.Docs.Wasm/Terminal/Previews/Demos/Starter.razor",
    "input-code": samples / "TutorialDashboardSample.razor",
    "todo-code": samples / "TodoSample.razor",
}


def snippet(name):
    match = re.search(f'<pre id="{name}"[^>]*><code>(.*?)</code>', page, re.S)
    if not match:
        raise ValueError(f"Missing Learn checkpoint {name}")
    return match


for name, path in sources.items():
    first, last = snippet(name).span(1)
    source = path.read_text(encoding="utf-8").strip()
    page = page[:first] + html.escape(source, quote=False) + page[last:]
learn.write_text(page, encoding="utf-8", newline="\n")

project = """<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TermBlade.Razor" Version="0.1.1" />
  </ItemGroup>
</Project>
"""
files = {"MyTerminalApp.csproj": project}
for filename, name in [("Program.cs", "program-code"), ("_Imports.razor", "imports-code"), ("Dashboard.razor", "todo-code")]:
    files[filename] = html.unescape(snippet(name)[1]).strip() + "\n"
with zipfile.ZipFile(root / "docs/assets/workshop/MyTerminalApp.zip", "w") as archive:
    for name, content in files.items():
        entry = zipfile.ZipInfo(name)
        entry.create_system = 3
        entry.external_attr = 0o100644 << 16
        archive.writestr(entry, content)
