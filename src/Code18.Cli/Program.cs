using Code18.Runtime.Core;

// dotcode: the command line of .code 18 Build Tools. The commands live in the *Commands.cs files.

// "dotcode" and ".code" run the newest version installed on this computer; "dotcode18" and ".code18" run this one.
if (VersionSelector.Forward(args) is { } forwarded) return forwarded;

// What "dotcode package" of the first 18.1.22 builds installed for this user goes, whatever command is run.
if (Code18.Toolchains.RetiredPackages.Present && Code18.Toolchains.RetiredPackages.Remove())
    Console.Error.WriteLine("dotcode: the programs installed with the retired 'dotcode package' command were removed.");
return Code18.Cli.CommandLine.Run(args);
