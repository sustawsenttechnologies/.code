using AvalonDock.Themes;

namespace Code18.IDE.Themes;

/// <summary>Docking layout of the Aero Dark window theme (see AeroDarkDock.xaml).</summary>
public sealed class AeroDarkTheme : Theme
{
    public override Uri GetResourceUri() => new("/Code18LTS.IDE;component/Themes/AeroDarkDock.xaml", UriKind.Relative);
}
