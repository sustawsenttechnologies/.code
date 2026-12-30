namespace Code18.Toolchains;

/// <summary>
/// Programs of Windows with their full path. Started by name alone, Windows looks for them next to the running program
/// and in the current folder first, and that can be a downloads folder or a project somebody else made.
/// </summary>
public static class SystemPrograms
{
    public static string Explorer { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
    public static string Cmd { get; } = Path.Combine(Environment.SystemDirectory, "cmd.exe");
    /// <summary>For a cmd command line that waits a few seconds with it. Without quotes: "cmd /c" would drop the first one.</summary>
    public static string Ping { get; } = Path.Combine(Environment.SystemDirectory, "ping.exe");
}
