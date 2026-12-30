using System.Security.AccessControl;
using System.Security.Principal;

namespace Code18.Toolchains;

/// <summary>
/// Folders of an installation for all users outside Program Files (%ProgramData%\code18). Every user can create
/// files in %ProgramData%, so what lies there is only used when nobody but administrators can have put it there.
/// </summary>
public static class ProtectedFolder
{
    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier LocalSystem = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);
    private static readonly SecurityIdentifier TrustedInstaller = new("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464");

    private const FileSystemRights Change = FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteAttributes | FileSystemRights.WriteExtendedAttributes
        | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    private const uint GenericChange = 0x10000000 | 0x40000000;   // GENERIC_ALL, GENERIC_WRITE

    /// <summary>
    /// Makes a folder (and the one above it) that only administrators can change and everybody can read. One that another
    /// user made before is removed first: its owner could change it at any time. The one above also has the note about kept
    /// languages, so when an earlier Setup made it, it stays and only gets these rights. Needs administrator rights.
    /// </summary>
    public static void Create(string folder)
    {
        string parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder))!;
        foreach (string dir in new[] { parent, folder })
        {
            if (Directory.Exists(dir) && !IsProtected(dir))
            {
                if (dir == parent && !new DirectoryInfo(dir).Attributes.HasFlag(FileAttributes.ReparsePoint) && Trusted(new DirectoryInfo(dir).GetAccessControl().GetOwner(typeof(SecurityIdentifier))))
                {
                    new DirectoryInfo(dir).SetAccessControl(Rules());
                    continue;
                }
                // Directory.Delete removes a link itself and never what it points to.
                Directory.Delete(dir, recursive: !new DirectoryInfo(dir).Attributes.HasFlag(FileAttributes.ReparsePoint));
            }
            if (!Directory.Exists(dir)) new DirectoryInfo(dir).Create(Rules());
        }
    }

    private static DirectorySecurity Rules()
    {
        var rules = new DirectorySecurity();
        rules.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        rules.SetOwner(Administrators);
        const InheritanceFlags all = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        rules.AddAccessRule(new(LocalSystem, FileSystemRights.FullControl, all, PropagationFlags.None, AccessControlType.Allow));
        rules.AddAccessRule(new(Administrators, FileSystemRights.FullControl, all, PropagationFlags.None, AccessControlType.Allow));
        rules.AddAccessRule(new(Users, FileSystemRights.ReadAndExecute, all, PropagationFlags.None, AccessControlType.Allow));
        return rules;
    }

    /// <summary>A file or folder that belongs to Windows or the administrators and that nobody else can change.</summary>
    public static bool IsProtected(string path)
    {
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return false;
            FileSystemSecurity security = Directory.Exists(path) ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
            if (!Trusted(security.GetOwner(typeof(SecurityIdentifier)))) return false;
            foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && !rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)
                    && ((rule.FileSystemRights & Change) != 0 || ((uint)rule.FileSystemRights & GenericChange) != 0) && !Trusted(rule.IdentityReference)) return false;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or SystemException) { return false; }
    }

    private static bool Trusted(IdentityReference? who) => who is SecurityIdentifier sid && (sid == Administrators || sid == LocalSystem || sid == TrustedInstaller);
}
