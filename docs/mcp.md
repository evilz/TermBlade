# Use TermBlade with an AI coding assistant

The local MCP server runs over standard input and output. It reads the compiled Razor parameter definitions and the demo sources embedded in the gallery assembly. It has no tool for executing generated code, reading arbitrary paths or modifying projects.

## Connect a client

From the repository root, build once with the .NET 10 SDK.

```sh
dotnet build src/TermBlade.Mcp -c Release
```

In a client that accepts `mcpServers`, replace `/absolute/path/to/TermBlade` with the checkout directory. On Windows, forward slashes work in JSON paths such as `E:/Projects/TermBlade`.

```json
{
  "mcpServers": {
    "termblade": {
      "command": "dotnet",
      "args": ["/absolute/path/to/TermBlade/src/TermBlade.Mcp/bin/Release/net10.0/TermBlade.Mcp.dll"]
    }
  }
}
```

Restart the client after editing its configuration. If you run the command in a shell, it waits for JSON-RPC requests. Diagnostics go to stderr. Rebuild and restart after changing Razor components or demos.

## Check a design

1. Ask the assistant to call `search_components` with `{"query":"table"}`. The search matches every word in the component name or description. Omit the query to list all entries.
2. Call `get_component` with `{"name":"Table"}`. The result includes inherited parameters, the type of `Rows`, and the contents of `TableDemo.razor`. Names are case-insensitive.
3. Ask for a table that fits 60 columns, with the column names and data you need. Check the generated code against the returned parameters. The gallery [imports](../samples/TermBlade.Gallery/_Imports.razor) show the namespaces used by the demos.
4. Build the consuming project. Test the narrowest terminal you support with real data, including long labels.

The server reflects this checkout. A published package may expose a different API. If the client has no MCP support, start with [llms.txt](llms.txt) and supply the relevant demo source.
