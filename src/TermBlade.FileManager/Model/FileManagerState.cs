using System.Globalization;
using TermBlade.Core.Input;

namespace TermBlade.FileManager;

internal enum FileManagerKeyResult
{
  NotHandled,
  Handled,
  Exit
}

internal enum FileManagerFocus
{
  File,
  Sidebar,
  Processes,
  Metadata,
  Prompt,
  Preview
}

internal sealed class FileManagerState
{
  private const string NoProcessesContent = "✖ No processes running";

  private readonly IFileSystemOperations _fileSystem;
  private PreviewDocument? _cachedPreview;
  private string? _cachedPreviewPath;
  private int _cachedPreviewMaxChars;

  /// <summary>
  /// Gets the panels.
  /// </summary>
  public List<FilePanel> Panels { get; } = [];
  /// <summary>
  /// Gets or sets the sidebar entries.
  /// </summary>
  public IReadOnlyList<SidebarEntry> SidebarEntries { get; private set; }
  /// <summary>
  /// Gets the clipboard.
  /// </summary>
  public FileClipboard Clipboard { get; } = new();
  /// <summary>
  /// Gets or sets the active panel index.
  /// </summary>
  public int ActivePanelIndex { get; private set; }
  /// <summary>
  /// Gets or sets the selected sidebar index.
  /// </summary>
  public int SelectedSidebarIndex { get; private set; }
  /// <summary>
  /// Gets or sets the startup error.
  /// </summary>
  public string? StartupError { get; private set; }
  /// <summary>
  /// Gets or sets the status.
  /// </summary>
  public string Status { get; private set; } = "Ready";
  /// <summary>
  /// Gets or sets the focus.
  /// </summary>
  public FileManagerFocus Focus { get; private set; } = FileManagerFocus.File;
  /// <summary>
  /// Gets or sets the prompt mode.
  /// </summary>
  public PromptMode PromptMode { get; private set; }
  /// <summary>
  /// Gets or sets the prompt text.
  /// </summary>
  public string PromptText { get; private set; } = string.Empty;
  /// <summary>
  /// Gets or sets the preview visible.
  /// </summary>
  public bool PreviewVisible { get; private set; } = true;
  /// <summary>
  /// Gets or sets the preview scroll x.
  /// </summary>
  public int PreviewScrollX { get; private set; }
  /// <summary>
  /// Gets or sets the preview scroll y.
  /// </summary>
  public int PreviewScrollY { get; private set; }
  /// <summary>
  /// Show the processes, metadata and clipboard panels below the directory listing.
  /// </summary>
  public bool FooterVisible { get; private set; } = true;

  public bool IsCommandRunning { get; private set; }

  public bool CommandBarVisible => Focus == FileManagerFocus.Prompt || PendingConfirmation != null ||
      FooterVisible || Status != "Ready";
  /// <summary>
  /// Gets or sets the pending confirmation.
  /// </summary>
  public ConfirmationRequest? PendingConfirmation { get; private set; }

  /// <summary>
  /// Gets the active panel.
  /// </summary>
  public FilePanel ActivePanel => Panels[ActivePanelIndex];

  private FileManagerState(string startPath, IFileSystemOperations fileSystem, IReadOnlyList<SidebarEntry> sidebarEntries)
  {
    _fileSystem = fileSystem;
    SidebarEntries = sidebarEntries;
    Panels.Add(new FilePanel(startPath));
  }

  /// <summary>
  /// Create.
  /// </summary>
  public static FileManagerState Create(
      string startPath,
      IFileSystemOperations fileSystem,
      IReadOnlyList<SidebarEntry>? sidebarEntries = null)
  {
    var state = new FileManagerState(startPath, fileSystem, sidebarEntries ?? BuildDefaultSidebarEntries(startPath));
    if (!fileSystem.DirectoryExists(startPath))
    {
      state.StartupError = $"Start path does not exist: {startPath}";
      state.Status = state.StartupError;
      return state;
    }

    state.RefreshActivePanel(announce: false);
    return state;
  }

  /// <summary>
  /// Refresh active panel.
  /// </summary>
  public void RefreshActivePanel() => RefreshActivePanel(announce: true);

  private void RefreshActivePanel(bool announce)
  {
    Try(() =>
    {
      var previousSelectedPath = ActivePanel.SelectedEntry?.FullPath;
      ActivePanel.Refresh(_fileSystem);
      if (!string.Equals(previousSelectedPath, ActivePanel.SelectedEntry?.FullPath, StringComparison.Ordinal))
      {
        PreviewScrollX = 0;
        PreviewScrollY = 0;
      }

      InvalidatePreviewCache();
      if (announce) Status = $"Refreshed {ActivePanel.CurrentPath}";
    });
  }

  /// <summary>
  /// Open selected.
  /// </summary>
  public void OpenSelected()
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null)
      return;

    Try(() =>
    {
      if (entry.Value.IsDirectory)
      {
        ActivePanel.NavigateTo(entry.Value.FullPath, _fileSystem);
        ResetPreviewState();
      }
      else
      {
        _fileSystem.OpenFile(entry.Value.FullPath);
      }

      Status = entry.Value.IsDirectory ? $"Opened {entry.Value.FullPath}" : $"Launched {entry.Value.Name}";
    });
  }

  /// <summary>
  /// Navigate parent.
  /// </summary>
  public void NavigateParent()
  {
    Try(() =>
    {
      var parent = _fileSystem.GetParentPath(ActivePanel.CurrentPath);
      if (string.Equals(parent, ActivePanel.CurrentPath, StringComparison.Ordinal))
        return;

      if (_fileSystem.DirectoryExists(parent))
      {
        ActivePanel.NavigateTo(parent, _fileSystem);
        ResetPreviewState();
      }
    });
  }

  /// <summary>
  /// Move selection.
  /// </summary>
  /// <param name="delta">The delta value.</param>
  public void MoveSelection(int delta)
  {
    var previousSelectedPath = ActivePanel.SelectedEntry?.FullPath;
    ActivePanel.MoveSelection(delta);
    if (!string.Equals(previousSelectedPath, ActivePanel.SelectedEntry?.FullPath, StringComparison.Ordinal))
      ResetPreviewState();
  }

  /// <summary>
  /// Move sidebar selection.
  /// </summary>
  /// <param name="delta">The delta value.</param>
  public void MoveSidebarSelection(int delta)
  {
    if (SidebarEntries.Count == 0)
      return;

    SelectedSidebarIndex = Math.Clamp(SelectedSidebarIndex + delta, 0, SidebarEntries.Count - 1);
  }

  /// <summary>
  /// Activate selected sidebar entry.
  /// </summary>
  public void ActivateSelectedSidebarEntry()
  {
    if (SidebarEntries.Count == 0)
      return;

    var entry = SidebarEntries[Math.Clamp(SelectedSidebarIndex, 0, SidebarEntries.Count - 1)];
    ChangeDirectory(entry.Path);
    Focus = FileManagerFocus.File;
  }

  /// <summary>
  /// Split active panel.
  /// </summary>
  public void SplitActivePanel()
  {
    var panel = new FilePanel(ActivePanel.CurrentPath);
    panel.Refresh(_fileSystem);
    Panels.Insert(ActivePanelIndex + 1, panel);
    ActivePanelIndex++;
    ResetPreviewState();
    Status = $"Opened panel {ActivePanelIndex + 1}";
  }

  /// <summary>
  /// Close active panel.
  /// </summary>
  public void CloseActivePanel()
  {
    if (Panels.Count <= 1)
      return;

    Panels.RemoveAt(ActivePanelIndex);
    ActivePanelIndex = Math.Clamp(ActivePanelIndex, 0, Panels.Count - 1);
    ResetPreviewState();
    Status = $"Closed panel {ActivePanelIndex + 1}";
  }

  /// <summary>
  /// Focus next panel.
  /// </summary>
  public void FocusNextPanel()
  {
    ActivePanelIndex = (ActivePanelIndex + 1) % Panels.Count;
    ResetPreviewState();
    Focus = FileManagerFocus.File;
  }

  /// <summary>
  /// Focus previous panel.
  /// </summary>
  public void FocusPreviousPanel()
  {
    ActivePanelIndex = (ActivePanelIndex - 1 + Panels.Count) % Panels.Count;
    ResetPreviewState();
    Focus = FileManagerFocus.File;
  }

  /// <summary>
  /// Gets the toggle preview.
  /// </summary>
  public void TogglePreview() => PreviewVisible = !PreviewVisible;

  /// <summary>
  /// Hides or restores the information panels without hiding a pending confirmation.
  /// </summary>
  public void ToggleFooter()
  {
    FooterVisible = !FooterVisible;
    Status = "Ready";
    if (!FooterVisible && Focus is FileManagerFocus.Processes or FileManagerFocus.Metadata)
      Focus = FileManagerFocus.File;
  }

  /// <summary>
  /// Toggle focus.
  /// </summary>
  /// <param name="focus">The focus value.</param>
  public void ToggleFocus(FileManagerFocus focus)
  {
    if (focus is FileManagerFocus.Processes or FileManagerFocus.Metadata)
      FooterVisible = true;
    Focus = Focus == focus ? FileManagerFocus.File : focus;
  }

  /// <summary>
  /// Open prompt.
  /// </summary>
  /// <param name="mode">The mode value.</param>
  public void OpenPrompt(PromptMode mode)
      => OpenPrompt(mode, string.Empty);

  /// <summary>
  /// Open prompt.
  /// </summary>
  /// <param name="mode">The mode value.</param>
  /// <param name="initialText">The initialText value.</param>
  public void OpenPrompt(PromptMode mode, string initialText)
  {
    Focus = FileManagerFocus.Prompt;
    PromptMode = mode;
    PromptText = initialText;
  }

  /// <summary>
  /// Close prompt.
  /// </summary>
  public void ClosePrompt()
  {
    Focus = FileManagerFocus.File;
    PromptMode = PromptMode.None;
    PromptText = string.Empty;
  }

  public void AppendPromptText(string text) => PromptText += text;

  public void BackspacePrompt()
  {
    if (PromptText.Length > 0)
      PromptText = PromptText[..StringInfo.ParseCombiningCharacters(PromptText)[^1]];
  }

  public async Task SubmitPromptAsync(CancellationToken cancellationToken = default)
  {
    var mode = PromptMode;
    var text = PromptText;
    ClosePrompt();

    try
    {
      if (mode == PromptMode.Shell && !string.IsNullOrWhiteSpace(text))
      {
        IsCommandRunning = true;
        Status = "Running command (Esc to cancel)";
        var result = await PromptShell.RunAsync(text, ActivePanel.CurrentPath, false, cancellationToken);
        Status = $"Exit code: {result.ExitCode}";
      }
      else if (mode == PromptMode.Spf)
      {
        var command = PromptParser.ParseSpf(text);
        if (command.Kind is SpfCommandKind.Open or SpfCommandKind.ChangeDirectory)
        {
          var path = await ExpandPromptPathAsync(command.Argument!, cancellationToken);
          command = command with { Argument = path };
        }
        ExecuteSpf(command);
      }
    }
    catch (OperationCanceledException)
    {
      Status = "Command cancelled";
    }
    catch (Exception ex)
    {
      Status = ex.Message;
    }
    finally
    {
      IsCommandRunning = false;
    }
  }

  private async Task<string> ExpandPromptPathAsync(string argument, CancellationToken token)
  {
    // Never evaluate filenames, environment values or the result of a command as shell input.
    if (!argument.StartsWith("$(", StringComparison.Ordinal)) return PathExpander.Expand(argument);
    if (!argument.EndsWith(')') || string.IsNullOrWhiteSpace(argument[2..^1]))
      throw new FormatException("Expected $(command) as the entire path.");

    IsCommandRunning = true;
    Status = "Reading directory (Esc to cancel)";
    var result = await PromptShell.RunAsync(argument[2..^1], ActivePanel.CurrentPath, true, token);
    if (result.ExitCode != 0) throw new InvalidOperationException($"Exit code: {result.ExitCode}");
    if (string.IsNullOrWhiteSpace(result.Path) || result.Path.Any(char.IsControl))
      throw new InvalidDataException("Expected one directory path on stdout.");
    return result.Path;
  }

  private void ExecuteSpf(SpfCommand command)
  {
    switch (command.Kind)
    {
      case SpfCommandKind.Split:
        SplitActivePanel();
        break;
      case SpfCommandKind.Open:
        OpenPanelAt(command.Argument);
        break;
      case SpfCommandKind.ChangeDirectory:
        ChangeDirectory(command.Argument);
        break;
      case SpfCommandKind.MakeDirectory:
        CreateDirectory(command.Argument ?? string.Empty);
        break;
      case SpfCommandKind.Touch:
        CreateFile(command.Argument ?? string.Empty);
        break;
      case SpfCommandKind.Rename:
        RenameSelected(command.Argument ?? string.Empty);
        break;
      case SpfCommandKind.Copy:
        CopySelected(cut: false);
        break;
      case SpfCommandKind.Cut:
        CopySelected(cut: true);
        break;
      case SpfCommandKind.Paste:
        PasteClipboard(command.Argument);
        break;
      case SpfCommandKind.Delete:
        RequestDeleteSelected();
        break;
      case SpfCommandKind.Refresh:
        RefreshActivePanel();
        break;
      default:
        Status = "Unknown SPF command";
        break;
    }
  }

  /// <summary>
  /// Handle spf key.
  /// </summary>
  /// <param name="key">The key value.</param>
  public FileManagerKeyResult HandleSpfKey(KeyEvent key)
  {
    if (PendingConfirmation is not null)
    {
      if (key.Name is "y" or "Y")
        ConfirmPending();
      else if (key.Name is "n" or "N" or "escape")
        CancelPending();
      else
        return FileManagerKeyResult.NotHandled;

      return FileManagerKeyResult.Handled;
    }

    switch (key.Name)
    {
      case "q":
      case "escape":
        return FileManagerKeyResult.Exit;
      case "s":
        ToggleFocus(FileManagerFocus.Sidebar);
        return FileManagerKeyResult.Handled;
      case "p":
        ToggleFocus(FileManagerFocus.Processes);
        return FileManagerKeyResult.Handled;
      case "m":
        ToggleFocus(FileManagerFocus.Metadata);
        return FileManagerKeyResult.Handled;
      case ":":
        OpenPrompt(PromptMode.Shell);
        return FileManagerKeyResult.Handled;
      case ">":
        OpenPrompt(PromptMode.Spf);
        return FileManagerKeyResult.Handled;
      case "f":
        TogglePreview();
        return FileManagerKeyResult.Handled;
      case "F":
        ToggleFooter();
        return FileManagerKeyResult.Handled;
      case "n":
      case "N":
        SplitActivePanel();
        return FileManagerKeyResult.Handled;
      case "w":
        CloseActivePanel();
        return FileManagerKeyResult.Handled;
      case "tab":
      case "L":
        FocusNextPanel();
        return FileManagerKeyResult.Handled;
      case "H":
        FocusPreviousPanel();
        return FileManagerKeyResult.Handled;
      case "left" when key.Shift:
        FocusPreviousPanel();
        return FileManagerKeyResult.Handled;
      case "up":
      case "k":
        MoveOrSidebar(deltaY: -1);
        return FileManagerKeyResult.Handled;
      case "down":
      case "j":
        MoveOrSidebar(deltaY: 1);
        return FileManagerKeyResult.Handled;
      case "return":
      case "right":
      case "l":
        if (Focus == FileManagerFocus.Sidebar)
          ActivateSelectedSidebarEntry();
        else
          OpenSelected();
        return FileManagerKeyResult.Handled;
      case "h":
      case "left":
      case "backspace":
        NavigateParent();
        return FileManagerKeyResult.Handled;
      case "ctrl+n":
        OpenPrompt(PromptMode.Spf, "touch ");
        return FileManagerKeyResult.Handled;
      case "ctrl+r":
        OpenPrompt(PromptMode.Spf, "rename ");
        return FileManagerKeyResult.Handled;
      case "ctrl+c":
        CopySelected(cut: false);
        return FileManagerKeyResult.Handled;
      case "ctrl+x":
        CopySelected(cut: true);
        return FileManagerKeyResult.Handled;
      case "ctrl+v":
      case "ctrl+w":
        PasteClipboard();
        return FileManagerKeyResult.Handled;
      case "ctrl+d":
      case "delete":
        RequestDeleteSelected();
        return FileManagerKeyResult.Handled;
      default:
        return FileManagerKeyResult.NotHandled;
    }
  }

  /// <summary>
  /// Build spf metadata content.
  /// </summary>
  public string BuildSpfMetadataContent()
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null)
      return "Name\nSize\nDate Modified\nPermissions\nOwner\nGroup";

    var modified = entry.Value.LastWriteTime == DateTimeOffset.MinValue
        ? string.Empty
        : entry.Value.LastWriteTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    var permissions = GetDisplayPermissions(entry.Value);

    return string.Join('\n',
        $"Name          {entry.Value.Name}",
        $"Size          {FormatSize(entry.Value.Size)}",
        $"Date Modified {modified}",
        $"Permissions   {permissions}",
        $"Owner         {entry.Value.Owner}",
        $"Group         {entry.Value.Group}");
  }

  /// <summary>
  /// Build spf clipboard content.
  /// </summary>
  public string BuildSpfClipboardContent()
  {
    if (Clipboard.SourcePath is null)
      return "✖ No content in clipboard";

    var operation = Clipboard.IsCut ? "Cut" : "Copy";
    return $"{operation}\n{Clipboard.SourcePath}";
  }

  private static string GetDisplayPermissions(FileManagerEntry entry)
  {
    if (!string.IsNullOrWhiteSpace(entry.Permissions))
      return entry.Permissions;

    return entry.IsDirectory ? "drwxrwxrwx" : "-rw-rw-rw-";
  }

  /// <summary>
  /// Gets the build spf processes content.
  /// </summary>
  public string BuildSpfProcessesContent() => IsCommandRunning
      ? Status : NoProcessesContent;

  /// <summary>
  /// Create directory.
  /// </summary>
  /// <param name="name">The name value.</param>
  public void CreateDirectory(string name)
  {
    Try(() =>
    {
      _fileSystem.CreateDirectory(_fileSystem.Combine(ActivePanel.CurrentPath, name));
      RefreshActivePanel();
    });
  }

  /// <summary>
  /// Create file.
  /// </summary>
  /// <param name="name">The name value.</param>
  public void CreateFile(string name)
  {
    Try(() =>
    {
      _fileSystem.CreateFile(_fileSystem.Combine(ActivePanel.CurrentPath, name));
      RefreshActivePanel();
    });
  }

  /// <summary>
  /// Rename selected.
  /// </summary>
  /// <param name="newName">The newName value.</param>
  public void RenameSelected(string newName)
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null || string.IsNullOrWhiteSpace(newName))
      return;

    Try(() =>
    {
      _fileSystem.Rename(entry.Value.FullPath, newName);
      RefreshActivePanel();
    });
  }

  /// <summary>
  /// Copy selected.
  /// </summary>
  /// <param name="cut">The cut value.</param>
  public void CopySelected(bool cut)
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null)
      return;

    Clipboard.Set(entry.Value.FullPath, cut);
    Status = $"{(cut ? "Cut" : "Copied")} {entry.Value.Name}";
  }

  /// <summary>
  /// Paste clipboard.
  /// </summary>
  public ConfirmationRequest? PasteClipboard(string? destinationName = null)
  {
    if (!Clipboard.HasValue || Clipboard.SourcePath == null)
      return null;

    try
    {
      var targetName = string.IsNullOrWhiteSpace(destinationName)
          ? _fileSystem.GetFileName(Clipboard.SourcePath)
          : destinationName;
      var destinationPath = _fileSystem.Combine(ActivePanel.CurrentPath, targetName);
      if (PathsEqual(Clipboard.SourcePath, destinationPath))
      {
        if (Clipboard.IsCut)
          Clipboard.Clear();

        Status = "Source and destination are the same path";
        return null;
      }

      if (_fileSystem.FileExists(destinationPath) || _fileSystem.DirectoryExists(destinationPath))
      {
        PendingConfirmation = new ConfirmationRequest(
            ConfirmationKind.Overwrite,
            $"Overwrite {targetName}?",
            () => ExecutePaste(destinationPath, overwrite: true));
        return PendingConfirmation;
      }

      ExecutePaste(destinationPath, overwrite: false);
      return null;
    }
    catch (Exception ex)
    {
      Status = ex.Message;
      return null;
    }
  }

  /// <summary>
  /// Request delete selected.
  /// </summary>
  public ConfirmationRequest? RequestDeleteSelected()
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null)
      return null;

    PendingConfirmation = new ConfirmationRequest(
        ConfirmationKind.Delete,
        $"Delete {entry.Value.Name}?",
        () =>
        {
          Try(() =>
          {
            _fileSystem.Delete(entry.Value.FullPath, recursive: entry.Value.IsDirectory);
            RefreshActivePanel();
          });
        });
    return PendingConfirmation;
  }

  /// <summary>
  /// Confirm pending.
  /// </summary>
  public void ConfirmPending()
  {
    var confirmation = PendingConfirmation;
    PendingConfirmation = null;
    confirmation?.Confirm();
  }

  /// <summary>
  /// Cancel pending.
  /// </summary>
  public void CancelPending()
  {
    PendingConfirmation = null;
    Status = "Cancelled";
  }

  /// <summary>
  /// Build preview content.
  /// </summary>
  /// <param name="maxLines">The maxLines value.</param>
  /// <param name="maxChars">The maxChars value.</param>
  public string BuildPreviewContent(int maxLines, int maxChars)
  {
    var document = BuildPreviewDocument(maxChars);
    if (!document.IsText)
      return document.Message;

    var lines = document.Content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Take(Math.Max(1, maxLines));
    return $"File: {ActivePanel.SelectedEntry?.Name}\n{string.Join('\n', lines)}";
  }

  /// <summary>
  /// Build preview document.
  /// </summary>
  /// <param name="maxChars">The maxChars value.</param>
  public PreviewDocument BuildPreviewDocument(int maxChars)
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry == null)
      return new PreviewDocument(false, string.Empty, string.Empty, 1, 1, "No file selected");

    var previewPath = entry.Value.FullPath;
    if (previewPath == _cachedPreviewPath && _cachedPreview != null && maxChars == _cachedPreviewMaxChars)
      return _cachedPreview.Value;

    PreviewDocument document;
    if (entry.Value.IsDirectory)
    {
      document = new PreviewDocument(
          false,
          string.Empty,
          string.Empty,
          1,
          1,
          $"Directory\n{entry.Value.FullPath}\n{ActivePanel.Entries.Count} entries in current panel");
    }
    else
    {
      var text = _fileSystem.ReadTextPreview(entry.Value.FullPath, maxChars);
      if (text == null)
      {
        document = new PreviewDocument(
            false,
            string.Empty,
            string.Empty,
            1,
            1,
            $"File\n{entry.Value.FullPath}\n{FormatSize(entry.Value.Size)}\nPreview unavailable for binary or unreadable files.");
      }
      else
      {
        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');
        var lineNumberWidth = lines.Length.ToString().Length + 1;
        document = new PreviewDocument(
            true,
            normalized,
            DetectLanguage(entry.Value.FullPath),
            Math.Max(1, lines.Max(line => line.Length) + lineNumberWidth),
            Math.Max(1, lines.Length),
            string.Empty);
      }
    }

    _cachedPreview = document;
    _cachedPreviewPath = previewPath;
    _cachedPreviewMaxChars = maxChars;
    return document;
  }

  /// <summary>
  /// Build selected directory preview entries.
  /// </summary>
  public IReadOnlyList<FileManagerEntry> BuildSelectedDirectoryPreviewEntries()
  {
    var entry = ActivePanel.SelectedEntry;
    if (entry is not { IsDirectory: true })
      return [];

    try
    {
      return _fileSystem.ListEntries(entry.Value.FullPath);
    }
    catch
    {
      return [];
    }
  }

  /// <summary>
  /// Scroll preview.
  /// </summary>
  /// <param name="deltaX">The deltaX value.</param>
  /// <param name="deltaY">The deltaY value.</param>
  /// <param name="viewportWidth">The viewportWidth value.</param>
  /// <param name="viewportHeight">The viewportHeight value.</param>
  public void ScrollPreview(int deltaX, int deltaY, int viewportWidth, int viewportHeight)
  {
    var document = BuildPreviewDocument(maxChars: 64 * 1024);
    var maxX = Math.Max(0, document.ContentWidth - Math.Max(1, viewportWidth));
    var maxY = Math.Max(0, document.ContentHeight - Math.Max(1, viewportHeight));
    PreviewScrollX = Math.Clamp(PreviewScrollX + deltaX, 0, maxX);
    PreviewScrollY = Math.Clamp(PreviewScrollY + deltaY, 0, maxY);
  }

  private void OpenPanelAt(string? path)
  {
    var resolved = ResolvePath(path);
    if (resolved == null || !_fileSystem.DirectoryExists(resolved))
    {
      Status = $"Directory not found: {path}";
      return;
    }

    var panel = new FilePanel(resolved);
    panel.Refresh(_fileSystem);
    Panels.Add(panel);
    ActivePanelIndex = Panels.Count - 1;
    Status = $"Opened {resolved}";
  }

  private void MoveOrSidebar(int deltaY)
  {
    if (Focus == FileManagerFocus.Sidebar)
      MoveSidebarSelection(deltaY);
    else
      MoveSelection(deltaY);
  }

  private void ChangeDirectory(string? path)
  {
    var resolved = ResolvePath(path);
    if (resolved == null || !_fileSystem.DirectoryExists(resolved))
    {
      Status = $"Directory not found: {path}";
      return;
    }

    ActivePanel.NavigateTo(resolved, _fileSystem);
    Status = $"Opened {resolved}";
    ResetPreviewState();
  }

  private string? ResolvePath(string? path)
  {
    if (string.IsNullOrWhiteSpace(path))
      return null;

    return Path.GetFullPath(Path.Combine(ActivePanel.CurrentPath, path));
  }

  private void ExecutePaste(string destinationPath, bool overwrite)
  {
    if (Clipboard.SourcePath == null)
      return;

    Try(() =>
    {
      if (Clipboard.IsCut)
      {
        _fileSystem.Move(Clipboard.SourcePath, destinationPath, overwrite);
        Clipboard.Clear();
      }
      else
      {
        _fileSystem.Copy(Clipboard.SourcePath, destinationPath, overwrite);
      }

      RefreshActivePanel();
    });
  }

  private void Try(Action action)
  {
    try
    {
      action();
    }
    catch (Exception ex)
    {
      Status = ex.Message;
    }
  }

  private void ResetPreviewState()
  {
    PreviewScrollX = 0;
    PreviewScrollY = 0;
    InvalidatePreviewCache();
  }

  private void InvalidatePreviewCache()
  {
    _cachedPreview = null;
    _cachedPreviewPath = null;
    _cachedPreviewMaxChars = 0;
  }

  private static bool PathsEqual(string path1, string path2)
      => FileSystemPathComparison.PathsEqual(path1, path2);

  private static string FormatSize(long size)
  {
    if (size < 1024)
      return $"{size} B";
    if (size < 1024 * 1024)
      return $"{size / 1024d:0.0} KB";

    return $"{size / 1024d / 1024d:0.0} MB";
  }

  private static string DetectLanguage(string path)
      => Path.GetExtension(path).ToLowerInvariant() switch
      {
        ".cs" or ".csx" => "csharp",
        ".js" or ".mjs" or ".cjs" => "javascript",
        ".ts" or ".tsx" => "typescript",
        ".json" => "json",
        ".html" or ".htm" => "html",
        ".css" => "css",
        ".xml" => "xml",
        ".md" or ".markdown" => "markdown",
        ".ps1" => "powershell",
        ".sh" or ".bash" or ".zsh" => "bash",
        ".yml" or ".yaml" => "yaml",
        ".py" => "python",
        ".rs" => "rust",
        ".go" => "go",
        ".java" => "java",
        ".cpp" or ".cc" or ".cxx" or ".hpp" or ".h" => "cpp",
        _ => string.Empty
      };

  private static IReadOnlyList<SidebarEntry> BuildDefaultSidebarEntries(string startPath)
  {
    var entries = new List<SidebarEntry>();
    AddSpecialFolder(entries, "Home", Environment.SpecialFolder.UserProfile);
    AddSpecialFolder(entries, "Downloads", Environment.SpecialFolder.UserProfile, "Downloads");
    AddSpecialFolder(entries, "Documents", Environment.SpecialFolder.MyDocuments);
    AddSpecialFolder(entries, "Pictures", Environment.SpecialFolder.MyPictures);
    AddSpecialFolder(entries, "Music", Environment.SpecialFolder.MyMusic);
    AddSpecialFolder(entries, "Desktop", Environment.SpecialFolder.Desktop);

    entries.Add(new SidebarEntry("TermBlade", startPath, SidebarEntryKind.Pinned));

    try
    {
      foreach (var drive in DriveInfo.GetDrives().Where(drive => drive.IsReady).Take(6))
        entries.Add(new SidebarEntry(drive.Name.TrimEnd(Path.DirectorySeparatorChar), drive.RootDirectory.FullName, SidebarEntryKind.Disk));
    }
    catch (IOException)
    {
      // Drive enumeration can fail for inaccessible removable/network drives; the sidebar remains usable without them.
    }
    catch (UnauthorizedAccessException)
    {
      // Drive enumeration can fail for restricted drives; skip them and keep the default entries.
    }

    return entries;
  }

  private static void AddSpecialFolder(List<SidebarEntry> entries, string label, Environment.SpecialFolder folder, string? child = null)
  {
    var path = Environment.GetFolderPath(folder);
    if (string.IsNullOrWhiteSpace(path))
      return;

    if (child != null)
      path = Path.Combine(path, child);

    if (Directory.Exists(path))
      entries.Add(new SidebarEntry(label, path, SidebarEntryKind.Home));
  }
}
