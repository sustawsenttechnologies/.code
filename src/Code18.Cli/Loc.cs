namespace Code18.Branding;

/// <summary>
/// The editor's project templates (linked from Code18.IDE) ask for translated messages; on the command line they are
/// shown in English.
/// </summary>
internal static class Loc
{
    private static readonly Dictionary<string, string> English = new()
    {
        ["ide.newProject.notEmpty"] = "The folder {0} already exists and is not empty.",
    };

    public static string T(string key, params object[] args) =>
        English.TryGetValue(key, out var text) ? string.Format(text, args) : key;
}
