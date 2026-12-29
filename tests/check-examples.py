"""Compile the examples readers copy and exercise a private .NET tool installation."""
from pathlib import Path
from tempfile import TemporaryDirectory
import html
import os
import re
import subprocess
import zipfile

root = Path(__file__).resolve().parents[1]
readme = (root / "README.md").read_text(encoding="utf-8")
guide = (root / "docs/pack-a-tool.md").read_text(encoding="utf-8")
tutorial = (root / "docs/learn.html").read_text(encoding="utf-8")


def block(markdown, language):
    return markdown.split("```" + language + "\n", 1)[1].split("```", 1)[0]


def snippet(name):
    match = re.search(f'<pre id="{name}"[^>]*><code>(.*?)</code>', tutorial, re.S)
    return html.unescape(match.group(1))


def run(directory, *args, expected=0):
    result = subprocess.run(args, cwd=directory, capture_output=True, encoding="utf-8", errors="replace")
    if result.returncode != expected:
        raise RuntimeError(f"{args} returned {result.returncode}\n{result.stdout}\n{result.stderr}")
    return result


with TemporaryDirectory() as temp:
    workspace = Path(temp)
    hello = workspace / "HelloBlade"
    run(workspace, "dotnet", "new", "console", "-n", hello.name, "-f", "net10.0")
    run(hello, "dotnet", "add", "package", "TermBlade.Core")
    (hello / "Program.cs").write_text(block(readme, "csharp"), encoding="utf-8")
    assert run(hello, "dotnet", "run").stdout.endswith(block(readme, "text"))

    app = workspace / "MyTerminalApp"
    run(workspace, "dotnet", "new", "console", "-n", app.name, "-f", "net10.0")
    run(app, "dotnet", "add", "package", "TermBlade.Razor")
    project = app / "MyTerminalApp.csproj"
    project.write_text(project.read_text(encoding="utf-8-sig").replace("Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Razor"), encoding="utf-8")
    (app / "Program.cs").write_text(snippet("program-code"), encoding="utf-8")
    (app / "_Imports.razor").write_text(snippet("imports-code"), encoding="utf-8")
    for example in ("dashboard-code", "input-code", "todo-code"):
        (app / "Dashboard.razor").write_text(snippet(example), encoding="utf-8")
        run(app, "dotnet", "build")

    archive = root / "docs/assets/workshop/MyTerminalApp.zip"
    download = workspace / "download"
    download.mkdir()
    with zipfile.ZipFile(archive) as project_zip:
        for name in ("Dashboard.razor", "Program.cs", "_Imports.razor", "MyTerminalApp.csproj"):
            content = project_zip.read(name).decode("utf-8")
            if name != "MyTerminalApp.csproj":
                assert content.strip() == (app / name).read_text(encoding="utf-8").strip(), name
            (download / name).write_text(content, encoding="utf-8")
    run(download, "dotnet", "build")

    note = workspace / "note"
    note.mkdir()
    (note / "Note.csproj").write_text(block(guide, "xml"), encoding="utf-8")
    (note / "Program.cs").write_text(block(guide, "csharp"), encoding="utf-8")
    message = ["--width", "8", "--text", "Ready"]
    assert run(note, "dotnet", "run", "--", *message).stdout.endswith(block(guide, "text"))
    assert "Usage:" in run(note, "dotnet", "run", "--", "--width", "4", "--text", "Ready", expected=2).stderr
    executable = note / "tools" / ("tbnote.exe" if os.name == "nt" else "tbnote")
    for action, version in (("install", "1.0.0"), ("update", "1.0.1")):
        run(note, "dotnet", "pack", "-c", "Release", "-o", "./feed", "-p:Version=" + version)
        run(note, "dotnet", "tool", action, "Example.TermBlade.Note", "--tool-path", "./tools", "--source", "./feed", "--version", version)
        assert run(note, executable, *message).stdout == block(guide, "text")
    run(note, "dotnet", "tool", "uninstall", "Example.TermBlade.Note", "--tool-path", "./tools")
    assert not executable.exists()
    print("Core, Razor and local tool examples passed.")
