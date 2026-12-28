using TermBlade.FileManager;
using TermBlade.FileManager.Components;

namespace TermBlade.Tests;

public class PromptTests
{
  private static FileManagerState Start() =>
      FileManagerState.Create(Environment.CurrentDirectory, new SystemFileSystemOperations());

  [Fact]
  public void FooterReleasesFocusAndKeepsConfirmationVisible()
  {
    var state = Start();
    state.ToggleFocus(FileManagerFocus.Metadata);
    state.ToggleFooter();
    Assert.False(state.FooterVisible);
    Assert.Equal(FileManagerFocus.File, state.Focus);
    Assert.False(state.CommandBarVisible);
    var request = state.RequestDeleteSelected();
    Assert.NotNull(request);
    Assert.True(state.CommandBarVisible);
    Assert.Equal(request.Message, FileManagerViewSegments.Command(state)[1].Text);
    state.CancelPending();
    state.ToggleFocus(FileManagerFocus.Processes);
    Assert.True(state.FooterVisible);
  }

  [Fact]
  public void BackspaceRemovesOneGrapheme()
  {
    var state = Start();
    state.OpenPrompt(PromptMode.Spf);
    state.AppendPromptText("cd 😀e\u0301");
    state.BackspacePrompt();
    Assert.Equal("cd 😀", state.PromptText);
    state.BackspacePrompt();
    Assert.Equal("cd ", state.PromptText);
  }

  [Fact]
  public async Task SubstitutionUsesTheActiveDirectoryAndAcceptsSpaces()
  {
    var state = Start();
    var path = state.ActivePanel.CurrentPath;
    state.OpenPrompt(PromptMode.Spf, OperatingSystem.IsWindows() ? "open $(cd)" : "open $(dirname \"$(pwd)/a b\")");
    await state.SubmitPromptAsync();
    Assert.Equal(2, state.Panels.Count);
    Assert.Equal(path, state.ActivePanel.CurrentPath);
    Assert.Equal(FileManagerFocus.File, state.Focus);
  }

  [Theory]
  [InlineData("open $(")]
  [InlineData("cd $()")]
  [InlineData("open $(exit 4)")]
  [InlineData("cd $(echo a && echo b)")]
  public async Task InvalidSubstitutionLeavesPanelsUntouched(string command)
  {
    var state = Start();
    var path = state.ActivePanel.CurrentPath;
    state.OpenPrompt(PromptMode.Spf, command);
    await state.SubmitPromptAsync();
    Assert.Single(state.Panels);
    Assert.Equal(path, state.ActivePanel.CurrentPath);
    Assert.NotEqual("Ready", state.Status);
  }

  [Fact]
  public async Task OutputIsNeverExpandedAgain()
  {
    var state = Start();
    state.OpenPrompt(PromptMode.Spf, OperatingSystem.IsWindows() ? "open $(echo ~)" : "open $(echo '~')");
    await state.SubmitPromptAsync();
    Assert.Single(state.Panels);
    Assert.Contains("Directory not found", state.Status);
  }

  [Fact]
  public async Task ShellReportsExitCodeAndHandlesCancellation()
  {
    var state = Start();
    state.OpenPrompt(PromptMode.Shell, "echo quiet && exit 7");
    await state.SubmitPromptAsync();
    Assert.Equal("Exit code: 7", state.Status);
    Assert.Equal(state.Status, Assert.Single(FileManagerViewSegments.Command(state)).Text);
    state.OpenPrompt(PromptMode.Shell, "exit 5");
    await state.SubmitPromptAsync(new CancellationToken(canceled: true));
    Assert.Equal("Command cancelled", state.Status);
  }
}
