namespace Vision;

public partial class App : System.Windows.Application;

/// <summary>XAML: Text="{v:T key}" (vision.* in the .code 18 language packs).</summary>
public sealed class TExtension(string key) : System.Windows.Markup.MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => Shared.Packs.T("vision." + key);
}
