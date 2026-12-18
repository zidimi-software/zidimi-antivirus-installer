using System;
using System.IO;

namespace ZidimiAVInstallerEngine;

/// <summary>
/// The folders the installer and the suite share. The service, the window, the updater and
/// the installer read this class, so they can never disagree about the place.
/// </summary>
public static class ZidimiInstallerPaths
{
    /// <summary>The shared folder: C:\ProgramData\Zidimi\Antivirus.</summary>
    public static string DataRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "Zidimi",
        "Antivirus");

    /// <summary>
    /// The folder the suite is installed in: C:\Program Files\Zidimi\Antivirus.
    /// The setup wizard unpacks the package here and the services run from here.
    /// The environment variable ZIDIMI_INSTALL_FOLDER points the installer somewhere else,
    /// which is what a test run on a machine without administrator rights uses.
    /// </summary>
    public static string InstallFolder
    {
        get
        {
            string? overridden = Environment.GetEnvironmentVariable("ZIDIMI_INSTALL_FOLDER");
            return string.IsNullOrWhiteSpace(overridden)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "Zidimi",
                    "Antivirus")
                : overridden;
        }
    }

    /// <summary>
    /// Where the updater puts a new version of the program. The files wait there until the
    /// installer puts them in place, so a running program is never replaced under its feet.
    /// </summary>
    public static string StagingFolder => Path.Combine(DataRoot, "staging");

    /// <summary>What the updater did the last time it ran.</summary>
    public static string UpdateStatusFile => Path.Combine(DataRoot, "update-status.json");

    /// <summary>The folder the running program was started from.</summary>
    public static string ProgramFolder => AppContext.BaseDirectory;

    /// <summary>
    /// The shell extension of Zidimi. It sits beside the other programs of the suite, so the
    /// service can find it without a path of its own.
    /// </summary>
    public static string ShellExtensionFile => Path.Combine(ProgramFolder, "ZidimiAVContextMenu.exe");
}
