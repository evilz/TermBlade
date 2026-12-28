using System.Text;

namespace TermBlade.Core.Ansi
{
  /// <summary>ANSI escape sequence constants and TextWriter helpers.</summary>
  public static class AnsiCodes
  {
    // ── cursor / screen control ───────────────────────────────────────────────
    /// <summary>Restore default colors and text attributes.</summary>
    public const string Reset = "\x1b[0m";
    /// <summary>Erase the screen without moving the cursor.</summary>
    public const string Clear = "\x1b[2J";
    /// <summary>Move to column one of the first row.</summary>
    public const string Home = "\x1b[H";
    /// <summary>Move home and erase the screen.</summary>
    public const string ClearAndHome = "\x1b[H\x1b[2J";
    /// <summary>Erase from the cursor through the end of its row.</summary>
    public const string EraseToEndOfLine = "\x1b[K";
    /// <summary>Hide the terminal cursor until it is shown again.</summary>
    public const string HideCursor = "\x1b[?25l";
    /// <summary>Make the terminal cursor visible.</summary>
    public const string ShowCursor = "\x1b[?25h";
    /// <summary>Restore the terminal cursor shape.</summary>
    public const string DefaultCursorStyle = "\x1b[0 q";
    /// <summary>Save the cursor and enter the alternate screen.</summary>
    public const string SwitchToAlternate = "\x1b[?1049h";
    /// <summary>Return to the main screen and restore the cursor.</summary>
    public const string SwitchToMain = "\x1b[?1049l";
    /// <summary>Save the cursor position for a later restore.</summary>
    public const string SaveCursor = "\x1b[s";
    /// <summary>Move to the previously saved cursor position.</summary>
    public const string RestoreCursor = "\x1b[u";
    /// <summary>Restore the terminal cursor color.</summary>
    public const string ResetCursorColor = "\x1b]112\x07";
    /// <summary>Restore the terminal background color.</summary>
    public const string ResetTerminalBg = "\x1b]111\x07";

    // ── text attributes ───────────────────────────────────────────────────────
    /// <summary>Enable bold or increased text intensity.</summary>
    public const string Bold = "\x1b[1m";
    /// <summary>Request reduced intensity for subsequent text.</summary>
    public const string Dim = "\x1b[2m";
    /// <summary>Enable italics on supporting terminals.</summary>
    public const string Italic = "\x1b[3m";
    /// <summary>Underline the following text.</summary>
    public const string Underline = "\x1b[4m";
    /// <summary>Request blinking on supporting terminals.</summary>
    public const string Blink = "\x1b[5m";
    /// <summary>Exchange the foreground and background colors.</summary>
    public const string Inverse = "\x1b[7m";
    /// <summary>Conceal subsequent text without removing its cells.</summary>
    public const string Hidden = "\x1b[8m";
    /// <summary>Draw a line through subsequent text.</summary>
    public const string Strikethrough = "\x1b[9m";

    // ── cursor styles ─────────────────────────────────────────────────────────
    /// <summary>Select a steady block cursor.</summary>
    public const string CursorBlock = "\x1b[2 q";
    /// <summary>Select a blinking block cursor.</summary>
    public const string CursorBlockBlink = "\x1b[1 q";
    /// <summary>Select a steady vertical bar cursor.</summary>
    public const string CursorLine = "\x1b[6 q";
    /// <summary>Select a blinking vertical bar cursor.</summary>
    public const string CursorLineBlink = "\x1b[5 q";
    /// <summary>Select a steady underline cursor.</summary>
    public const string CursorUnderline = "\x1b[4 q";
    /// <summary>Select a blinking underline cursor.</summary>
    public const string CursorUnderlineBlink = "\x1b[3 q";

    // ── positioning ───────────────────────────────────────────────────────────
    /// <summary>Move cursor to 1-based column, row.</summary>
    public static string MoveTo(int col, int row) => $"\x1b[{row};{col}H";

    // ── color sequences ───────────────────────────────────────────────────────
    /// <summary>
    /// Returns the ANSI sequence for a 24-bit foreground color.
    /// </summary>
    /// <param name="r">Red channel component.</param>
    /// <param name="g">Green channel component.</param>
    /// <param name="b">Blue channel component.</param>
    public static string FgColor(byte r, byte g, byte b) => $"\x1b[38;2;{r};{g};{b}m";
    /// <summary>
    /// Selects a foreground entry from the terminal palette.
    /// </summary>
    /// <param name="index">Palette slot from 0 to 255.</param>
    public static string FgIndexed(byte index) => $"\x1b[38;5;{index}m";
    /// <summary>Restore the default foreground without changing the background.</summary>
    public const string FgDefault = "\x1b[39m";
    /// <summary>
    /// Returns the ANSI sequence for a 24-bit background color.
    /// </summary>
    /// <param name="r">Red channel component.</param>
    /// <param name="g">Green channel component.</param>
    /// <param name="b">Blue channel component.</param>
    public static string BgColor(byte r, byte g, byte b) => $"\x1b[48;2;{r};{g};{b}m";
    /// <summary>
    /// Selects a background entry from the terminal palette.
    /// </summary>
    /// <param name="index">Palette slot from 0 to 255.</param>
    public static string BgIndexed(byte index) => $"\x1b[48;5;{index}m";
    /// <summary>Restore the default background without changing the foreground.</summary>
    public const string BgDefault = "\x1b[49m";
    /// <summary>
    /// Returns the OSC sequence for the cursor color.
    /// </summary>
    /// <param name="r">Red channel component.</param>
    /// <param name="g">Green channel component.</param>
    /// <param name="b">Blue channel component.</param>
    public static string CursorColor(byte r, byte g, byte b) => $"\x1b]12;#{r:x2}{g:x2}{b:x2}\x07";
    /// <summary>
    /// Returns the OSC sequence that changes the terminal background.
    /// </summary>
    /// <param name="r">Red channel component.</param>
    /// <param name="g">Green channel component.</param>
    /// <param name="b">Blue channel component.</param>
    public static string SetTerminalBg(byte r, byte g, byte b) => $"\x1b]11;rgb:{r:x2}/{g:x2}/{b:x2}\x07";
    /// <summary>
    /// Returns an OSC request for a pointer shape supported by the terminal.
    /// </summary>
    /// <param name="shape">Pointer shape name understood by the terminal.</param>
    public static string SetMousePointer(string shape) => $"\x1b]22;{shape}\x07";

    // ── writer helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Writes the foreground sequence for the color's RGB, palette or default intent.
    /// </summary>
    /// <param name="w">Writer receiving the escape sequence.</param>
    /// <param name="color">Color to apply to the output.</param>
    public static void WriteFgColor(TextWriter w, Rgba color)
    {
      switch (color.Intent)
      {
        case ColorIntent.Indexed: w.Write(FgIndexed(color.Slot)); break;
        case ColorIntent.Default: w.Write(FgDefault); break;
        default: w.Write(FgColor(color.RedByte, color.GreenByte, color.BlueByte)); break;
      }
    }

    /// <summary>Appends a foreground color sequence without allocating a <see cref="TextWriter"/>.</summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="color">The color to append.</param>
    public static void AppendFgColor(StringBuilder builder, Rgba color)
    {
      switch (color.Intent)
      {
        case ColorIntent.Indexed:
          builder.Append("\x1b[38;5;").Append(color.Slot).Append('m');
          break;
        case ColorIntent.Default:
          builder.Append(FgDefault);
          break;
        default:
          builder.Append("\x1b[38;2;").Append(color.RedByte).Append(';')
            .Append(color.GreenByte).Append(';').Append(color.BlueByte).Append('m');
          break;
      }
    }

    /// <summary>
    /// Writes the background sequence for the color's RGB, palette or default intent.
    /// </summary>
    /// <param name="w">Writer receiving the escape sequence.</param>
    /// <param name="color">Color to apply to the output.</param>
    public static void WriteBgColor(TextWriter w, Rgba color)
    {
      switch (color.Intent)
      {
        case ColorIntent.Indexed: w.Write(BgIndexed(color.Slot)); break;
        case ColorIntent.Default: w.Write(BgDefault); break;
        default: w.Write(BgColor(color.RedByte, color.GreenByte, color.BlueByte)); break;
      }
    }

    /// <summary>Appends a background color sequence without allocating a <see cref="TextWriter"/>.</summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="color">The color to append.</param>
    public static void AppendBgColor(StringBuilder builder, Rgba color)
    {
      switch (color.Intent)
      {
        case ColorIntent.Indexed:
          builder.Append("\x1b[48;5;").Append(color.Slot).Append('m');
          break;
        case ColorIntent.Default:
          builder.Append(BgDefault);
          break;
        default:
          builder.Append("\x1b[48;2;").Append(color.RedByte).Append(';')
            .Append(color.GreenByte).Append(';').Append(color.BlueByte).Append('m');
          break;
      }
    }

    /// <summary>
    /// Writes ANSI style sequences for the requested flags.
    /// </summary>
    /// <param name="w">Writer receiving the escape sequence.</param>
    /// <param name="attrs">Style flags to apply to the text.</param>
    public static void WriteAttributes(TextWriter w, TextAttributes attrs)
    {
      if (attrs == TextAttributes.None) return;
      if ((attrs & TextAttributes.Bold) != 0) w.Write(Bold);
      if ((attrs & TextAttributes.Dim) != 0) w.Write(Dim);
      if ((attrs & TextAttributes.Italic) != 0) w.Write(Italic);
      if ((attrs & TextAttributes.Underline) != 0) w.Write(Underline);
      if ((attrs & TextAttributes.Blink) != 0) w.Write(Blink);
      if ((attrs & TextAttributes.Inverse) != 0) w.Write(Inverse);
      if ((attrs & TextAttributes.Hidden) != 0) w.Write(Hidden);
      if ((attrs & TextAttributes.Strikethrough) != 0) w.Write(Strikethrough);
    }

    /// <summary>Appends text attribute sequences without allocating a <see cref="TextWriter"/>.</summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="attrs">The attributes to append.</param>
    public static void AppendAttributes(StringBuilder builder, TextAttributes attrs)
    {
      if (attrs == TextAttributes.None) return;
      if ((attrs & TextAttributes.Bold) != 0) builder.Append(Bold);
      if ((attrs & TextAttributes.Dim) != 0) builder.Append(Dim);
      if ((attrs & TextAttributes.Italic) != 0) builder.Append(Italic);
      if ((attrs & TextAttributes.Underline) != 0) builder.Append(Underline);
      if ((attrs & TextAttributes.Blink) != 0) builder.Append(Blink);
      if ((attrs & TextAttributes.Inverse) != 0) builder.Append(Inverse);
      if ((attrs & TextAttributes.Hidden) != 0) builder.Append(Hidden);
      if ((attrs & TextAttributes.Strikethrough) != 0) builder.Append(Strikethrough);
    }

    /// <summary>Appends a cursor position sequence to a reusable builder.</summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="col">The one-based column.</param>
    /// <param name="row">The one-based row.</param>
    public static void AppendMoveTo(StringBuilder builder, int col, int row)
      => builder.Append("\x1b[").Append(row).Append(';').Append(col).Append('H');
  }
}
