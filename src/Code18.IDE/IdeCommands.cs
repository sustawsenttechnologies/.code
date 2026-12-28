using System.Windows.Input;
using Code18.Branding;

namespace Code18.IDE;

/// <summary>IDE commands with their Visual Studio-style shortcuts (also forwarded from Monaco when it has focus).</summary>
public static class IdeCommands
{
    private static readonly List<(RoutedUICommand Command, string Key)> Texts = [];

    private static RoutedUICommand Cmd(string key, string name, params InputGesture[] gestures)
    {
        var command = new RoutedUICommand(Loc.T(key), name, typeof(IdeCommands), new InputGestureCollection(gestures));
        Texts.Add((command, key));
        return command;
    }

    /// <summary>Re-reads the command names after the display language changed.</summary>
    public static void Relocalize()
    {
        foreach (var (command, key) in Texts) command.Text = Loc.T(key);
    }

    public static readonly RoutedUICommand NewProject = Cmd("ide.cmd.newProject", nameof(NewProject), new KeyGesture(Key.N, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand NewFile = Cmd("ide.cmd.newFile", nameof(NewFile), new KeyGesture(Key.N, ModifierKeys.Control));
    public static readonly RoutedUICommand OpenFile = Cmd("ide.cmd.openFile", nameof(OpenFile), new KeyGesture(Key.O, ModifierKeys.Control));
    public static readonly RoutedUICommand OpenFolder = Cmd("ide.cmd.openFolder", nameof(OpenFolder), new KeyGesture(Key.O, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand Save = Cmd("ide.cmd.save", nameof(Save), new KeyGesture(Key.S, ModifierKeys.Control));
    public static readonly RoutedUICommand SaveAll = Cmd("ide.cmd.saveAll", nameof(SaveAll), new KeyGesture(Key.S, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand SaveAs = Cmd("ide.cmd.saveAs", nameof(SaveAs));
    public static readonly RoutedUICommand CloseDocument = Cmd("ide.cmd.close", nameof(CloseDocument), new KeyGesture(Key.W, ModifierKeys.Control));
    public static readonly RoutedUICommand LocalHistory = Cmd("ide.cmd.history", nameof(LocalHistory), new KeyGesture(Key.H, ModifierKeys.Control | ModifierKeys.Alt));
    public static readonly RoutedUICommand Exit = Cmd("ide.cmd.exit", nameof(Exit), new KeyGesture(Key.F4, ModifierKeys.Alt));

    public static readonly RoutedUICommand Undo = Cmd("ide.cmd.undo", nameof(Undo), new KeyGesture(Key.Z, ModifierKeys.Control));
    public static readonly RoutedUICommand Redo = Cmd("ide.cmd.redo", nameof(Redo), new KeyGesture(Key.Y, ModifierKeys.Control));
    public static readonly RoutedUICommand Find = Cmd("ide.cmd.find", nameof(Find), new KeyGesture(Key.F, ModifierKeys.Control));
    public static readonly RoutedUICommand Replace = Cmd("ide.cmd.replace", nameof(Replace), new KeyGesture(Key.H, ModifierKeys.Control));
    public static readonly RoutedUICommand FindInFiles = Cmd("ide.menu.findInFiles", nameof(FindInFiles), new KeyGesture(Key.F, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand WordWrap = Cmd("ide.menu.wordWrap", nameof(WordWrap), new KeyGesture(Key.Z, ModifierKeys.Alt));
    public static readonly RoutedUICommand ZoomIn = Cmd("ide.menu.zoomIn", nameof(ZoomIn), new KeyGesture(Key.OemPlus, ModifierKeys.Control), new KeyGesture(Key.Add, ModifierKeys.Control));
    public static readonly RoutedUICommand ZoomOut = Cmd("ide.menu.zoomOut", nameof(ZoomOut), new KeyGesture(Key.OemMinus, ModifierKeys.Control), new KeyGesture(Key.Subtract, ModifierKeys.Control));
    public static readonly RoutedUICommand ZoomReset = Cmd("ide.menu.zoomReset", nameof(ZoomReset), new KeyGesture(Key.D0, ModifierKeys.Control));
    public static readonly RoutedUICommand CommandPalette = Cmd("ide.cmd.palette", nameof(CommandPalette), new KeyGesture(Key.F1));

    public static readonly RoutedUICommand BuildRun = Cmd("ide.cmd.buildRun", nameof(BuildRun), new KeyGesture(Key.F5));
    public static readonly RoutedUICommand Build = Cmd("ide.cmd.build", nameof(Build), new KeyGesture(Key.F6), new KeyGesture(Key.B, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand Stop = Cmd("ide.cmd.stop", nameof(Stop), new KeyGesture(Key.F5, ModifierKeys.Shift));

    public static readonly RoutedUICommand Instructions = Cmd("ide.cmd.instructions", nameof(Instructions), new KeyGesture(Key.F1, ModifierKeys.Control));
    public static readonly RoutedUICommand Terminal = Cmd("ide.pane.terminal", nameof(Terminal), new KeyGesture(Key.Oem3, ModifierKeys.Control));
    public static readonly RoutedUICommand Extensions = Cmd("ide.ext.manage", nameof(Extensions), new KeyGesture(Key.X, ModifierKeys.Control | ModifierKeys.Shift));
    public static readonly RoutedUICommand QuickLaunch = Cmd("ide.cmd.quickLaunch", nameof(QuickLaunch), new KeyGesture(Key.Q, ModifierKeys.Control));
}
