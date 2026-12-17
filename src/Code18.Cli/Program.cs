using Code18.Runtime.Core;

// dotcode: the command line of .code 18 Build Tools. The commands live in the *Commands.cs files.

// "dotcode" and ".code" run the newest version installed on this computer; "dotcode18" and ".code18" run this one.
if (VersionSelector.Forward(args) is { } forwarded) return forwarded;
return Code18.Cli.CommandLine.Run(args);
