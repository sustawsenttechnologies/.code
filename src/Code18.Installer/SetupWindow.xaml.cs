using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Code18.Branding;
using Code18.Installer.Engine;
using Code18.Toolchains;
using Microsoft.Win32;

namespace Code18.Installer;

/// <summary>
/// Borderless setup window. Fresh install: product (always English) → display language and language packs →
/// program installation → languages and tools → downloads → finish. /modify starts at languages and tools.
/// </summary>
public partial class SetupWindow : Window
{
    private enum Page { Choose, Language, Progress, Components, Downloads, Update, Fix, Result, Legal }
    private enum ResultKind { Installed, Modified, Uninstalled, Failed, ConfirmUninstall, MissingPayload, NotInstalled, UpToDate, Repaired }
    private enum Step { Product, Language, Install, Tools, Repair, Finish }

    private readonly InstallOptions _options;
    private readonly DispatcherTimer _ticker;
    private Payload? _payload;
    private bool _folderCustomized;
    private bool _busy;
    private bool _chooseShown;
    private ResultKind _result;
    private InstalledProduct? _installed;
    private InstallMode _mode = InstallMode.Full;
    private Page _page = Page.Choose;
    private Page _pageBeforeLegal;
    private Step[] _steps = [Step.Product, Step.Language, Step.Install, Step.Tools, Step.Finish];
    private Step _step = Step.Product;

    // program installation progress
    private double _target, _shown;
    private readonly Queue<(string Status, double Fraction)> _statusQueue = new();
    private string _status = "";
    private DateTime _statusSince;
    private int _rotation;
    private string _detail = "";
    private bool _workDone;
    private Exception? _workError;
    private Action? _onPresented;

    // language page
    private List<LanguageItem> _languages = [];
    private LanguageItem? _main;
    private bool _languageFromModify;

    // languages and tools
    private List<ComponentItem> _components = [];
    private List<ComponentGroup> _groups = [];
    private HttpClient? _http;
    private CancellationTokenSource? _downloadCts;
    private readonly ObservableCollection<DownloadRow> _rows = [];
    private IReadOnlyList<ToolchainResult> _toolResults = [];

    public SetupWindow(InstallOptions options)
    {
        InitializeComponent();
        _options = options;
        _ticker = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Render, (_, _) => Tick(), Dispatcher);

        LogoImage.Source = IconFactory.CreateImage(Code18Icon.Setup, 256);
        SmallLogo.Source = IconFactory.CreateImage(Code18Icon.Setup, 64);
        Icon = IconFactory.CreateImage(Code18Icon.Setup, 32);
        FullIcon.Source = IconFactory.CreateImage(Code18Icon.Ide, 64);
        DownloadList.ItemsSource = _rows;

        Hero.SizeChanged += (_, e) =>
            Hero.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height + 20), 9, 9);
        Loaded += OnLoaded;
        Closing += (_, e) => e.Cancel = _busy;
        Loc.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    // ================================================================== start-up

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ((Storyboard)Resources["Aurora"]).Begin(this, true);
        FadeIn(this, 260);

        if (_options.Uninstall)
        {
            HeroSubtitle.Text = Loc.T("setup.hero.uninstall");
            if (_options.Passive) StartUninstall();
            else ShowResult(ResultKind.ConfirmUninstall);
            return;
        }

        if (_options.Repair)
        {
            if (InstallerEngine.FindInstalled() is { } broken) ShowFixPage(broken);
            else ShowResult(ResultKind.NotInstalled);
            return;
        }

        if (_options.Update)
        {
            if (InstallerEngine.FindInstalled() is { } current) StartUpdate(current);
            else ShowResult(ResultKind.NotInstalled);
            return;
        }

        if (_options.Modify)
        {
            _installed = InstallerEngine.FindInstalled();
            if (_installed is null)
            {
                ShowResult(ResultKind.NotInstalled);
                return;
            }
            _mode = _installed.Mode;
            ToolchainPaths.SetRoot(Path.Combine(_installed.Directory, "Toolchains"));
            _steps = [Step.Tools, Step.Finish];
            SetStep(Step.Tools, compact: true, animate: false);
            ComponentsLanguages.Visibility = Visibility.Visible;
            ComponentsUpdate.Visibility = Visibility.Visible;
            if (_options.LanguagePage)
            {
                // Opened from the IDE's Display language menu: only the language page, then finish.
                ShowLanguagePage(fromModify: true);
                return;
            }
            ShowComponents();
            return;
        }

        _payload = Payload.TryOpen();
        if (_payload is null)
        {
            ShowResult(ResultKind.MissingPayload);
            return;
        }

        if (_options.Passive)
        {
            _mode = _options.EffectiveMode;
            StartInstall();
            return;
        }
        if (_options.Mode is { } preset)
        {
            // /ide or /redist: the product is decided, so setup starts with the language.
            _mode = preset;
            _steps = [Step.Language, Step.Install, Step.Tools, Step.Finish];
            PrepareChoosePage();
            ShowLanguagePage();
            return;
        }
        PrepareChoosePage();
        ShowPage(Page.Choose);
    }

    /// <summary>Recomputes every text that is set from code (XAML texts follow the language by binding).</summary>
    private void RefreshTexts()
    {
        VersionText.Text = Loc.T("setup.version", InstallerEngine.Version);
        if (_payload is not null && _chooseShown)
        {
            FullSize.Text = Loc.T("setup.required", Loc.Size(_payload.Select(ide: true).Sum(f => f.Length)));
        }
        foreach (var l in _languages) l.Refresh();
        UpdatePacksSummary();
        UpdateSuggestion();
        LanguageNext.Content = _languageFromModify ? Loc.T("setup.apply") : Loc.T("setup.install");
        foreach (var c in _components) c.Refresh();
        foreach (var g in _groups) g.Refresh();
        bool redist = _mode == InstallMode.Redistributable;
        ComponentsTitle.Text = Loc.T(redist ? "setup.runtimes.title" : "setup.tools.title");
        ComponentsSubtitle.Text = Loc.T(redist ? "setup.runtimes.subtitle" : "setup.tools.subtitle");
        DownloadsTitle.Text = Loc.T(redist ? "setup.dl.title.runtimes" : "setup.dl.title");
        UpdateComponentsSummary();
        UpdateDownloadsSummary();
        RenderSteps();
    }

    // ================================================================== step indicator and hero

    private void SetStep(Step step, bool compact, bool animate = true)
    {
        _step = step;
        RenderSteps();
        if (compact) CompactHero(animate);
    }

    private void RenderSteps()
    {
        StepsPanel.Children.Clear();
        for (int i = 0; i < _steps.Length; i++)
        {
            var s = _steps[i];
            int current = Array.IndexOf(_steps, _step);
            string key = s switch
            {
                Step.Product => "setup.step.product",
                Step.Language => "setup.step.language",
                Step.Install => "setup.step.install",
                Step.Tools => _mode == InstallMode.Redistributable ? "setup.step.runtimes" : "setup.step.tools",
                Step.Repair => "setup.step.repair",
                _ => "setup.step.finish",
            };
            if (i > 0)
                StepsPanel.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M0,0 L4,4 L0,8"),
                    Stroke = new SolidColorBrush(Color.FromArgb(0x70, 0xFF, 0xFF, 0xFF)),
                    StrokeThickness = 1.2,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 1, 10, 0),
                });
            StepsPanel.Children.Add(new TextBlock
            {
                Text = Loc.T(key),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = i == current ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = new SolidColorBrush(i == current ? Colors.White
                    : i < current ? Color.FromArgb(0xC0, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x70, 0xFF, 0xFF, 0xFF)),
            });
        }
    }

    private bool _heroCompact;

    private void CompactHero(bool animate)
    {
        if (_heroCompact) return;
        _heroCompact = true;
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var ms = TimeSpan.FromMilliseconds(animate ? 380 : 0);
        Hero.BeginAnimation(HeightProperty, new DoubleAnimation(Hero.ActualHeight > 0 ? Hero.ActualHeight : 178, 62, ms) { EasingFunction = ease });
        var fadeOut = new DoubleAnimation(0, TimeSpan.FromMilliseconds(animate ? 160 : 0));
        fadeOut.Completed += (_, _) => HeroLarge.Visibility = Visibility.Collapsed;
        HeroLarge.BeginAnimation(OpacityProperty, fadeOut);
        HeroCompact.Visibility = Visibility.Visible;
        HeroCompact.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(animate ? 320 : 0)) { BeginTime = TimeSpan.FromMilliseconds(animate ? 140 : 0) });
    }

    // ================================================================== 1. product (always English)

    private void PrepareChoosePage()
    {
        _chooseShown = true;

        AllUsersBox.IsChecked = _options.AllUsers;
        DesktopBox.IsChecked = _options.DesktopShortcut;
        if (_options.Directory is not null) _folderCustomized = true;
        if (InstallerEngine.FindInstalled() is { } existing)
        {
            ExistingText.Text = Loc.T("setup.existing", existing.Version, Loc.T(existing.Mode == InstallMode.Full ? "setup.mode.full" : "setup.mode.redist"));
            ExistingText.Visibility = Visibility.Visible;
            if (!_folderCustomized)
            {
                _options.Directory = existing.Directory;
                _options.AllUsers = existing.AllUsers;
                AllUsersBox.IsChecked = existing.AllUsers;
                _folderCustomized = true;
            }
            InstallButton.Content = Loc.T("setup.update");
            FixInstallButton.Visibility = Visibility.Visible;
        }
        FolderText.Text = _options.InstallDirectory;
        RefreshTexts();
    }

    /// <summary>.code 18 is installed: opens the Repair page (in an elevated copy when it is installed for all users).</summary>
    private void FixInstall_Click(object sender, RoutedEventArgs e)
    {
        if (InstallerEngine.FindInstalled() is not { } existing) return;
        if (existing.AllUsers && !InstallOptions.IsAdministrator())
        {
            _options.Repair = true;
            _options.AllUsers = true;
            Hide();
            int? code = App.RelaunchElevated(_options);
            if (code is null)
            {
                _options.Repair = false;
                Show();
                return; // UAC declined: stay on this page
            }
            Application.Current.Shutdown(code.Value);
            return;
        }
        ShowFixPage(existing);
    }

    private void AllUsers_Changed(object sender, RoutedEventArgs e)
    {
        _options.AllUsers = AllUsersBox.IsChecked == true;
        if (!_folderCustomized) _options.Directory = null;
        FolderText.Text = _options.InstallDirectory;
    }

    private void ChangeFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = Loc.T("setup.folder.dialog"), InitialDirectory = Path.GetDirectoryName(_options.InstallDirectory) };
        if (dlg.ShowDialog(this) != true) return;
        string folder = dlg.FolderName;
        // Installing straight into an existing non-empty folder would mix files: use a "code18-lts" subfolder.
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any() &&
            !File.Exists(Path.Combine(folder, InstallerEngine.IdeExe)))
            folder = Path.Combine(folder, Edition.Id);
        _options.Directory = folder;
        _folderCustomized = true;
        FolderText.Text = folder;
    }

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        _mode = InstallMode.Full;
        _options.DesktopShortcut = DesktopBox.IsChecked == true;
        _options.AllUsers = AllUsersBox.IsChecked == true;

        // .code 18 is installed and this Setup is not newer: Update looks for its updates online.
        if (InstallerEngine.FindInstalled() is { } existing && UpdateFeed.Parse(InstallerEngine.Version) <= UpdateFeed.Parse(existing.Version))
        {
            StartUpdate(existing);
            return;
        }

        if (_options.AllUsers && !InstallOptions.IsAdministrator())
        {
            // Hand over to an elevated copy (it continues with the language page), then close.
            _options.Mode = _mode;
            _options.Directory ??= _options.InstallDirectory;
            Hide();
            int? code = App.RelaunchElevated(_options);
            if (code is null)
            {
                Show();
                return; // UAC declined: stay on this page
            }
            Application.Current.Shutdown(code.Value);
            return;
        }
        ShowLanguagePage();
    }

    private InstalledProduct? _updateTarget;
    private UpdateRelease? _release;
    private UpdateOffer? _offer;

    /// <summary>
    /// Asks GitHub for updates of the installed version of LTS; shows what is new, or that it is up to date. A newer
    /// version of LTS is shown below that as a choice of its own and is never installed as an update.
    /// </summary>
    private void StartUpdate(InstalledProduct existing)
    {
        Loc.ApplySavedOrSystem();
        _updateTarget = existing;
        _release = null;
        _offer = null;
        bool buildToolsUpdate = false;
        HeroSubtitle.Text = Loc.T("setup.upd.hero");
        SubStatusText.Text = Loc.T("setup.upd.subtitle", existing.Version);
        var progress = Reporter();
        RunWork(() =>
        {
            using var http = UpdateFeed.CreateClient();
            progress.Report(new(0.3, Loc.T("setup.upd.searching"), Loc.T("setup.upd.source", UpdateFeed.Source)));
            _offer = UpdateFeed.FindUpdatesAsync(http, existing.Version, CancellationToken.None).GetAwaiter().GetResult();
            _release = _offer.Update;
            // .code 18 itself is up to date: installed Build Tools may still have a newer package (published again).
            buildToolsUpdate = false;
            if (_release is null) RetiredPackages.RemoveEverywhere();
            if (_release is null && BuildTools.InstalledVersion is not null)
            {
                buildToolsUpdate = BuildToolsRefresh.Needed;
                try
                {
                    var package = BuildTools.ResolveAsync(new ResolveContext(http, CancellationToken.None)).GetAwaiter().GetResult();
                    buildToolsUpdate |= BuildTools.IsNewPackage(package);
                }
                catch (Exception ex) when (ex is ToolchainException or HttpRequestException or TaskCanceledException) { }
            }
        }, () =>
        {
            if (_release is null && buildToolsUpdate)
            {
                ToolchainPaths.SetRoot(Path.Combine(existing.Directory, "Toolchains"));
                StartDownloads([BuildTools.Id]);
                return;
            }
            if (_release is null) { ShowResult(ResultKind.UpToDate); return; }
            ShowRelease(_release);
            ShowPage(Page.Update);
        });
    }

    /// <summary>Fills the update page: an update of the installed version of LTS, or a newer version of LTS to move to.</summary>
    private void ShowRelease(UpdateRelease r)
    {
        if (_updateTarget is not { } existing) return;
        _release = r;
        var installed = UpdateFeed.Parse(existing.Version);
        bool next = Edition.LineOf(r.Version) != Edition.LineOf(installed);
        string v = Edition.Text(r.Version), line = Edition.LineText(r.Version), installedLine = Edition.LineText(installed);
        UpdTitle.Text = next ? Loc.T("setup.upd.next.title", line) : Loc.T("setup.upd.available.title");
        UpdSubtitle.Text = next ? OwnUpdatesText(installed) : Loc.T("setup.upd.available.subtitle", v);
        UpdOld.Text = existing.Version;
        UpdNew.Text = v;
        FillUntil(UpdOldUntil, installed, next);
        FillUntil(UpdNewUntil, r.Version, next);
        UpdMeta.Text = (r.Published is { } p ? Loc.T("setup.upd.published", Loc.LongDate(p.LocalDateTime)) + Environment.NewLine : "")
                       + Loc.T("setup.upd.size", Loc.Size(r.Size));
        UpdNotes.Text = r.Notes.Length > 0 ? r.Notes : Loc.T("setup.upd.noNotes");
        UpdSource.Text = Loc.T("setup.upd.source", UpdateFeed.Source);
        UpdBefore.Visibility = next ? Visibility.Visible : Visibility.Collapsed;
        UpdBeforeText.Text = Loc.T("setup.upd.next.before", installedLine);
        UpdNowButton.Content = next ? Loc.T("setup.upd.next.install", line) : Loc.T("setup.upd.now");
        UpdNowButton.IsDefault = !next;   // Enter installs an update, but never moves to another version of LTS
        UpdLaterButton.Content = next ? Loc.T("setup.upd.next.stay", installedLine) : Loc.T("setup.upd.later");
        FillNext(UpdNext, UpdNextTitle, UpdNextText, !next);
    }

    private void FillUntil(System.Windows.Controls.TextBlock text, Version version, bool show)
    {
        var until = show ? Edition.SupportedUntil(version, _offer?.SupportDates) : null;
        text.Visibility = until is null ? Visibility.Collapsed : Visibility.Visible;
        if (until is { } day) text.Text = Edition.HasEnded(day) ? Loc.T("set.lts.ended", Loc.LongDate(day)) : Loc.T("setup.upd.until", Loc.LongDate(day));
    }

    /// <summary>The newer version of LTS as a choice of its own: until when it is supported, and that nobody has to move to it.</summary>
    private void FillNext(FrameworkElement row, System.Windows.Controls.TextBlock title, System.Windows.Controls.TextBlock text, bool show)
    {
        var next = show ? _offer?.NewVersion : null;
        row.Visibility = next is null ? Visibility.Collapsed : Visibility.Visible;
        if (next is null || _updateTarget is not { } existing) return;
        title.Text = Loc.T("setup.upd.next.title", Edition.LineText(next.Version));
        string until = Edition.SupportedUntil(next.Version, _offer!.SupportDates) is { } day ? Loc.T("setup.upd.until", Loc.LongDate(day)) + Environment.NewLine : "";
        var installed = UpdateFeed.Parse(existing.Version);
        // The result page already says that the support of the installed version has ended.
        bool told = row == ResultNext && Edition.SupportedUntil(installed, _offer.SupportDates) is { } last && Edition.HasEnded(last);
        text.Text = (until + (told ? "" : OwnUpdatesText(installed))).Trim();
    }

    /// <summary>What the installed version of LTS gets without moving to the newer one.</summary>
    private string OwnUpdatesText(Version installed)
    {
        string line = Edition.LineText(installed);
        return Edition.SupportedUntil(installed, _offer?.SupportDates) switch
        {
            { } day when Edition.HasEnded(day) => Loc.T("setup.upd.ended.text", line, Loc.LongDate(day)),
            { } day => Loc.T("setup.upd.next.optional", line, Loc.LongDate(day)),
            null => "",
        };
    }

    private void ShowNext_Click(object sender, RoutedEventArgs e)
    {
        if (_offer?.NewVersion is not { } next) return;
        ShowRelease(next);
        ShowPage(Page.Update);
    }

    /// <summary>"Later" closes Setup; "Stay on LTS 18.1.23" goes back to the updates of the installed version.</summary>
    private void UpdateLater_Click(object sender, RoutedEventArgs e)
    {
        if (_release is null || _release != _offer?.NewVersion) { Close(); return; }
        if (_offer.Update is { } update) { ShowRelease(update); return; }
        _release = null;
        ShowResult(ResultKind.UpToDate);
    }

    /// <summary>Downloads the newer Setup (size and SHA-256 checked); it replaces this window and installs in place.</summary>
    private void UpdateNow_Click(object sender, RoutedEventArgs e)
    {
        if (_release is not { } release || _updateTarget is not { } existing) return;
        string v = Edition.Text(release.Version);
        string? setup = null;
        var download = new DownloadedSetup();
        var progress = Reporter();
        RunWork(() =>
        {
            using var http = UpdateFeed.CreateClient();
            progress.Report(new(0.02, Loc.T("setup.upd.downloading", v), Loc.Size(release.Size)));
            setup = UpdateFeed.DownloadAsync(http, release, download,
                (done, total) => progress.Report(new(0.02 + 0.94 * done / total, Loc.T("setup.upd.downloading", v), $"{Loc.Size(done)} / {Loc.Size(total)}")),
                CancellationToken.None).GetAwaiter().GetResult();
            progress.Report(new(1.0, Loc.T("setup.upd.starting", v), Path.GetFileName(setup)));
        }, () =>
        {
            using var checkedFile = download;   // let go only when the new Setup runs
            var psi = new ProcessStartInfo(setup!) { UseShellExecute = true, WorkingDirectory = Environment.SystemDirectory };
            foreach (string a in new[] { "/ide", "/passive", "/lang=" + Loc.Language, "/dir", existing.Directory }) psi.ArgumentList.Add(a);
            if (existing.AllUsers) psi.ArgumentList.Add("/allusers");
            if (!InstallerEngine.HasDesktopShortcut()) psi.ArgumentList.Add("/nodesktop");
            try
            {
                Process.Start(psi)?.Dispose();
                Application.Current.Shutdown();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                _workError = ex;
                ShowResult(ResultKind.Failed);
            }
        });
    }

    // ================================================================== repair

    private RepairReport? _repairReport;

    /// <summary>Product, installed version, update state and size; the Repair button checks every file.</summary>
    private void ShowFixPage(InstalledProduct product)
    {
        Loc.ApplySavedOrSystem();
        _options.Repair = true;
        _installed = product;
        _steps = [Step.Repair, Step.Finish];
        SetStep(Step.Repair, compact: true, animate: false);
        FixVersionIcon.Source = IconFactory.CreateImage(Code18Icon.Setup, 16);
        FixProductIcon.Source = IconFactory.CreateImage(product.Mode == InstallMode.Full ? Code18Icon.Ide : Code18Icon.Runtime, 16);
        FixSource.Text = Loc.T("setup.upd.source", UpdateFeed.Source);
        FixVersion.Text = $"{product.Version}  ·  {Loc.T(product.Mode == InstallMode.Full ? "setup.mode.full" : "setup.mode.redist")}";
        FixFolder.Text = product.Directory;
        FixFolder.ToolTip = product.Directory;

        var parts = Repair.Breakdown(product.Directory);
        long total = Math.Max(1, parts.Sum(p => p.Bytes));
        FixTotal.Text = Loc.Size(parts.Sum(p => p.Bytes));
        FixBar.Children.Clear();
        FixBar.ColumnDefinitions.Clear();
        FixLegend.Children.Clear();
        foreach (var (part, bytes) in parts)
        {
            var color = part switch
            {
                "IDE" => Color.FromRgb(0x1C, 0x6F, 0xB5),
                "Toolchains" => Color.FromRgb(0x2B, 0xA3, 0x9A),
                "Setup" => Color.FromRgb(0x7A, 0x5C, 0xC0),
                "Languages" => Color.FromRgb(0xE0, 0x9A, 0x2B),
                "Icons" => Color.FromRgb(0x5B, 0xB8, 0xF0),
                _ => Color.FromRgb(0x9A, 0xA6, 0xB4),
            };
            var fill = new SolidColorBrush(color);
            FixBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(bytes, total / 200.0), GridUnitType.Star) });
            var segment = new Border { Background = fill, BorderBrush = Brushes.White, BorderThickness = new Thickness(0, 0, 1, 0) };
            Grid.SetColumn(segment, FixBar.ColumnDefinitions.Count - 1);
            FixBar.Children.Add(segment);

            string name = Loc.T("setup.fix.part." + (part.Length == 0 ? "other" : part.ToLowerInvariant()));
            ImageSource? icon = part switch
            {
                "IDE" => IconFactory.CreateImage(Code18Icon.Ide, 16),
                "Setup" => IconFactory.CreateImage(Code18Icon.Setup, 16),
                "Toolchains" => TryFindResource("Icon.Build") as ImageSource,
                "Languages" => TryFindResource("Icon.TextFile") as ImageSource,
                "Icons" => TryFindResource("Icon.Code18File") as ImageSource,
                _ => TryFindResource("Icon.NewFile") as ImageSource,
            };
            var row = new DockPanel { Margin = new Thickness(0, 0, 22, 4) };
            var image = new Image { Source = icon, Width = 16, Height = 16, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            var swatch = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = fill, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(swatch, Dock.Left);
            DockPanel.SetDock(image, Dock.Left);
            var text = new TextBlock { FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0x16, 0x32, 0x4F)), VerticalAlignment = VerticalAlignment.Center };
            text.Inlines.Add(new System.Windows.Documents.Run(name + "  "));
            text.Inlines.Add(new System.Windows.Documents.Run(Loc.Size(bytes)) { Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x7A, 0x8C)) });
            row.Children.Add(swatch);
            row.Children.Add(image);
            row.Children.Add(text);
            FixLegend.Children.Add(row);
        }
        FixUntil.Text = Edition.SupportedUntil(UpdateFeed.Parse(product.Version)) is not { } until ? "-"
            : Edition.HasEnded(until) ? Loc.T("set.lts.ended", Loc.LongDate(until)) : Loc.LongDate(until);
        SetUpdateState("Icon.Info", Loc.T("setup.fix.upd.checking"), Loc.T("setup.upd.source", UpdateFeed.Source));
        _ = Task.Run(async () =>
        {
            using var http = UpdateFeed.CreateClient();
            return await UpdateFeed.FindUpdateAsync(http, product.Version, CancellationToken.None);
        }).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            if (t.IsFaulted)
                SetUpdateState("Icon.Warning", Loc.T("setup.fix.upd.failed"), Loc.T("setup.fix.upd.how"));
            else if (t.Result is { } newer)
                SetUpdateState("Icon.Info", Loc.T("setup.fix.upd.available", Edition.Text(newer.Version)), Loc.T("setup.fix.upd.how"));
            else
                SetUpdateState("Icon.Info", Loc.T("setup.fix.upd.latest"), Loc.T("setup.upd.checked", UpdateFeed.Source));
        }));
        ShowPage(Page.Fix);
    }

    /// <summary>Update state with an Aero icon of the .code 18 icon set.</summary>
    private void SetUpdateState(string icon, string title, string text)
    {
        FixUpdateIcon.Source = TryFindResource(icon) as ImageSource;
        FixUpdateTitle.Text = title;
        FixUpdateText.Text = text;
    }

    private void FixRun_Click(object sender, RoutedEventArgs e)
    {
        if (_installed is not { } product) return;
        _repairReport = null;
        var progress = Reporter();
        RunWork(() => _repairReport = Repair.Run(product, progress, CancellationToken.None), () => ShowResult(ResultKind.Repaired));
    }

    private void ComponentsUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_installed is not null) StartUpdate(_installed);
    }
    private void License_Click(object sender, RoutedEventArgs e) => ShowLegal("LICENSE.txt");

    private void Notices_Click(object sender, RoutedEventArgs e) => ShowLegal("THIRD-PARTY-NOTICES.txt");

    private void Privacy_Click(object sender, RoutedEventArgs e) => ShowLegal("PRIVACY.txt");

    private void ShowLegal(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Code18." + name);
        LegalBox.Text = s is null ? Loc.T("setup.legal.missing") : new StreamReader(s).ReadToEnd();
        LegalBox.ScrollToHome();
        _pageBeforeLegal = _page;
        ShowPage(Page.Legal);
    }

    private void LegalBack_Click(object sender, RoutedEventArgs e) => ShowPage(_pageBeforeLegal);

    // ================================================================== 2. display language and language packs

    private void ShowLanguagePage(bool fromModify = false)
    {
        _languageFromModify = fromModify;
        if (_languages.Count == 0)
        {
            var installedPacks = _installed is null ? [] : InstallerEngine.InstalledLanguagePacks(_installed.Directory);
            _languages = Loc.Available().Select(l => new LanguageItem(l, Loc.PackSize(l.Code))
            {
                IsChecked = l.Code == LanguageCatalog.Default || installedPacks.Contains(l.Code, StringComparer.OrdinalIgnoreCase) ||
                            _options.LanguagePacks.Contains(l.Code, StringComparer.OrdinalIgnoreCase) ||
                            _options.LanguagePacks.Contains("all", StringComparer.OrdinalIgnoreCase),
            }).ToList();
            LanguageList.ItemsSource = _languages;
            PackList.ItemsSource = _languages;
            string initial = _options.Language ?? (fromModify ? Loc.Language : LanguageCatalog.Default);
            LanguageList.SelectedItem = _languages.FirstOrDefault(l => l.Info.Code.Equals(initial, StringComparison.OrdinalIgnoreCase)) ?? _languages[0];
            LanguageList.ScrollIntoView(LanguageList.SelectedItem);
        }
        LanguageBack.Visibility = _chooseShown || fromModify ? Visibility.Visible : Visibility.Collapsed;
        RefreshTexts();
        SetStep(Step.Language, compact: true);
        ShowPage(Page.Language);
        LanguageList.Focus();
    }

    private void LanguageList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageList.SelectedItem is not LanguageItem item) return;
        if (_main is not null) _main.IsMain = false;
        _main = item;
        item.IsMain = true;
        item.IsChecked = true;
        // The rest of setup is shown in the chosen language straight away.
        Loc.SetLanguage(item.Info.Code);
    }

    private void UpdateSuggestion()
    {
        string suggested = LanguageCatalog.BestMatch(CultureInfo.InstalledUICulture, Loc.Available().Select(l => l.Code));
        bool show = _languages.Count > 0 && suggested != LanguageCatalog.Default && _main?.Info.Code != suggested;
        SuggestLanguage.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show) SuggestLanguage.Content = Loc.T("setup.lang.suggest", LanguageCatalog.Get(suggested)!.NativeName);
        SuggestLanguage.Tag = suggested;
    }

    private void SuggestLanguage_Click(object sender, RoutedEventArgs e)
    {
        var item = _languages.FirstOrDefault(l => l.Info.Code == SuggestLanguage.Tag as string);
        if (item is null) return;
        LanguageList.SelectedItem = item;
        LanguageList.ScrollIntoView(item);
    }

    private void Pack_Changed(object sender, RoutedEventArgs e)
    {
        // A regional variant (de-CH) is stored as differences from its base language (de-DE), which comes with it.
        if ((sender as FrameworkElement)?.DataContext is LanguageItem { IsChecked: true, Info.Base: { } baseCode })
            if (_languages.FirstOrDefault(l => l.Info.Code == baseCode) is { } b) b.IsChecked = true;
        UpdatePacksSummary();
    }

    private void PacksAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var l in _languages) l.IsChecked = true;
        UpdatePacksSummary();
    }

    private void PacksNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var l in _languages.Where(l => l.CanToggle)) l.IsChecked = false;
        UpdatePacksSummary();
    }

    private void UpdatePacksSummary()
    {
        if (_languages.Count == 0) return;
        SoonText.Text = Loc.T("setup.lang.soon", string.Join(", ", LanguageCatalog.All.Except(Loc.Available()).Select(l => l.NativeName)));
        var chosen = _languages.Where(l => l.IsChecked && l.Info.Code != LanguageCatalog.Default).ToList();
        PacksSummary.Text = Loc.Plural("setup.lang.summary", chosen.Count, Loc.Size(chosen.Sum(l => l.Bytes)));
    }

    private void LanguageBack_Click(object sender, RoutedEventArgs e)
    {
        if (_languageFromModify)
        {
            SetStep(Step.Tools, compact: true);
            ShowPage(Page.Components);
            return;
        }
        ShowPage(Page.Choose);
    }

    private void LanguageNext_Click(object sender, RoutedEventArgs e)
    {
        _options.Language = _main?.Info.Code ?? LanguageCatalog.Default;
        _options.LanguagePacks.Clear();
        _options.LanguagePacks.AddRange(_languages.Where(l => l.IsChecked && l.Info.Code != LanguageCatalog.Default).Select(l => l.Info.Code));
        if (_languageFromModify)
        {
            try
            {
                InstallerEngine.InstallLanguagePacks(_installed!.Directory, _options.Language, _options.LanguagePacks);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, Loc.T("setup.title"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (_options.LanguagePage)
            {
                ShowResult(ResultKind.Modified);
                return;
            }
            SetStep(Step.Tools, compact: true);
            ShowPage(Page.Components);
            return;
        }
        StartInstall();
    }

    // ================================================================== 3. program installation

    private void StartInstall()
    {
        _options.Mode = _mode;
        _options.Language ??= Loc.Language;
        HeroSubtitle.Text = Loc.T(_mode == InstallMode.Full ? "setup.hero.installing.full" : "setup.hero.installing.redist");
        SubStatusText.Text = Loc.T(_mode == InstallMode.Full ? "setup.progress.subtitle.full" : "setup.progress.subtitle.redist");
        string dir = _options.InstallDirectory;
        var running = InstallerEngine.FindRunning(dir);
        bool closeRunning = running.Count > 0;
        running.ForEach(p => p.Dispose());
        if (closeRunning && !_options.Passive &&
            MessageBox.Show(this, Loc.T("setup.running"), Loc.T("setup.title"), MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
            return;

        if (!_options.Passive) SetStep(Step.Install, compact: true);
        var engine = new InstallerEngine(_options);
        var payload = _payload!;
        RunWork(() =>
        {
            if (closeRunning) InstallerEngine.CloseRunning(dir);
            // Build Tools with the retired package command are updated in the same go (a passive update always does it).
            bool refresh = !_options.Passive && BuildToolsRefresh.Needed;
            var reporter = Reporter();
            double share = refresh ? 0.6 : 1;
            _installed = engine.Install(payload, new SyncProgress(p => reporter.Report(p with { Fraction = p.Fraction * share })), CancellationToken.None);
            if (refresh) BuildToolsRefresh.Run(_installed.Directory, (f, status) => reporter.Report(new(share + (1 - share) * f, status, null)), CancellationToken.None);
        }, AfterInstall);
    }

    private void AfterInstall()
    {
        ToolchainPaths.SetRoot(Path.Combine(_installed!.Directory, "Toolchains"));
        if (_options.Passive)
        {
            if (_options.Relaunch && File.Exists(Path.Combine(_installed.Directory, InstallerEngine.IdeExe)))
                StartAsUser(Path.Combine(_installed.Directory, InstallerEngine.IdeExe));
            // An update (or any passive installation) brings installed .code 18 Build Tools to this version too.
            if (BuildTools.InstalledVersion is not null && !_options.Components.Contains(BuildTools.Id, StringComparer.OrdinalIgnoreCase))
                _options.Components.Add(BuildTools.Id);
            if (_options.Components.Count > 0) StartDownloads(_options.Components);
            else ShowResult(ResultKind.Installed);
            return;
        }
        ShowComponents();
    }

    /// <summary>What to remove: .code 18 always; Setup copies and older versions when ticked.</summary>
    private void ShowUninstallChoices(string installDir)
    {
        UninstallChoices.Visibility = Visibility.Visible;
        RemoveSetupsBox.IsChecked = _options.RemoveSetups;
        RemoveSetupsBox.IsEnabled = false;
        RemoveSetupsText.Text = Loc.T("setup.unin.searching");
        Task.Run(InstallerEngine.FindSetupCopies).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            var copies = t.Exception is null ? t.Result : [];
            RemoveSetupsBox.IsEnabled = copies.Count > 0;
            if (copies.Count == 0) RemoveSetupsBox.IsChecked = false;
            RemoveSetupsText.Text = copies.Count == 0 ? Loc.T("setup.unin.setups.none") : Loc.T("setup.unin.setups.found", copies.Count);
            RemoveSetupsBox.ToolTip = copies.Count == 0 ? null : string.Join(Environment.NewLine, copies);
        }));

        // Languages and tools that .code 18 installed can stay, ready for the next installation.
        KeepLanguagesBox.IsChecked = _options.KeepLanguages;
        KeepLanguagesBox.IsEnabled = false;
        KeepLanguagesText.Text = Loc.T("setup.unin.searching.tools");
        string toolchains = Path.Combine(installDir, "Toolchains");
        Task.Run(() =>
        {
            ToolchainPaths.SetRoot(toolchains);
            var names = ToolchainState.Load()
                .Select(e => ToolchainCatalog.Get(e.Id))
                .Where(d => d is not null && !d.SystemWide)
                .Select(d => d!.Name).ToList();
            long bytes = 0;
            if (Directory.Exists(toolchains))
                bytes = new DirectoryInfo(toolchains).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint })
                    .Where(f => !f.FullName.Contains(@"\.downloads\", StringComparison.OrdinalIgnoreCase) && !f.FullName.Contains(@"\.staging\", StringComparison.OrdinalIgnoreCase))
                    .Sum(f => f.Length);
            return (names, bytes);
        }).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            var (names, bytes) = t.Exception is null ? t.Result : ([], 0);
            KeepLanguagesBox.IsEnabled = names.Count > 0;
            if (names.Count == 0) KeepLanguagesBox.IsChecked = false;
            KeepLanguagesText.Text = names.Count == 0
                ? Loc.T("setup.unin.keep.none")
                : Loc.T("setup.unin.keep.found", names.Count, Loc.Size(bytes));
            KeepLanguagesBox.ToolTip = names.Count == 0 ? null : string.Join(Environment.NewLine, names);
        }));
    }

    /// <summary>Folders a program still used during the uninstall; they are deleted in the background.</summary>
    private List<string> _leftovers = [];

    private void StartUninstall()
    {
        if (UninstallChoices.Visibility == Visibility.Visible)
        {
            _options.RemoveSetups = RemoveSetupsBox.IsChecked == true;
            _options.KeepLanguages = KeepLanguagesBox.IsChecked == true;
        }
        SubStatusText.Text = Loc.T("setup.uninstall.subtitle");
        var engine = new InstallerEngine(_options);
        RunWork(() => engine.Uninstall(Reporter()), () =>
        {
            _leftovers = engine.Leftovers;
            ShowResult(ResultKind.Uninstalled);
        });
    }

    private IProgress<InstallProgress> Reporter() => new SyncProgress(p => Dispatcher.BeginInvoke(() =>
    {
        _target = Math.Max(_target, p.Fraction);
        if (p.Detail is not null) _detail = p.Detail;
        bool known = p.Status == _status || _statusQueue.Any(q => q.Status == p.Status);
        if (!known && p.Status.Length > 0) _statusQueue.Enqueue((p.Status, p.Fraction));
    }));

    private void RunWork(Action work, Action onSuccess)
    {
        _busy = true;
        CloseButton.IsEnabled = false;
        _target = _shown = 0;
        _workDone = false;
        _workError = null;
        _status = "";
        StatusText.Text = "";
        _statusQueue.Clear();
        Bar.Value = 0;
        ShowPage(Page.Progress);
        if (!_heroCompact) ((Storyboard)Resources["LogoBreath"]).Begin(this, true);
        _onPresented = onSuccess;
        _ticker.Start();

        Task.Run(work).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            _workError = t.Exception?.GetBaseException();
            _workDone = true;
            if (_workError is null) _target = 1;
        }));
    }

    /// <summary>
    /// Animation loop: the bar glides toward the real progress, every status line stays readable for a moment,
    /// and the next page appears only after the bar visibly reached 100 %.
    /// </summary>
    private void Tick()
    {
        var now = DateTime.UtcNow;
        double goal = _statusQueue.Count > 0 ? Math.Min(_target, _statusQueue.Peek().Fraction) : _target;
        double delta = goal - _shown;
        _shown = delta < 0.0005 ? Math.Max(_shown, goal) : _shown + Math.Max(delta * 0.12, Math.Min(delta, 0.004));
        Bar.Value = _shown;
        PercentText.Text = (Math.Floor(_shown * 100) / 100).ToString("P0", Loc.Culture);
        DetailText.Text = _detail;

        bool statusSettled = (now - _statusSince).TotalMilliseconds >= 850;
        if (_statusQueue.Count > 0 && (statusSettled || _status.Length == 0))
        {
            SetStatus(_statusQueue.Dequeue().Status, now);
            _rotation = 0;
        }
        else if (!_workDone && (now - _statusSince).TotalMilliseconds > 2600 && _status == Loc.T("setup.status.files"))
        {
            string[] lines = [Loc.T("setup.status.files"), Loc.T("setup.status.files.2"), Loc.T("setup.status.files.3")];
            _rotation = (_rotation + 1) % lines.Length;
            SetStatus(lines[_rotation], now, rotating: true);
        }

        if (!_workDone) return;
        if (_workError is not null)
        {
            Finish();
            ShowResult(ResultKind.Failed);
            return;
        }
        if (_shown >= 1 && _statusQueue.Count == 0 && statusSettled)
        {
            Finish();
            _onPresented?.Invoke();
        }
    }

    private void SetStatus(string text, DateTime now, bool rotating = false)
    {
        if (!rotating) _status = text;
        _statusSince = now;
        CrossFade(StatusText, text);
    }

    private void Finish()
    {
        _ticker.Stop();
        _busy = false;
        CloseButton.IsEnabled = true;
        ((Storyboard)Resources["LogoBreath"]).Stop(this);
    }

    // ================================================================== 4. languages and tools

    private void ShowComponents()
    {
        SetStep(Step.Tools, compact: true);
        RefreshTexts();
        ShowPage(Page.Components);
        if (_components.Count > 0) return;

        ComponentsSummary.Text = Loc.T("setup.tools.checking");
        ComponentsInstall.IsEnabled = false;
        bool redist = _mode == InstallMode.Redistributable;
        var defs = ToolchainCatalog.All.Where(d => redist ? d.ForRedistributable : d.ForIde).ToList();
        Task.Run(() => defs.Select(d => (d, ToolchainLocator.Find(d.Id))).ToList()).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            var found = t.IsCompletedSuccessfully ? t.Result : defs.Select(d => (d, (InstalledToolchain?)null)).ToList();
            var preselect = new HashSet<string>(_options.Components.Concat(_options.Select), StringComparer.OrdinalIgnoreCase);
            _components = found.Select(x => new ComponentItem(x.d, x.Item2)).ToList();
            foreach (var c in _components)
                c.Requirements = c.Definition.Requires.Select(r => _components.FirstOrDefault(o => o.Definition.Id == r)).OfType<ComponentItem>().ToList();
            foreach (var c in _components)
            {
                if (c.CanSelect && preselect.Contains(c.Definition.Id)) c.IsChecked = true;
                c.CheckedChanged += OnComponentChecked;
            }
            // A preselected toolchain (/select swift) brings what it needs, as a click on its card does.
            foreach (var c in _components.Where(c => c.IsChecked).ToList()) SelectRequirements(c);
            foreach (var c in _components) c.RefreshRequirement();
            _groups = _components.GroupBy(c => c.Definition.Group)
                .Select(g => new ComponentGroup(GroupKey(g.Key), g.ToList())).ToList();
            GroupList.ItemsSource = _groups;
            UpdateComponentsSummary();
            ResolveLatestVersions();
        }));
    }

    private static string GroupKey(ToolchainGroup g) => g switch
    {
        ToolchainGroup.Code18 => "group.code18",
        ToolchainGroup.Desktop => "group.desktop",
        ToolchainGroup.Native => "group.native",
        ToolchainGroup.Web => "group.web",
        ToolchainGroup.Scripting => "group.scripting",
        ToolchainGroup.Jvm => "group.jvm",
        _ => "group.cross",
    };

    /// <summary>Asks every publisher feed for its current version, so the cards show real versions and sizes.</summary>
    private void ResolveLatestVersions()
    {
        _http ??= ResolveContext.CreateClient();
        var ctx = new ResolveContext(_http, CancellationToken.None);
        // Installed .code 18 Build Tools are looked up too: their card offers an update when the package changed.
        foreach (var item in _components.Where(c => c.CanSelect || c.Definition.Id == BuildTools.Id))
        {
            var it = item;
            it.Definition.Resolve(ctx).ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully) Dispatcher.BeginInvoke(() => { it.Latest = t.Result; UpdateComponentsSummary(); });
            }, TaskScheduler.Default);
        }
    }

    private bool _updatingChecks;

    private void OnComponentChecked(ComponentItem item)
    {
        if (_updatingChecks) return;
        _updatingChecks = true;
        try
        {
            if (item.IsChecked)
            {
                SelectRequirements(item);
            }
            else
            {
                // Without a missing requirement a toolchain cannot be installed: clearing MSVC Build Tools clears
                // Swift too when MSVC is not on this computer, and so on down the chain.
                var pending = new Queue<ComponentItem>([item]);
                while (pending.TryDequeue(out var cleared))
                    foreach (var dependent in _components.Where(c => c.IsChecked && c.Requirements.Contains(cleared) && !cleared.IsInstalled))
                    {
                        dependent.IsChecked = false;
                        pending.Enqueue(dependent);
                    }
            }
        }
        finally { _updatingChecks = false; }
        foreach (var c in _components) c.RefreshRequirement();
        UpdateComponentsSummary();
    }

    /// <summary>
    /// Selecting Swift selects MSVC Build Tools, Kotlin the JDK, TypeScript Node.js, when they are not on this computer
    /// yet (also requirements of requirements). They are installed first, then the toolchains that need them.
    /// </summary>
    private static void SelectRequirements(ComponentItem item)
    {
        foreach (var dep in item.Requirements)
            if (dep is { CanSelect: true, IsInstalled: false, IsChecked: false })
            {
                dep.IsChecked = true;
                SelectRequirements(dep);
            }
    }

    private void UpdateComponentsSummary()
    {
        if (_components.Count == 0) return;
        var chosen = _components.Where(c => c.IsChecked).ToList();
        ComponentsSummary.Text = chosen.Count == 0
            ? Loc.T("setup.tools.summary.none")
            : Loc.T("setup.tools.summary", chosen.Count, Loc.Size(chosen.Sum(c => c.DownloadBytes)), Loc.Size(chosen.Sum(c => c.Definition.DiskBytes)));
        ComponentsInstall.IsEnabled = chosen.Count > 0;
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(ToolchainPaths.Root)!);
            long need = chosen.Where(c => !c.Definition.SystemWide).Sum(c => c.Definition.DiskBytes + c.DownloadBytes);
            ComponentsSpace.Text = Loc.T("setup.tools.free", drive.Name.TrimEnd('\\'), Loc.Size(drive.AvailableFreeSpace));
            bool enough = !drive.IsReady || drive.AvailableFreeSpace > need;
            ComponentsSpace.Foreground = enough ? (Brush)FindResource("Glass.TextMuted") : new SolidColorBrush(Color.FromRgb(0xB3, 0x26, 0x1E));
            if (!enough)
            {
                ComponentsSpace.Text += " · " + Loc.T("setup.tools.nospace", drive.Name.TrimEnd('\\'));
                ComponentsInstall.IsEnabled = false;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException) { ComponentsSpace.Text = ""; }
        ComponentsSkip.Content = Loc.T(_options.Modify ? "setup.closeButton" : "setup.skip");
    }

    private void ComponentsSkip_Click(object sender, RoutedEventArgs e)
    {
        if (_options.Modify) Close();
        else ShowResult(ResultKind.Installed);
    }

    private void ComponentsLanguages_Click(object sender, RoutedEventArgs e) => ShowLanguagePage(fromModify: true);

    private void ComponentsInstall_Click(object sender, RoutedEventArgs e) =>
        StartDownloads(_components.Where(c => c.IsChecked).Select(c => c.Definition.Id).ToList());

    // ================================================================== 5. downloads

    private void StartDownloads(IReadOnlyCollection<string> ids)
    {
        List<ToolchainDef> defs;
        try
        {
            var managed = ToolchainState.Load().Select(s => s.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            defs = ToolchainCatalog.WithDependencies(ids, id => managed.Contains(id) || ToolchainLocator.Find(id) is not null);
        }
        catch (ToolchainException ex)
        {
            _workError = ex;
            ShowResult(ResultKind.Failed);
            return;
        }
        _rows.Clear();
        foreach (var d in defs) _rows.Add(new DownloadRow(d));
        DownloadsBar.Value = 0;
        DownloadsButton.Content = Loc.T("setup.cancel");
        DownloadsButton.IsEnabled = true;
        UpdateDownloadsSummary();
        SetStep(Step.Tools, compact: true);
        ShowPage(Page.Downloads);

        _busy = true;
        CloseButton.IsEnabled = false;
        _downloadCts = new CancellationTokenSource();
        _http ??= ResolveContext.CreateClient();
        var installer = new ToolchainInstaller(_http);
        installer.Progress += p => Dispatcher.BeginInvoke(() =>
        {
            _rows.FirstOrDefault(r => r.Definition.Id == p.Id)?.Apply(p);
            UpdateDownloadsSummary();
        });
        var token = _downloadCts.Token;
        Task.Run(() => installer.InstallAsync(defs, token), token).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            _busy = false;
            CloseButton.IsEnabled = true;
            if (t.IsCompletedSuccessfully)
            {
                _toolResults = t.Result;
            }
            else
            {
                // Cancelled: whatever finished stays installed, the rest is reported as not installed.
                foreach (var r in _rows.Where(r => !r.IsDone && !r.IsFailed))
                    r.Apply(new ToolchainProgress(r.Definition.Id, ToolchainPhase.Skipped, 0, Message: Loc.T("setup.dl.cancelled")));
                _toolResults = _rows.Select(r => new ToolchainResult(r.Definition,
                    r.IsDone ? new InstalledToolchain(r.Definition.Id, r.Version ?? "", "", "", true) : null,
                    r.IsDone ? null : new OperationCanceledException(r.Error))).ToList();
            }
            UpdateDownloadsSummary();
            ShowResult(_options.Modify ? ResultKind.Modified : ResultKind.Installed);
        }));
    }

    private void UpdateDownloadsSummary()
    {
        if (_rows.Count == 0) return;
        int done = _rows.Count(r => r.IsDone || r.IsFailed);
        DownloadsSubtitle.Text = Loc.T("setup.dl.subtitle", done, _rows.Count);
        double weight = 0, progress = 0;
        foreach (var r in _rows)
        {
            double w = Math.Max(1, r.Definition.DownloadBytes);
            double p = r.Phase switch
            {
                ToolchainPhase.Waiting => 0,
                ToolchainPhase.Resolving => 0.02,
                ToolchainPhase.Downloading => 0.04 + 0.8 * r.Fraction,
                ToolchainPhase.Verifying => 0.86,
                ToolchainPhase.Installing => 0.9,
                _ => 1,
            };
            weight += w;
            progress += w * p;
        }
        DownloadsBar.Value = weight == 0 ? 0 : progress / weight;
    }

    private void DownloadsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_downloadCts is { IsCancellationRequested: false } cts && _busy)
        {
            cts.Cancel();
            DownloadsButton.IsEnabled = false;
        }
    }

    // ================================================================== 6. result

    private void ShowResult(ResultKind kind)
    {
        _result = kind;
        // /autoclose (winget's progress-only install): nobody is there to close the result page.
        if (_options.AutoClose && kind != ResultKind.ConfirmUninstall)
            Dispatcher.BeginInvoke(async () => { await Task.Delay(1500); Close(); });
        if (kind is ResultKind.Installed or ResultKind.Modified or ResultKind.Repaired) SetStep(Step.Finish, compact: _heroCompact || _options.Modify || _options.Repair);
        ResultExtra.Visibility = Visibility.Collapsed;
        ResultFailed.Visibility = Visibility.Collapsed;
        ResultNext.Visibility = Visibility.Collapsed;
        UninstallChoices.Visibility = Visibility.Collapsed;
        TertiaryButton.Visibility = Visibility.Collapsed;
        SecondaryButton.Visibility = Visibility.Visible;
        PrimaryButton.IsEnabled = true;
        var green = new LinearGradientBrush(Color.FromRgb(0x5C, 0xC8, 0x5E), Color.FromRgb(0x1E, 0x8A, 0x3A), 90);
        var red = new LinearGradientBrush(Color.FromRgb(0xF0, 0x6A, 0x6A), Color.FromRgb(0xB3, 0x22, 0x2A), 90);
        var blue = new LinearGradientBrush(Color.FromRgb(0x4F, 0xA8, 0xE8), Color.FromRgb(0x0A, 0x72, 0xC2), 90);
        var amber = new LinearGradientBrush(Color.FromRgb(0xF5, 0xB9, 0x4A), Color.FromRgb(0xC2, 0x7C, 0x0E), 90);
        var check = Geometry.Parse("M17,30 L25,38 L41,21");
        var cross = Geometry.Parse("M20,20 L38,38 M38,20 L20,38");
        var question = Geometry.Parse("M22,22 C22,14 36,14 36,22 C36,28 29,28 29,34 M29,41 L29,42");
        var bang = Geometry.Parse("M29,16 L29,33 M29,41 L29,42");

        switch (kind)
        {
            case ResultKind.Installed or ResultKind.Modified:
            {
                bool ide = (_installed?.Mode ?? _mode) == InstallMode.Full;
                var failed = _toolResults.Where(r => !r.Success).ToList();
                var ok = _toolResults.Where(r => r.Success).ToList();
                SetBadge(failed.Count > 0 ? amber : green, failed.Count > 0 ? bang : check);
                if (kind == ResultKind.Modified)
                {
                    ResultTitle.Text = Loc.T("setup.result.modified.title");
                    ResultText.Text = Loc.T("setup.result.modified.text");
                    PrimaryButton.Content = Loc.T("setup.closeButton");
                    SecondaryButton.Visibility = Visibility.Collapsed;
                }
                else
                {
                    ResultTitle.Text = Loc.T("setup.result.done");
                    string where = Loc.T(_options.DesktopShortcut ? "setup.result.where.both" : "setup.result.where.start");
                    ResultText.Text = Loc.T(ide ? "setup.result.ide" : "setup.result.redist", where);
                    PrimaryButton.Content = Loc.T(ide ? "setup.result.launchIde" : "setup.result.launchRedist");
                    SecondaryButton.Content = Loc.T("setup.closeButton");
                }
                if (ok.Count > 0)
                {
                    ResultExtra.Text = Loc.T("setup.result.tools.ok", string.Join(", ", ok.Select(r => $"{r.Definition.Name} {r.Installed!.Version}".Trim())));
                    ResultExtra.Foreground = new SolidColorBrush(Color.FromRgb(0x2E, 0x7D, 0x32));
                    ResultExtra.Visibility = Visibility.Visible;
                }
                if (failed.Count > 0)
                {
                    ResultFailed.Text = Loc.T("setup.result.tools.failed", string.Join("; ", failed.Select(r => $"{r.Definition.Name} ({r.Error?.Message})")));
                    ResultFailed.Visibility = Visibility.Visible;
                    TertiaryButton.Content = Loc.T("setup.result.retry");
                    TertiaryButton.Visibility = Visibility.Visible;
                }
                break;
            }
            case ResultKind.Repaired when _repairReport is { } report:
            {
                int fixedCount = report.Restored.Count + report.Replaced.Count + report.Fixed.Count;
                SetBadge(report.Problems.Count > 0 ? amber : green, report.Problems.Count > 0 ? bang : check);
                ResultTitle.Text = Loc.T(fixedCount > 0 ? "setup.fix.done.title" : "setup.fix.ok.title");
                ResultText.Text = Loc.T("setup.fix.done.text2", report.Checked, report.Restored.Count, report.Replaced.Count, report.Fixed.Count);
                var names = report.Restored.Concat(report.Replaced).Concat(report.Fixed).ToList();
                if (names.Count > 0)
                {
                    ResultExtra.Text = string.Join(Environment.NewLine, names.Take(7)) + (names.Count > 7 ? Environment.NewLine + Loc.T("setup.fix.more", names.Count - 7) : "");
                    ResultExtra.Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x7A, 0x8C));
                    ResultExtra.Visibility = Visibility.Visible;
                }
                if (report.Problems.Count > 0)
                {
                    ResultFailed.Text = string.Join(Environment.NewLine, report.Problems) + Environment.NewLine + Loc.T("setup.fix.tools.hint");
                    ResultFailed.Visibility = Visibility.Visible;
                }
                bool ideMode = _installed?.Mode != InstallMode.Redistributable;
                PrimaryButton.Content = Loc.T(ideMode ? "setup.result.launchIde" : "setup.result.launchRedist");
                SecondaryButton.Content = Loc.T("setup.closeButton");
                break;
            }
            case ResultKind.Uninstalled:
                SetBadge(green, check);
                ResultTitle.Text = Loc.T("setup.result.uninstalled.title");
                ResultText.Text = Loc.T("setup.result.uninstalled.text");
                if (_leftovers.Count > 0)
                {
                    ResultExtra.Text = Loc.T("setup.result.uninstalled.leftovers") + Environment.NewLine + string.Join(Environment.NewLine, _leftovers.Take(5));
                    ResultExtra.Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x7A, 0x8C));
                    ResultExtra.Visibility = Visibility.Visible;
                }
                PrimaryButton.Content = Loc.T("setup.closeButton");
                SecondaryButton.Visibility = Visibility.Collapsed;
                break;
            case ResultKind.ConfirmUninstall:
            {
                SetBadge(blue, question);
                var inst = InstallerEngine.FindInstalled(_options.AllUsers, unfinished: true);
                ResultTitle.Text = Loc.T("setup.result.confirm.title");
                ResultText.Text = inst is null
                    ? Loc.T(_options.AllUsers ? "setup.err.notInstalled.allusers" : "setup.err.notInstalled.user")
                    : Loc.T("setup.result.confirm.text", inst.Directory);
                PrimaryButton.Content = Loc.T("setup.result.uninstall");
                PrimaryButton.IsEnabled = inst is not null;
                if (inst is not null) ShowUninstallChoices(inst.Directory);
                SecondaryButton.Content = Loc.T("setup.cancel");
                break;
            }
            case ResultKind.NotInstalled:
                SetBadge(red, cross);
                ResultTitle.Text = Loc.T("setup.result.notInstalled.title");
                ResultText.Text = Loc.T("setup.err.notInstalled.user");
                PrimaryButton.Content = Loc.T("setup.closeButton");
                SecondaryButton.Visibility = Visibility.Collapsed;
                break;
            case ResultKind.MissingPayload:
                SetBadge(red, cross);
                ResultTitle.Text = Loc.T("setup.result.missing.title");
                ResultText.Text = Loc.T("setup.result.missing.text");
                PrimaryButton.Content = Loc.T("setup.closeButton");
                SecondaryButton.Visibility = Visibility.Collapsed;
                break;
            case ResultKind.UpToDate:
            {
                string installed = _updateTarget?.Version ?? InstallerEngine.FindInstalled()?.Version ?? InstallerEngine.Version;
                var version = UpdateFeed.Parse(installed);
                var until = Edition.SupportedUntil(version, _offer?.SupportDates);
                bool ended = until is { } last && Edition.HasEnded(last);
                SetBadge(ended ? amber : blue, ended ? bang : check);
                ResultTitle.Text = Loc.T(ended ? "setup.upd.ended.title" : "setup.upd.latest.title");
                ResultText.Text = ended ? Loc.T("setup.upd.ended.text", Edition.LineText(version), Loc.LongDate(until!.Value)) : Loc.T("setup.upd.latest.text", installed, Edition.LineText(version));
                ResultExtra.Text = (until is { } day && !ended ? Loc.T("setup.upd.until", Loc.LongDate(day)) + Environment.NewLine : "") + Loc.T("setup.upd.checked", UpdateFeed.Source);
                FillNext(ResultNext, ResultNextTitle, ResultNextText, true);
                ResultExtra.Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x7A, 0x8C));
                ResultExtra.Visibility = Visibility.Visible;
                PrimaryButton.Content = Loc.T("setup.closeButton");
                SecondaryButton.Visibility = Visibility.Collapsed;
                break;
            }
            case ResultKind.Failed:
                SetBadge(red, cross);
                ResultTitle.Text = Loc.T(_options.Uninstall ? "setup.result.failed.uninstall" : "setup.result.failed.title");
                ResultText.Text = _workError?.Message ?? Loc.T("setup.result.failed.unknown");
                PrimaryButton.Content = Loc.T("setup.result.retry");
                SecondaryButton.Content = Loc.T("setup.closeButton");
                break;
        }
        ShowPage(Page.Result);

        var pop = new DoubleAnimation(0.4, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut } };
        BadgeScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        BadgeScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }

    private void SetBadge(Brush fill, Geometry glyph)
    {
        BadgeFill.Fill = fill;
        BadgeGlyph.Data = glyph;
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        switch (_result)
        {
            case ResultKind.Installed or ResultKind.Repaired:
                LaunchInstalled();
                Close();
                break;
            case ResultKind.ConfirmUninstall:
                StartUninstall();
                break;
            case ResultKind.Failed:
                if (_options.Uninstall) StartUninstall();
                else if (_options.Repair && _installed is not null) ShowFixPage(_installed);
                else if (_updateTarget is not null) StartUpdate(_updateTarget);
                else if (_installed is not null) ShowComponents();
                else if (_chooseShown) ShowPage(Page.Choose);
                else StartInstall();
                break;
            default:
                Close();
                break;
        }
    }

    private void Secondary_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Retry the toolchains that failed.</summary>
    private void Tertiary_Click(object sender, RoutedEventArgs e) =>
        StartDownloads(_toolResults.Where(r => !r.Success).Select(r => r.Definition.Id).ToList());

    private void LaunchInstalled()
    {
        if (_installed is null) return;
        string exe = Path.Combine(_installed.Directory, _installed.Mode == InstallMode.Full ? InstallerEngine.IdeExe : @"Runtime\Code18.Runtime.exe");
        try
        {
            StartAsUser(exe);
        }
        catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>
    /// Setup runs as administrator; the programs it starts must not. Explorer (the user's own shell) starts them
    /// with the user's normal rights.
    /// </summary>
    private static void StartAsUser(string exe) =>
        Process.Start(new ProcessStartInfo(SystemPrograms.Explorer) { ArgumentList = { exe }, UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) })?.Dispose();

    // ================================================================== page transitions and window chrome

    private void ShowPage(Page page)
    {
        _page = page;
        var all = new FrameworkElement[] { ChoosePage, LanguagePage, ProgressPage, ComponentsPage, DownloadsPage, UpdatePage, FixPage, ResultPage, LegalPage };
        var target = page switch
        {
            Page.Choose => ChoosePage,
            Page.Language => LanguagePage,
            Page.Progress => ProgressPage,
            Page.Components => ComponentsPage,
            Page.Downloads => DownloadsPage,
            Page.Update => UpdatePage,
            Page.Fix => FixPage,
            Page.Result => ResultPage,
            _ => (FrameworkElement)LegalPage,
        };
        foreach (var p in all)
            if (p != target) p.Visibility = Visibility.Collapsed;
        target.Visibility = Visibility.Visible;
        var slide = new TranslateTransform(18, 0);
        target.RenderTransform = slide;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = ease });
        target.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
        if (page == Page.Result) PrimaryButton.Focus();
        if (page == Page.Choose) InstallButton.Focus();
    }

    private static void FadeIn(UIElement e, int ms) =>
        e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)));

    private static void CrossFade(TextBlock block, string text)
    {
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140));
        fadeOut.Completed += (_, _) =>
        {
            block.Text = text;
            block.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        };
        if (string.IsNullOrEmpty(block.Text)) { block.Text = text; return; }
        block.BeginAnimation(OpacityProperty, fadeOut);
    }

    private void Hero_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        Loc.LanguageChanged -= RefreshTexts;
        _payload?.Dispose();
        _http?.Dispose();
        if (Application.Current is { } app)
            app.Shutdown(_result is ResultKind.Failed or ResultKind.MissingPayload or ResultKind.NotInstalled ? App.ExitFailed : App.ExitOk);
        base.OnClosed(e);
    }

    /// <summary>Progress that invokes synchronously on the worker thread (the callback marshals itself).</summary>
    private sealed class SyncProgress(Action<InstallProgress> report) : IProgress<InstallProgress>
    {
        public void Report(InstallProgress value) => report(value);
    }
}
