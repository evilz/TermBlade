#:package Microsoft.CodeAnalysis.CSharp@5.0.0

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

// Run from the repository root after dotnet build TermBlade.slnx.
var configuration = args.FirstOrDefault() ?? "Debug";
var directory = Path.Combine("tests", "TermBlade.Tests", "bin", configuration, "net10.0");
var projects = Directory.GetFiles("src", "*.csproj", SearchOption.AllDirectories)
    .Where(file => XDocument.Load(file).Descendants("GenerateDocumentationFile").Any(e => e.Value == "true"))
    .Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal).ToArray();
var runtime = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
var references = runtime.Concat(Directory.GetFiles(directory, "*.dll"))
    .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
    .Select(file => MetadataReference.CreateFromFile(file)).ToArray();
var compilation = CSharpCompilation.Create("Reference", references: references);
var formats = new SymbolDisplayFormat(
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    memberOptions: SymbolDisplayMemberOptions.IncludeAccessibility | SymbolDisplayMemberOptions.IncludeType |
        SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeModifiers |
        SymbolDisplayMemberOptions.IncludeConstantValue,
    parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName |
        SymbolDisplayParameterOptions.IncludeDefaultValue | SymbolDisplayParameterOptions.IncludeParamsRefOut,
    propertyStyle: SymbolDisplayPropertyStyle.ShowReadWriteDescriptor,
    miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes |
        SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier |
        SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);
const string catalogPath = "docs/components.html";
var catalog = File.ReadAllText(catalogPath).ReplaceLineEndings("\n");
catalog = Regex.Replace(catalog,
    """(?<header>Demo Source <small>\((?<file>\w+Demo\.razor)\)</small></h3>\s*<pre class="code-block"><code>)(?<code>.*?)</code></pre>""",
    match =>
    {
      var file = Path.Combine("samples", "TermBlade.Gallery", "Components", "Demos", match.Groups["file"].Value);
      var source = File.ReadAllText(file).ReplaceLineEndings("\n").TrimEnd();
      var displayed = WebUtility.HtmlDecode(Regex.Replace(match.Groups["code"].Value, "<[^>]*>", "", RegexOptions.None, TimeSpan.FromSeconds(2)));
      if (displayed == source) return match.Value;

      // Escape the entire source before adding markup. Preserve existing highlighting on unchanged demos.
      var highlighted = Regex.Replace(Html(source),
          """&lt;/?\w+|\b\w+(?==)|&quot;.*?&quot;|/?&gt;|@code\b""",
          token =>
          {
            var css = token.Value switch
            {
              "@code" => "razor",
              "&gt;" or "/&gt;" => "punct",
              _ when token.Value.StartsWith("&lt;") => "tag",
              _ when token.Value.StartsWith("&quot;@") => "kw",
              _ when token.Value.StartsWith("&quot;") => "str",
              _ => "attr"
            };
            return $"""<span class="{css}">{token.Value}</span>""";
          }, RegexOptions.None, TimeSpan.FromSeconds(2));
      return match.Groups["header"].Value + highlighted + "</code></pre>";
    }, RegexOptions.Singleline, TimeSpan.FromSeconds(5));
File.WriteAllText(catalogPath, catalog);
var sidebar = new StringBuilder();
var body = new StringBuilder();
int types = 0, members = 0;

foreach (var project in projects)
{
  var reference = references.Single(r => Path.GetFileName(r.FilePath) == project + ".dll");
  var assembly = (IAssemblySymbol)compilation.GetAssemblyOrModuleSymbol(reference)!;
  var summaries = XDocument.Load(Path.Combine(directory, project + ".xml")).Descendants("member")
      .ToDictionary(e => e.Attribute("name")!.Value, e => Contract(e));
  string Describe(ISymbol symbol) => summaries.GetValueOrDefault(symbol.GetDocumentationCommentId() ?? "", "");

  sidebar.AppendLine($"""<div class="sidebar-group"><h3>{project}</h3>""");
  body.AppendLine($"""<section class="api-assembly" id="{project!.ToLowerInvariant().Replace('.', '-')}"><h2>{project}</h2>""");
  var namespaces = Exported(assembly.GlobalNamespace).GroupBy(t => t.ContainingNamespace.IsGlobalNamespace
      ? "Global" : t.ContainingNamespace.ToDisplayString()).OrderBy(g => g.Key, StringComparer.Ordinal);
  foreach (var group in namespaces)
  {
    var anchor = (project + "." + group.Key).ToLowerInvariant().Replace('.', '-');
    sidebar.AppendLine($"""<a href="#{anchor}">{group.Key.Replace("TermBlade.", "")}</a>""");
    body.AppendLine($"""<section id="{anchor}" class="component-section feature-card api-namespace"><h2>{group.Key}</h2>""");
    foreach (var type in group.OrderBy(t => t.MetadataName, StringComparer.Ordinal))
    {
      types++;
      string id = Regex.Replace(type.GetDocumentationCommentId()!.ToLowerInvariant(), @"[.:_\x60-]+", "-", RegexOptions.None, TimeSpan.FromSeconds(2));
      string name = Html(type.ToDisplayString(formats));
      string fullName = Html(type.ToDisplayString());
      if (type.BaseType is { SpecialType: SpecialType.None } parent)
        fullName += " : " + Html(parent.ToDisplayString());
      body.AppendLine($"""<article id="{id}" class="api-type"><div class="api-type-header"><span class="api-kind">{type.TypeKind}</span><h3>{name}</h3></div>""");
      body.AppendLine($"""<pre class="code-block api-signature"><code>{fullName}</code></pre>""");
      if (Describe(type) is { Length: > 0 } summary) body.AppendLine($"<p>{summary}</p>");
      var component = type.Name.ToLowerInvariant();
      if (group.Key == "TermBlade.Razor.Components" && catalog.Contains($"id=\"{component}\""))
        body.AppendLine($"""<p class="api-crosslink"><a href="components.html#{component}">See {name} parameters and Razor source</a></p>""");

      var entries = type.GetMembers().Where(IsPublicMember)
          .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.ToDisplayString(), StringComparer.Ordinal).ToArray();
      if (entries.Length > 0)
      {
        body.AppendLine("""<div class="table-wrapper"><table class="components-table api-members-table"><thead><tr><th>Member</th><th>Kind</th><th>Signature and notes</th></tr></thead><tbody>""");
        foreach (var member in entries)
        {
          members++;
          var constructor = member is IMethodSymbol { MethodKind: MethodKind.Constructor };
          string kind = constructor ? "Constructor" : member.Kind.ToString();
          string signature = Html(member.ToDisplayString(formats));
          string label = constructor ? name : Html(member.Name);
          string notes = Describe(member);
          if (notes.Length > 0) notes = $"<p>{notes}</p>";
          body.AppendLine($"<tr><td><code>{label}</code></td><td>{kind}</td><td><code>{signature}</code>{notes}</td></tr>");
        }
        body.AppendLine("</tbody></table></div>");
      }
      body.AppendLine("</article>");
    }
    body.AppendLine("</section>");
  }
  sidebar.AppendLine("</div>");
  body.AppendLine("</section>");
}

const string path = "docs/api.html";
var template = File.ReadAllText(path);
var inventory = $"<span><strong>{types}</strong> public types</span> <span><strong>{members}</strong> declared public members</span> <span><strong>{projects.Length}</strong> assemblies</span>";
template = Regex.Replace(template, @"<!-- inventory -->[^\n]*", "<!-- inventory -->" + inventory, RegexOptions.None, TimeSpan.FromSeconds(2));
var content = $"""
      <aside class="docs-sidebar" aria-label="API navigation">
        <div class="feature-card sidebar-card">
          <div class="sidebar-header"><h2>API</h2><button class="sidebar-toggle" aria-label="Toggle API list"><span></span><span></span><span></span></button></div>
          <div class="sidebar-body">
{sidebar}          </div>
        </div>
      </aside>
      <div class="docs-content api-content">
        <p>Members appear under the type that declares them. For shared Razor parameters, see <a href="#t-termblade-razor-components-renderablecomponentbase-1">RenderableComponentBase</a>.</p>
{body}      </div>
""";
var start = template.IndexOf("<!-- start generated reference -->", StringComparison.Ordinal);
var end = template.IndexOf("      <!-- end generated reference -->", StringComparison.Ordinal);
var result = template[..template.IndexOf('\n', start)] + "\n" + content + "\n" + template[end..];
File.WriteAllText(path, result.ReplaceLineEndings("\n"));
Console.WriteLine($"{types} types, {members} members");

static IEnumerable<INamedTypeSymbol> Exported(INamespaceOrTypeSymbol parent)
{
  foreach (var child in parent.GetMembers())
  {
    if (child is INamespaceSymbol space)
    {
      foreach (var item in Exported(space)) yield return item;
    }
    else if (child is INamedTypeSymbol { DeclaredAccessibility: Accessibility.Public } type &&
        type.Name != "_Imports" && !type.IsExtension && !type.MetadataName.Contains('<'))
    {
      yield return type;
      foreach (var nested in Exported(type)) yield return nested;
    }
  }
}

static bool IsPublicMember(ISymbol member) =>
    member.DeclaredAccessibility == Accessibility.Public && !member.IsImplicitlyDeclared &&
    member switch
    {
      IMethodSymbol method => method.MethodKind is MethodKind.Ordinary or MethodKind.Constructor
          or MethodKind.UserDefinedOperator or MethodKind.Conversion,
      IFieldSymbol or IPropertySymbol or IEventSymbol => true,
      _ => false
    };

static string Html(string value) => WebUtility.HtmlEncode(value);

static string Contract(XElement member)
{
  var notes = new List<string>();
  foreach (var element in member.Elements())
  {
    var label = element.Name.LocalName switch
    {
      "summary" or "remarks" => "",
      "returns" => "<strong>Return value</strong> ",
      "param" or "typeparam" => $"<code>{Html(element.Attribute("name")?.Value ?? "")}</code> ",
      "exception" => $"<code>{Html(element.Attribute("cref")?.Value.Split('.').Last() ?? "")}</code> ",
      _ => null
    };
    if (label == null) continue;
    foreach (var tag in element.Descendants().Where(t => t.Name.LocalName is "see" or "paramref").ToArray())
      tag.ReplaceWith(tag.Attribute("name")?.Value ?? tag.Attribute("cref")?.Value.Split('.').Last() ?? tag.Value);
    string text = Regex.Replace(element.Value, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(2)).Trim();
    if (text.Length != 0) notes.Add(label + Html(text));
  }
  return string.Join("<br>", notes);
}
