using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TermBlade.Razor.Samples.Components;

internal sealed partial record ExplorerData(string Title, IReadOnlyList<ExplorerItem> Items)
{
  private const string Example = """
      {
        "openapi":"3.1.0", "info":{"title":"Library","version":"1.0"},
        "paths":{
          "/books":{"get":{"summary":"List available books","responses":{"200":{"description":"Book list"}}},
                    "post":{"summary":"Add a book","responses":{"201":{"description":"Book created"}}}},
          "/books/{id}":{"parameters":[{"name":"id","in":"path","required":true}],
            "get":{"summary":"Find a book","responses":{"200":{"description":"Book found"},"404":{"description":"No such book"}}}}
        }
      }
      """;

  internal static async Task<ExplorerData> LoadAsync(string mode, string? source, CancellationToken cancellation)
  {
    if (mode == "openapi")
      return Api(source == null ? Example : await File.ReadAllTextAsync(source, cancellation));

    if (source != null && (!RepositoryName().IsMatch(source) || source.Split('/')[1] is "." or ".."))
      throw new InvalidDataException("Expected a GitHub repository in owner/name form.");

    var repository = source ?? "{owner}/{repo}";
    using var process = new Process
    {
      StartInfo = new(FindGitHubCli())
      {
        ArgumentList = { "api", $"repos/{repository}/issues?state=open&per_page=100" },
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        Environment = { ["GH_PROMPT_DISABLED"] = "1" }
      }
    };
    process.Start();
    try
    {
      var output = process.StandardOutput.ReadToEndAsync(cancellation);
      var errors = process.StandardError.ReadToEndAsync(cancellation);
      await process.WaitForExitAsync(cancellation);
      var message = await errors;
      var json = await output;
      if (process.ExitCode != 0) throw new InvalidDataException(message.Trim());
      return GitHub(source ?? "Current repository", json);
    }
    finally
    {
      if (!process.HasExited) process.Kill(entireProcessTree: true);
    }
  }

  private static string FindGitHubCli()
  {
    var name = OperatingSystem.IsWindows() ? "gh.exe" : "gh";
    foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
    {
      if (!Path.IsPathFullyQualified(directory)) continue;
      var candidate = Path.Combine(directory, name);
      if (File.Exists(candidate)) return Path.GetFullPath(candidate);
    }
    throw new FileNotFoundException("Install GitHub CLI (gh) and add its directory to PATH.");
  }

  [GeneratedRegex(@"\A[a-zA-Z0-9-]+/[a-zA-Z0-9_.-]+\z")]
  private static partial Regex RepositoryName();

  internal static ExplorerData GitHub(string repository, string json)
  {
    using var document = JsonDocument.Parse(json);
    var items = new List<ExplorerItem>();
    foreach (var issue in document.RootElement.EnumerateArray())
    {
      var group = issue.TryGetProperty("pull_request", out _) ? "PR" : "Issue";
      var title = $"#{issue.GetProperty("number")} {Value(issue, "title")}";
      var author = Value(issue.GetProperty("user"), "login");
      var labels = string.Join(", ", issue.GetProperty("labels").EnumerateArray().Select(label => Value(label, "name")));
      var detail = $"{title}\n@{author} · {labels}\n{Value(issue, "html_url")}\n\n{Value(issue, "body")}";
      items.Add(new(group, title, detail));
    }
    return new($"GitHub / {repository}", items);
  }

  internal static ExplorerData Api(string json)
  {
    using var document = JsonDocument.Parse(json);
    var root = document.RootElement;
    if (root.ValueKind != JsonValueKind.Object ||
        !(Value(root, "openapi").StartsWith("3.", StringComparison.Ordinal) || Value(root, "swagger") == "2.0") ||
        !root.TryGetProperty("paths", out var paths) || paths.ValueKind != JsonValueKind.Object)
      throw new InvalidDataException("Expected OpenAPI 3 or Swagger 2 JSON with a paths object.");

    var items = new List<ExplorerItem>();
    foreach (var path in paths.EnumerateObject())
    {
      foreach (var operation in path.Value.EnumerateObject())
      {
        if (operation.Name is not ("get" or "head" or "post" or "put" or "patch" or "delete" or "options" or "trace")) continue;
        var method = operation.Name.ToUpperInvariant();
        var value = operation.Value;
        var lines = new List<string> { $"{method} {path.Name}", Value(value, "summary"), Value(value, "description") };
        foreach (var scope in new[] { path.Value, value })
          if (scope.TryGetProperty("parameters", out var parameters))
            foreach (var parameter in parameters.EnumerateArray())
              lines.Add($"• {Value(parameter, "in")} {Value(parameter, "name")}{Value(parameter, "$ref")} {Value(parameter, "description")}");
        if (value.TryGetProperty("requestBody", out var body))
          lines.Add("Request body " + body.GetRawText());
        if (value.TryGetProperty("responses", out var responses))
          foreach (var response in responses.EnumerateObject())
            lines.Add($"{response.Name}  {Value(response.Value, "description")}{Value(response.Value, "$ref")}");
        items.Add(new(method, path.Name, string.Join("\n", lines)));
      }
    }
    var title = root.TryGetProperty("info", out var info) ? Value(info, "title") : "";
    return new($"OpenAPI / {title}", items);
  }

  private static string Value(JsonElement item, string key) =>
      item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
}
