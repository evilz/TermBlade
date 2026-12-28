using Microsoft.Extensions.Options;
using TermBlade.Core.Events;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Hosting;

/// <summary>
/// Configures terminal startup, keyboard shutdown and headless rendering.
/// </summary>
public sealed class TermBladeRazorOptions
{
  /// <summary>
  /// Stop the host when the user presses Ctrl+C.
  /// </summary>
  public bool ExitOnCtrlC { get; set; } = true;
  /// <summary>
  /// Positive frame rate captured when the host creates the renderer. Defaults to 30.
  /// </summary>
  public int TargetFps { get; set; } = 30;
  /// <summary>
  /// Run without opening a native terminal or starting input threads.
  /// </summary>
  public bool Testing { get; set; }
  /// <summary>
  /// Number of simulated terminal columns in testing mode.
  /// </summary>
  public int? TestingWidth { get; set; }
  /// <summary>
  /// Number of simulated terminal rows in testing mode.
  /// </summary>
  public int? TestingHeight { get; set; }
  /// <summary>
  /// Fill color behind the component content.
  /// </summary>
  public string? BackgroundColor { get; set; }
}

/// <summary>
/// Exposes the current terminal renderer and its input events to Razor components.
/// </summary>
public sealed class TermBladeAppContext : IDisposable
{
  /// <summary>
  /// Terminal renderer associated with this host.
  /// </summary>
  public CliRenderer Renderer { get; }
  /// <summary>
  /// Input dispatcher for the current terminal session.
  /// </summary>
  public EventEmitter KeyEvents => Renderer.KeyInput;

  /// <summary>
  /// Associates the renderer and its input events with the Razor host.
  /// </summary>
  /// <param name="options">Initial configuration for this instance.</param>
  public TermBladeAppContext(IOptions<TermBladeRazorOptions> options)
  {
    var settings = options.Value;
    Renderer = new CliRenderer(new CliRendererConfig
    {
      ExitOnCtrlC = settings.ExitOnCtrlC,
      TargetFps = settings.TargetFps,
      Testing = settings.Testing,
      TestingWidth = settings.TestingWidth,
      TestingHeight = settings.TestingHeight,
      BackgroundColor = settings.BackgroundColor
    });
  }

  /// <summary>
  /// Schedules a frame on the owning renderer if the element is still attached.
  /// </summary>
  public void RequestRender() => Renderer.RequestRender();

  /// <summary>
  /// Releases this instance's resources. Repeated calls are safe.
  /// </summary>
  public void Dispose() => Renderer.Destroy();
}
