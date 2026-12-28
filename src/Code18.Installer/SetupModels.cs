using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Code18.Branding;
using Code18.Toolchains;

namespace Code18.Installer;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }

    protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>A toolchain card on the "Languages and tools" page.</summary>
public sealed class ComponentItem : Observable
{
    public ComponentItem(ToolchainDef def, InstalledToolchain? installed)
    {
        Definition = def;
        Installed = installed;
        Logo = Logos.Get(def.Logo);
    }

    public ToolchainDef Definition { get; }
    public InstalledToolchain? Installed { get; }
    public ImageSource? Logo { get; }
    public string Name => Definition.Name;
    public string Languages => string.Join(" · ", Definition.Languages);
    public string Description => Loc.T(Definition.DescriptionKey);
    public bool IsInstalled => Installed is not null;

    /// <summary>
    /// An installed toolchain cannot be selected again, also one installed outside .code 18 (MSVC Build Tools always
    /// come from the Visual Studio Installer): the card shows it as installed, like every other installed toolchain.
    /// </summary>
    public bool CanSelect => Installed is null || UpdateAvailable;

    /// <summary>
    /// .code 18 Build Tools are installed and GitHub Packages has another package for this version of Setup (a newer
    /// version, or the same one published again): the card can be selected to update them.
    /// </summary>
    public bool UpdateAvailable =>
        Definition.Id == BuildTools.Id && Installed is not null && Latest is { } latest && BuildTools.IsNewPackage(latest);

    private static readonly Brush InstalledBrush = Frozen(Color.FromRgb(0x2E, 0x7D, 0x32));
    private static readonly Brush MutedBrush = Frozen(Color.FromRgb(0x6B, 0x7A, 0x8C));
    public Brush VersionBrush => UpdateAvailable ? OrderBrush : IsInstalled ? InstalledBrush : MutedBrush;

    public System.Windows.Visibility NoteVisibility => Note is null ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;

    private static readonly Brush WarningBrush = Frozen(Color.FromRgb(0x8A, 0x6A, 0x1F));
    private static readonly Brush OrderBrush = Frozen(Color.FromRgb(0x1C, 0x6F, 0xB5));

    private static Brush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set { if (Set(ref _isChecked, value)) CheckedChanged?.Invoke(this); }
    }

    public event Action<ComponentItem>? CheckedChanged;

    private ResolvedPackage? _latest;
    public ResolvedPackage? Latest
    {
        get => _latest;
        set
        {
            if (!Set(ref _latest, value)) return;
            Raise(nameof(SizeText));
            Raise(nameof(VersionText));
            Raise(nameof(CanSelect));
            Raise(nameof(UpdateAvailable));
            Raise(nameof(VersionBrush));
        }
    }

    /// <summary>Download size: the real size once the latest package is known, otherwise the catalogue estimate.</summary>
    /// <remarks>Bootstrappers (Visual Studio Installer, rustup) download the real toolchain afterwards: keep the estimate.</remarks>
    public long DownloadBytes =>
        Definition.Kind is not (InstallKind.VisualStudio or InstallKind.Rustup) && Latest?.Size is long s and > 0 ? s : Definition.DownloadBytes;

    public string SizeText => Loc.T("setup.tools.sizes", Loc.Size(DownloadBytes), Loc.Size(Definition.DiskBytes));

    public string VersionText =>
        UpdateAvailable
            ? Latest!.Version == Installed!.Version
                ? Loc.T("setup.tools.newBuild", Installed.Version)
                : Loc.T("setup.tools.update", Installed.Version, Latest.Version)
            : Installed is { } i
            ? Loc.T("setup.tools.installed", i.Version)
            : Latest is { } l && l.Version is not ("stable" or "") ? Loc.T("setup.tools.latest", l.Version) : "";

    /// <summary>
    /// The toolchains this one needs and whether each is on this computer or selected, set by the page whenever a
    /// selection changes. A requirement found on the computer (also one not installed by .code 18) counts as met.
    /// </summary>
    public IReadOnlyList<ComponentItem> Requirements { get; set; } = [];

    public RequirementState Requirement
    {
        get
        {
            if (Requirements.Count == 0) return RequirementState.None;
            if (Requirements.All(r => r.IsInstalled)) return RequirementState.Met;
            if (IsChecked && Requirements.All(r => r.IsInstalled || r.IsChecked)) return RequirementState.InstalledFirst;
            return CanSelect ? RequirementState.SelectToAdd : RequirementState.Missing;
        }
    }

    private string RequirementNames(Func<ComponentItem, bool> which) =>
        string.Join(", ", Requirements.Where(which).Select(r => r.Name));

    public string? Note => Requirement switch
    {
        RequirementState.Met => Loc.T("setup.tools.requires.met", RequirementNames(_ => true)),
        RequirementState.InstalledFirst => Loc.T("setup.tools.requires.first", RequirementNames(r => !r.IsInstalled), Name),
        RequirementState.SelectToAdd => Loc.T("setup.tools.requires", RequirementNames(r => !r.IsInstalled), Name),
        RequirementState.Missing => Loc.T("setup.tools.requires.missing", RequirementNames(r => !r.IsInstalled)),
        _ => null,
    };

    public Brush NoteBrush => Requirement switch
    {
        RequirementState.Met => InstalledBrush,
        RequirementState.InstalledFirst => OrderBrush,
        _ => WarningBrush,
    };

    public void RefreshRequirement()
    {
        Raise(nameof(Note));
        Raise(nameof(NoteBrush));
        Raise(nameof(NoteVisibility));
    }

    public void Refresh()
    {
        Raise(nameof(Description));
        Raise(nameof(SizeText));
        Raise(nameof(VersionText));
        RefreshRequirement();
    }
}

/// <summary>What a toolchain card says about the toolchains it needs.</summary>
public enum RequirementState
{
    /// <summary>Needs nothing else.</summary>
    None,
    /// <summary>Everything it needs is on this computer.</summary>
    Met,
    /// <summary>Selected together with what it needs; that is installed first.</summary>
    InstalledFirst,
    /// <summary>Something it needs is missing; selecting the card selects it too.</summary>
    SelectToAdd,
    /// <summary>Installed, but something it needs has been removed from this computer.</summary>
    Missing,
}

public sealed class ComponentGroup(string titleKey, IReadOnlyList<ComponentItem> items) : Observable
{
    public string TitleKey { get; } = titleKey;
    public string Title => Loc.T(TitleKey);
    public IReadOnlyList<ComponentItem> Items { get; } = items;
    public void Refresh() => Raise(nameof(Title));
}

/// <summary>A row of the language page.</summary>
public sealed class LanguageItem : Observable
{
    public LanguageItem(LanguageInfo info, long bytes)
    {
        Info = info;
        Bytes = bytes;
    }

    public LanguageInfo Info { get; }
    public long Bytes { get; }
    public string NativeName => Info.NativeName;
    public string EnglishName => Info.EnglishName;

    /// <summary>English name, shown only where it differs from the native one.</summary>
    public string SecondaryName => Info.EnglishName == Info.NativeName ? "" : Info.EnglishName;
    public string SizeText => Info.Code == LanguageCatalog.Default ? Loc.T("setup.lang.builtin")
        : LanguageCatalog.IsPartial(Info.Code) ? Loc.T("setup.lang.partial") + "  ·  " + Loc.Size(Bytes)
        : Loc.Size(Bytes);

    private bool _isChecked;
    public bool IsChecked { get => _isChecked; set => Set(ref _isChecked, value); }

    private bool _isMain;
    /// <summary>The display language is always installed, so its pack checkbox is locked.</summary>
    public bool IsMain
    {
        get => _isMain;
        set { if (Set(ref _isMain, value)) Raise(nameof(CanToggle)); }
    }

    public bool CanToggle => !IsMain && Info.Code != LanguageCatalog.Default;

    public void Refresh() => Raise(nameof(SizeText));
}

/// <summary>A row of the download / install page.</summary>
public sealed class DownloadRow(ToolchainDef def) : Observable
{
    public ToolchainDef Definition { get; } = def;
    public string Name => Definition.Name;
    public ImageSource? Logo { get; } = Logos.Get(def.Logo);

    private ToolchainPhase _phase = ToolchainPhase.Waiting;
    public ToolchainPhase Phase
    {
        get => _phase;
        set
        {
            if (!Set(ref _phase, value)) return;
            Raise(nameof(IsActive));
            Raise(nameof(IsDone));
            Raise(nameof(IsFailed));
            Raise(nameof(IsIndeterminate));
        }
    }

    private double _fraction;
    public double Fraction { get => _fraction; set => Set(ref _fraction, value); }

    private string _status = Loc.T("setup.dl.waiting");
    public string Status { get => _status; set => Set(ref _status, value); }

    private string _detail = "";
    public string Detail { get => _detail; set => Set(ref _detail, value); }

    public string? Version { get; set; }

    /// <summary>The version for the status line; a channel name ("stable" for Visual Studio) is not a version.</summary>
    private string ShownVersion => Code18.Toolchains.ToolchainLocator.IsVersion(Version) ? Version! : "";
    public string? Error { get; set; }

    public bool IsActive => Phase is ToolchainPhase.Resolving or ToolchainPhase.Downloading or ToolchainPhase.Verifying or ToolchainPhase.Installing;
    public bool IsDone => Phase == ToolchainPhase.Done;
    public bool IsFailed => Phase is ToolchainPhase.Failed or ToolchainPhase.Skipped;
    public bool IsIndeterminate => Phase is ToolchainPhase.Resolving or ToolchainPhase.Verifying or ToolchainPhase.Installing;

    public void Apply(ToolchainProgress p)
    {
        Phase = p.Phase;
        if (p.Version is not null) Version = p.Version;
        switch (p.Phase)
        {
            case ToolchainPhase.Waiting:
                Status = Loc.T("setup.dl.waiting");
                break;
            case ToolchainPhase.Resolving:
                Status = Loc.T("setup.dl.resolving");
                break;
            case ToolchainPhase.Downloading when p.TotalBytes > 0 && p.Bytes >= p.TotalBytes:
                // Downloads run two at a time; installs one at a time, so a finished download can wait for its turn.
                Fraction = 1;
                Status = Loc.T("setup.dl.queued", Loc.Size(p.TotalBytes));
                Detail = "";
                break;
            case ToolchainPhase.Downloading:
                Fraction = p.Fraction;
                Status = p.TotalBytes > 0
                    ? Loc.T("setup.dl.downloading", Loc.Size(p.Bytes), Loc.Size(p.TotalBytes), Loc.Size((long)p.BytesPerSecond))
                    : Loc.T("setup.dl.downloadingNoTotal", Loc.Size(p.Bytes), Loc.Size((long)p.BytesPerSecond));
                Detail = p.TotalBytes > 0 ? $"{p.Fraction:P0}" : "";
                break;
            case ToolchainPhase.Verifying:
                Fraction = 1;
                Status = Loc.T("setup.dl.verifying");
                Detail = "";
                break;
            case ToolchainPhase.Installing:
                Status = Loc.T("setup.dl.installing", ShownVersion).TrimEnd().Replace(" ...", "...");
                if (!string.IsNullOrWhiteSpace(p.Message)) Detail = p.Message.Length > 70 ? p.Message[..70] + "..." : p.Message;
                break;
            case ToolchainPhase.Done:
                Fraction = 1;
                Status = Loc.T("setup.dl.done", ShownVersion).TrimEnd().Replace(" ...", "...");
                Detail = "";
                break;
            case ToolchainPhase.Failed:
                Error = p.Message;
                Status = Loc.T("setup.dl.failed", p.Message ?? "");
                Detail = "";
                break;
            case ToolchainPhase.Skipped:
                Error = p.Message;
                Status = Loc.T("setup.dl.skipped", p.Message ?? "");
                Detail = "";
                break;
        }
    }
}
