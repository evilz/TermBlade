using System.Diagnostics;

namespace TermBlade.FileManager;

internal static class PromptShell
{
  // Only commands entered in the prompt reach this boundary. Paths are data.
  internal static async Task<(int ExitCode, string? Path)> RunAsync(
      string command, string directory, bool capturePath, CancellationToken cancellationToken)
  {
    var windows = OperatingSystem.IsWindows();
    var start = new ProcessStartInfo
    {
      FileName = windows ? System.IO.Path.Combine(Environment.SystemDirectory, "cmd.exe") : "/bin/sh",
      WorkingDirectory = directory,
      RedirectStandardInput = true,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
      CreateNoWindow = true
    };
    if (windows) start.ArgumentList.Add("/d");
    start.ArgumentList.Add(windows ? "/c" : "-c");
    start.ArgumentList.Add(command);
    cancellationToken.ThrowIfCancellationRequested();
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Command failed to start.");
    process.StandardInput.Close();
    try
    {
      var errors = process.StandardError.BaseStream.CopyToAsync(Stream.Null, cancellationToken);
      string? path = null;
      if (capturePath)
      {
        // Bound memory even if the command produces an endless stream without newlines.
        var output = new char[32769];
        int length = await process.StandardOutput.ReadBlockAsync(output, cancellationToken).ConfigureAwait(false);
        if (length == output.Length) throw new InvalidDataException("Command output exceeded 32768 characters.");
        path = new string(output, 0, length).TrimEnd('\r', '\n');
      }
      else
      {
        await process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, cancellationToken).ConfigureAwait(false);
      }
      await errors.ConfigureAwait(false);
      await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
      return (process.ExitCode, path);
    }
    finally
    {
      if (!process.HasExited) process.Kill(entireProcessTree: true);
    }
  }
}
