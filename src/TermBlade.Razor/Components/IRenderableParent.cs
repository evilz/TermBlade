using TermBlade.Core.Renderables;

namespace TermBlade.Razor.Components;

/// <summary>
/// Represents irenderable parent.
/// </summary>
public interface IRenderableParent
{
  /// <summary>Attaches the child to this container for layout and rendering.</summary>
  void AddChild(Renderable child);
  /// <summary>Detaches the child from this container without disposing the component.</summary>
  void RemoveChild(Renderable child);
}
