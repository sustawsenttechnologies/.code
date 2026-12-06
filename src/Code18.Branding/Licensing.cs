using System.Reflection;
using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace Code18.Branding;

public enum Edition { Free = 0, Professional = 1, ProfessionalLts = 2 }

/// <summary>
/// 25-character product keys (XXXXX-XXXXX-XXXXX-XXXXX-XXXXX). A key carries its edition and a serial number,
/// signed with a truncated HMAC, so it is checked offline. Activated keys are bound to this computer.
/// </summary>
public static class Licensing
{
    private const string Alphabet = "BCDFGHJKMPQRTVWXY2346789";   // no vowels, no look-alikes (0/O, 1/I, 5/S)
    private const string Key = @"Software\code18\Licensing";
    /// <summary>
    /// The signing secret is not in the source code: the build reads it from secrets\licensing.key (not committed) or
    /// the CODE18_LICENSING_SECRET variable (a GitHub Actions secret). Builds without it use a development secret,
    /// so official product keys are not valid in them.
    /// </summary>
    private static readonly byte[] Secret =
        typeof(Licensing).Assembly.GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "LicensingSecret")?.Value is { Length: 64 } hex
            ? Convert.FromHexString(hex)
            : SHA256.HashData(Encoding.UTF8.GetBytes(".code 18 development build"));

    public static string Name(Edition e) => Loc.T("lic.edition." + e switch
    {
        Edition.Professional => "pro",
        Edition.ProfessionalLts => "lts",
        _ => "free",
    });

    /// <summary>Last month in which the edition receives updates; null for Free (updates while available).</summary>
    /// <summary>The edition with its abbreviation spelled out: "Professional (Long-Term Support)".</summary>
    public static string LongName(Edition e) => e == Edition.ProfessionalLts ? Loc.T("lic.edition.lts.long") : Name(e);

    public static DateOnly? SupportEnds(Edition e) => e switch
    {
        Edition.ProfessionalLts => new DateOnly(2031, 12, 31),
        _ => new DateOnly(2028, 12, 31),
    };

    // ---------------------------------------------------------------- keys

    /// <summary>Creates a key (used by the key generator, not by the product).</summary>
    public static string Create(Edition edition, uint serial)
    {
        var payload = new byte[13];
        payload[0] = (byte)edition;
        BitConverter.TryWriteBytes(payload.AsSpan(1, 4), serial);
        Mac(payload.AsSpan(0, 5)).CopyTo(payload.AsSpan(5));
        var n = new BigInteger(payload, isUnsigned: true, isBigEndian: true);
        var chars = new char[25];
        for (int i = 24; i >= 0; i--) { chars[i] = Alphabet[(int)(n % 24)]; n /= 24; }
        return Format(new string(chars));
    }

    /// <summary>The edition a key unlocks, or null when the key is not valid.</summary>
    public static Edition? Check(string? key)
    {
        string raw = Normalize(key);
        if (raw.Length != 25) return null;
        BigInteger n = 0;
        foreach (char c in raw)
        {
            int d = Alphabet.IndexOf(c);
            if (d < 0) return null;
            n = n * 24 + d;
        }
        byte[] bytes = n.ToByteArray(isUnsigned: true, isBigEndian: true);
        if (bytes.Length > 13) return null;
        var payload = new byte[13];
        bytes.CopyTo(payload, 13 - bytes.Length);
        if (payload[0] is not (1 or 2)) return null;
        return CryptographicOperations.FixedTimeEquals(Mac(payload.AsSpan(0, 5)), payload.AsSpan(5)) ? (Edition)payload[0] : null;
    }

    /// <summary>Upper case, without separators.</summary>
    public static string Normalize(string? key) =>
        new((key ?? "").ToUpperInvariant().Where(c => c is not ('-' or ' ')).ToArray());

    /// <summary>"ABCDE-FGHJK-..." from any spelling.</summary>
    public static string Format(string key)
    {
        string raw = Normalize(key);
        return string.Join('-', Enumerable.Range(0, (raw.Length + 4) / 5).Select(i => raw.Substring(i * 5, Math.Min(5, raw.Length - i * 5))));
    }

    /// <summary>"XXXXX-XXXXX-XXXXX-XXXXX-7QK9D": only the last group is shown.</summary>
    public static string Mask(string key) => "XXXXX-XXXXX-XXXXX-XXXXX-" + Normalize(key)[^5..];

    private static byte[] Mac(ReadOnlySpan<byte> data) => HMACSHA256.HashData(Secret, data)[..8];

    // ---------------------------------------------------------------- activation (per computer)

    /// <summary>Keys activated on this computer, in the order they were added.</summary>
    public static IReadOnlyList<string> OwnedKeys =>
        Read("Keys") is string s ? s.Split(';', StringSplitOptions.RemoveEmptyEntries).Where(k => Check(k) is not null).ToList() : [];

    /// <summary>The key in use, or null for Free.</summary>
    public static string? ActiveKey =>
        Read("Active") is string k && Check(k) is not null && OwnedKeys.Contains(k) ? k : null;

    public static Edition Current => Check(ActiveKey) ?? Edition.Free;

    /// <summary>False when the chosen licence cannot be used here (damaged, or copied from another computer); the product then runs as Free.</summary>
    public static bool IsActive => Read("Active") is { } a ? a.Length == 0 || ActiveKey is not null : !HasValue("Active");

    private static bool HasValue(string name)
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue(name) is not null; }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Makes a key (or Free, when null) the one in use and remembers the key on this computer.</summary>
    public static void Activate(string? key)
    {
        if (key is null)
        {
            Write("Active", "");
            return;
        }
        string formatted = Format(key);
        if (Check(formatted) is null) throw new ArgumentException("Invalid product key.", nameof(key));
        var keys = OwnedKeys.ToList();
        if (!keys.Contains(formatted)) keys.Add(formatted);
        Write("Keys", string.Join(';', keys));
        Write("Active", formatted);
    }

    /// <summary>Registry values are sealed to this computer: copied to another one they read as Free.</summary>
    private static string? Read(string name)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            if (k?.GetValue(name) is not string sealedValue) return null;
            int bar = sealedValue.IndexOf('|');
            if (bar < 0 || sealedValue[..bar] != Seal(sealedValue[(bar + 1)..])) return null;
            return sealedValue[(bar + 1)..];
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { return null; }
    }

    private static void Write(string name, string value)
    {
        using var k = Registry.CurrentUser.CreateSubKey(Key);
        k.SetValue(name, Seal(value) + "|" + value);
    }

    private static string Seal(string value) =>
        Convert.ToHexString(HMACSHA256.HashData(Secret, Encoding.UTF8.GetBytes(MachineId + "\n" + value)))[..16];

    private static readonly string MachineId = ReadMachineId();

    private static string ReadMachineId()
    {
        try
        {
            using var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            if (k?.GetValue("MachineGuid") is string g) return g;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
        return Environment.MachineName;
    }

    /// <summary>Starts the application again (after a change of edition). Returns false if the user cancelled closing.</summary>
    public static bool Restart(System.Windows.Window main)
    {
        bool closed = false;
        main.Closed += (_, _) => closed = true;
        main.Close();
        if (!closed) return false;
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false });
        System.Windows.Application.Current.Shutdown();
        return true;
    }
}
