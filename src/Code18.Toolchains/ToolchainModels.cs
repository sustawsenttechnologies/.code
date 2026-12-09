namespace Code18.Toolchains;

/// <summary>How a downloaded package becomes an installed toolchain.</summary>
public enum InstallKind
{
    /// <summary>.zip archive extracted into Toolchains\&lt;id&gt; (a single top-level folder is flattened).</summary>
    Zip,
    /// <summary>NuGet package (.nupkg is a zip); only <see cref="ToolchainDef.ArchiveSubfolder"/> is kept.</summary>
    NuGet,
    /// <summary>npm tarball (.tgz).</summary>
    Tgz,
    /// <summary>Vendor installer run silently with <see cref="ToolchainDef.InstallerArgs"/>.</summary>
    RunInstaller,
    /// <summary>rustup-init with RUSTUP_HOME / CARGO_HOME inside the toolchain folder.</summary>
    Rustup,
    /// <summary>Visual Studio Build Tools bootstrapper (system-wide, asks for elevation itself).</summary>
    VisualStudio,
}

/// <summary>Groups shown in the installer, in this order.</summary>
public enum ToolchainGroup { Desktop, Native, Web, Scripting, Jvm, CrossPlatform }

public enum HashKind { None, Sha256Hex, Sha512Hex, Sha512Base64 }

/// <summary>A concrete download produced by a resolver (latest stable release, looked up at install time).</summary>
public sealed record ResolvedPackage(string Version, Uri Url, string FileName, long? Size = null,
                                     HashKind HashKind = HashKind.None, string? Hash = null);

/// <summary>Definition of one downloadable language toolchain or runtime.</summary>
public sealed class ToolchainDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>Logo key (assets\logos\&lt;key&gt;.png).</summary>
    public required string Logo { get; init; }
    public required ToolchainGroup Group { get; init; }
    public required string Publisher { get; init; }
    /// <summary>Languages / frameworks this toolchain enables (shown as tags).</summary>
    public required string[] Languages { get; init; }
    public required string License { get; init; }
    public required string Homepage { get; init; }
    /// <summary>Estimated download size (the real size is known after resolving).</summary>
    public required long DownloadBytes { get; init; }
    /// <summary>Estimated disk usage after installation.</summary>
    public required long DiskBytes { get; init; }
    public required InstallKind Kind { get; init; }
    public required Func<ResolveContext, Task<ResolvedPackage>> Resolve { get; init; }

    /// <summary>Offered by the full IDE installation (compilers / SDKs).</summary>
    public bool ForIde { get; init; } = true;
    /// <summary>Offered by the Redistributable installation (needed to run programs).</summary>
    public bool ForRedistributable { get; init; }
    /// <summary>Other toolchains that must be installed first.</summary>
    public string[] Requires { get; init; } = [];
    /// <summary>Installed outside the .code 18 folder (cannot be removed by .code 18).</summary>
    public bool SystemWide { get; init; }
    public bool NeedsElevation { get; init; }
    public string? ArchiveSubfolder { get; init; }
    public string[] InstallerArgs { get; init; } = [];
    public int[] SuccessExitCodes { get; init; } = [0];
    /// <summary>Main executable relative to the toolchain home (used to verify and report the version).</summary>
    public required string MainExecutable { get; init; }
    public string[] VersionArguments { get; init; } = ["--version"];

    /// <summary>Run the version command after installation and fail the install when the tool does not start.</summary>
    public bool VerifyAfterInstall { get; init; } = true;

    public string DescriptionKey => $"tc.{Id}.desc";
}

public enum ToolchainPhase { Waiting, Resolving, Downloading, Verifying, Installing, Done, Failed, Skipped }

public sealed record ToolchainProgress(
    string Id,
    ToolchainPhase Phase,
    double Fraction,
    long Bytes = 0,
    long TotalBytes = 0,
    double BytesPerSecond = 0,
    string? Message = null,
    string? Version = null);

/// <summary>A toolchain that is available on this machine (installed by .code 18 or found on the system).</summary>
public sealed record InstalledToolchain(string Id, string Version, string Home, string Executable, bool Managed);

public sealed class ToolchainException(string message, Exception? inner = null) : Exception(message, inner);
