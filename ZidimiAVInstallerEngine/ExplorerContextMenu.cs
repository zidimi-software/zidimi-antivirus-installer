using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;

namespace ZidimiAVInstallerEngine;

/// <summary>
/// Owns the ZidimiAV menu in the right-click menu of Windows Explorer.
///
/// The menu is a native cascading menu: the shell shows one "ZidimiAV" entry for a file, a
/// folder or a drive, and the entry opens a small menu with the actions of the product.
///
/// The registration lives below the classes of the current user (HKCU\Software\Classes).
/// That way the Settings page can switch it on and off without administrator rights, and
/// an update of the program can repair the path of the commands without touching the
/// registration of the whole machine.
///
/// The switch uses the native "LegacyDisable" value of the shell: the entry stays in the
/// registry and only the value is added or removed, so switching it on again is immediate.
/// </summary>
public static class ExplorerContextMenu
{
    /// <summary>The text Explorer shows for the cascading menu.</summary>
    public const string MenuName = "ZidimiAV";

    /// <summary>The registry name of the cascading menu.</summary>
    public const string MenuVerb = "ZidimiAV";

    /// <summary>The value the shell uses to hide one static verb of the current user.</summary>
    private const string DisableValueName = "LegacyDisable";

    /// <summary>The key below the classes root that holds the menu of a file.</summary>
    private const string SharedMenuPath = @"ZidimiAV\ContextMenu";

    /// <summary>
    /// The key below the classes root that holds the menu of a folder and of a drive. It has
    /// no destructive action, because those items are not files.
    /// </summary>
    private const string DirectoryMenuPath = @"ZidimiAV.Directory\ContextMenu";

    /// <summary>
    /// The key of the menu that is shown when the user right-clicks the empty space of a
    /// folder. The shell gives that menu the folder as %V, not as %1, so it needs a menu and
    /// commands of its own.
    /// </summary>
    private const string BackgroundHostPath = @"Directory\Background\shell\ZidimiAV";

    /// <summary>The key of the reusable submenu of the empty space of a folder.</summary>
    private const string BackgroundMenuPath = @"ZidimiAV.Background\ContextMenu";

    /// <summary>The places Explorer looks for a file, a folder and a drive.</summary>
    private static readonly string[] HostPaths =
    {
        @"*\shell\ZidimiAV",
        @"Directory\shell\ZidimiAV",
        @"Drive\shell\ZidimiAV"
    };

    /// <summary>Every key the switch has to hide, including the empty space of a folder.</summary>
    private static readonly string[] AllHostPaths =
    {
        @"*\shell\ZidimiAV",
        @"Directory\shell\ZidimiAV",
        BackgroundHostPath,
        @"Drive\shell\ZidimiAV"
    };

    /// <summary>The flat menu that older builds of the installer wrote.</summary>
    private static readonly string[] LegacyHostPaths =
    {
        @"*\shell\ZidimiAVScan",
        @"Directory\shell\ZidimiAVScan"
    };

    /// <summary>
    /// True when the menu is written for the current user. The entry may still be hidden by
    /// the switch of the user.
    /// </summary>
    public static bool IsRegisteredForCurrentUser()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Classes\*\shell\ZidimiAV");

            return key?.GetValue("ExtendedSubCommandsKey") as string == SharedMenuPath;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// True when the user has switched the menu off.
    /// </summary>
    public static bool IsDisabledForCurrentUser()
    {
        try
        {
            foreach (string hostPath in AllHostPaths)
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Classes\" + hostPath);

                if (key?.GetValue(DisableValueName) is not null) return true;
            }

            return false;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// Shows or hides the menu for the current user. The change is visible in Explorer right
    /// away, because the shell is told that the verbs changed.
    /// </summary>
    /// <param name="enabled">True when the menu should be shown.</param>
    /// <param name="applicationPath">
    /// The Zidimi Antivirus executable the commands start. It is not needed when the menu is
    /// switched off.
    /// </param>
    /// <param name="text">
    /// The words the menu shows in the language of the user, or null for the words of the
    /// master language.
    /// </param>
    /// <returns>True when the registry now has the wanted state.</returns>
    public static bool ApplyForCurrentUser(
        bool enabled,
        string? applicationPath,
        ContextMenuText? text = null)
    {
        try
        {
            if (enabled)
            {
                if (!IsUsableApplicationPath(applicationPath)) return false;
                WriteFullRegistration(Registry.CurrentUser, applicationPath!, text ?? ContextMenuText.Default);
            }
            else
            {
                WriteDisableValue(Registry.CurrentUser);
            }

            NotifyShell();
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes the menu for the current user. The installer calls this so the menu is there
    /// right after the installation, and the program calls it at start-up so the path of the
    /// commands is always the one of the running program.
    /// </summary>
    /// <param name="applicationPath">The Zidimi Antivirus executable the commands start.</param>
    /// <param name="text">The words the menu shows, or null for the words of the master language.</param>
    /// <returns>True when the menu was written.</returns>
    public static bool RegisterForCurrentUser(string applicationPath, ContextMenuText? text = null)
        => ApplyForCurrentUser(enabled: true, applicationPath, text);

    /// <summary>
    /// Hides the menu for the current user without taking the registration away.
    /// </summary>
    public static bool DisableForCurrentUser() => ApplyForCurrentUser(enabled: false, applicationPath: null);

    /// <summary>
    /// Removes every registration of the menu: the one of the current user, the one of the
    /// machine that an older build may have written, and the flat menu of the old installer.
    /// This is what the uninstaller calls.
    /// </summary>
    public static bool UnregisterAll()
    {
        bool success = true;

        try
        {
            bool currentUserRemoved = RemoveFullRegistration(Registry.CurrentUser);
            bool machineRemoved = RemoveFullRegistration(Registry.LocalMachine);
            bool currentUserLegacyRemoved = RemoveLegacyEntries(Registry.CurrentUser);
            bool machineLegacyRemoved = RemoveLegacyEntries(Registry.LocalMachine);
            success = currentUserRemoved && machineRemoved && currentUserLegacyRemoved && machineLegacyRemoved;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            success = false;
        }

        NotifyShell();
        return success;
    }

    /// <summary>
    /// Removes the old flat "Scan with Zidimi" entries, so they cannot show up beside the
    /// new cascading menu.
    /// </summary>
    public static bool RemoveLegacyMachineEntries()
    {
        bool success = true;

        try
        {
            success = RemoveLegacyEntries(Registry.LocalMachine);
            success = RemoveLegacyEntries(Registry.CurrentUser) && success;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            success = false;
        }

        NotifyShell();
        return success;
    }

    /// <summary>
    /// Writes the host entries and the shared submenu below one classes root.
    /// </summary>
    private static void WriteFullRegistration(
        RegistryKey classesRoot,
        string applicationPath,
        ContextMenuText text)
    {
        using RegistryKey classes = classesRoot.CreateSubKey(@"Software\Classes")
            ?? throw new IOException("The classes key could not be opened.");

        // A file is the only item that can be shredded, so only its menu has that action.
        WriteHostEntries(classes, new[] { @"*\shell\ZidimiAV" }, SharedMenuPath, applicationPath);
        WriteCommands(classes, SharedMenuPath, applicationPath, text, "%1", includeShred: true);

        // A folder and a drive share the menu without the shred action.
        WriteHostEntries(
            classes,
            new[] { @"Directory\shell\ZidimiAV", @"Drive\shell\ZidimiAV" },
            DirectoryMenuPath,
            applicationPath);
        WriteCommands(classes, DirectoryMenuPath, applicationPath, text, "%1", includeShred: false);

        // The empty space of a folder hands the folder over as %V instead.
        WriteHostEntries(classes, new[] { BackgroundHostPath }, BackgroundMenuPath, applicationPath);
        WriteCommands(classes, BackgroundMenuPath, applicationPath, text, "%V", includeShred: false);
    }

    /// <summary>
    /// Writes the host entries that open one shared submenu.
    /// </summary>
    private static void WriteHostEntries(
        RegistryKey classes,
        string[] hostPaths,
        string sharedMenuPath,
        string applicationPath)
    {
        foreach (string hostPath in hostPaths)
        {
            using RegistryKey host = classes.CreateSubKey(hostPath)
                ?? throw new IOException("The context-menu key " + hostPath + " could not be created.");

            // The value that hides the verb is taken away, so the entry shows up again.
            host.DeleteValue(DisableValueName, throwOnMissingValue: false);
            host.SetValue("MUIVerb", MenuName, RegistryValueKind.String);
            host.SetValue("Icon", applicationPath + ",0", RegistryValueKind.String);
            host.SetValue("ExtendedSubCommandsKey", sharedMenuPath, RegistryValueKind.String);

            // The menu belongs with the other actions of the shell, below the default "Open".
            // Older builds put it on top of the menu; that value is taken away here.
            host.DeleteValue("Position", throwOnMissingValue: false);
        }
    }

    /// <summary>
    /// Writes the actions of one shared submenu. The token is what the shell replaces with
    /// the item the user picked: %1 for a file, a folder or a drive, %V for the empty space
    /// of a folder.
    /// </summary>
    private static void WriteCommands(
        RegistryKey classes,
        string sharedMenuPath,
        string applicationPath,
        ContextMenuText text,
        string pathToken,
        bool includeShred)
    {
        using RegistryKey sharedMenu = classes.CreateSubKey(sharedMenuPath)
            ?? throw new IOException("The shared context-menu key could not be created.");

        using RegistryKey shell = sharedMenu.CreateSubKey("Shell")
            ?? throw new IOException("The shared context-menu commands could not be created.");

        WriteCommand(
            shell,
            "Scan",
            text.Scan,
            applicationPath,
            "--scan",
            pathToken);

        WriteCommand(
            shell,
            "FileInformation",
            text.FileInformation,
            applicationPath,
            "--file-info",
            pathToken);

        if (includeShred)
        {
            WriteCommand(
                shell,
                "Shred",
                text.Shred,
                applicationPath,
                "--shred",
                pathToken);
        }

        WriteCommand(
            shell,
            "Open",
            text.Open,
            applicationPath,
            argument: null,
            pathToken: null);
    }

    /// <summary>
    /// Writes one action of the shared submenu.
    /// </summary>
    private static void WriteCommand(
        RegistryKey shell,
        string name,
        string label,
        string applicationPath,
        string? argument,
        string? pathToken)
    {
        using RegistryKey commandKey = shell.CreateSubKey(name)
            ?? throw new IOException("The context-menu action " + name + " could not be created.");

        commandKey.SetValue("MUIVerb", label, RegistryValueKind.String);
        commandKey.SetValue("Icon", applicationPath + ",0", RegistryValueKind.String);

        string command = "\"" + applicationPath + "\"";
        if (!string.IsNullOrWhiteSpace(argument))
        {
            command += " " + argument;
            if (!string.IsNullOrWhiteSpace(pathToken)) command += " \"" + pathToken + "\"";
        }

        using RegistryKey runKey = commandKey.CreateSubKey("command")
            ?? throw new IOException("The command of " + name + " could not be created.");

        runKey.SetValue(string.Empty, command, RegistryValueKind.String);
    }

    /// <summary>
    /// Writes the native value that hides the menu for the current user.
    /// </summary>
    private static void WriteDisableValue(RegistryKey classesRoot)
    {
        using RegistryKey classes = classesRoot.CreateSubKey(@"Software\Classes")
            ?? throw new IOException("The classes key could not be opened.");

        foreach (string hostPath in AllHostPaths)
        {
            using RegistryKey host = classes.CreateSubKey(hostPath)
                ?? throw new IOException("The context-menu key " + hostPath + " could not be created.");

            host.SetValue(DisableValueName, string.Empty, RegistryValueKind.String);
        }
    }

    /// <summary>
    /// Removes the host entries and the shared submenu from one classes root.
    /// </summary>
    private static bool RemoveFullRegistration(RegistryKey classesRoot)
    {
        bool success = true;

        foreach (string hostPath in AllHostPaths)
        {
            success = DeleteSubKeyTree(classesRoot, @"Software\Classes\" + hostPath) && success;
        }

        success = DeleteSubKeyTree(classesRoot, @"Software\Classes\" + SharedMenuPath) && success;
        success = DeleteSubKeyTree(classesRoot, @"Software\Classes\" + DirectoryMenuPath) && success;
        success = DeleteSubKeyTree(classesRoot, @"Software\Classes\" + BackgroundMenuPath) && success;
        return success;
    }

    /// <summary>
    /// Removes the flat menu of older builds, but only when it really belongs to Zidimi.
    /// </summary>
    private static bool RemoveLegacyEntries(RegistryKey classesRoot)
    {
        bool success = true;

        foreach (string hostPath in LegacyHostPaths)
        {
            string fullPath = @"Software\Classes\" + hostPath;

            try
            {
                using RegistryKey? key = classesRoot.OpenSubKey(fullPath);
                if (key is null) continue;

                string? label = key.GetValue("MUIVerb") as string ?? key.GetValue(string.Empty) as string;
                if (!string.Equals(label, "Scan with Zidimi", StringComparison.OrdinalIgnoreCase))
                    continue;

                classesRoot.DeleteSubKeyTree(fullPath, throwOnMissingSubKey: false);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
            {
                success = false;
            }
        }

        return success;
    }

    /// <summary>
    /// Deletes one registry subtree when it exists.
    /// </summary>
    private static bool DeleteSubKeyTree(RegistryKey root, string path)
    {
        try
        {
            root.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// True when the path can be used as the command of the menu.
    /// </summary>
    private static bool IsUsableApplicationPath(string? applicationPath)
        => !string.IsNullOrWhiteSpace(applicationPath) && File.Exists(applicationPath);

    /// <summary>
    /// Tells Explorer that the verbs of the shell changed.
    /// </summary>
    private static void NotifyShell()
    {
        try
        {
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}

/// <summary>
/// The words Explorer shows for the ZidimiAV menu and for each of its actions. The program
/// hands them over in the language of the user, so the menu speaks the same language as the
/// interface.
/// </summary>
/// <param name="Scan">The label of the action that scans the picked item.</param>
/// <param name="FileInformation">The label of the action that shows the information of the item.</param>
/// <param name="Shred">The label of the action that destroys a file for good.</param>
/// <param name="Open">The label of the action that opens Zidimi Antivirus.</param>
public sealed record ContextMenuText(
    string Scan,
    string FileInformation,
    string Shred,
    string Open)
{
    /// <summary>The words of the master language, used when no other words are given.</summary>
    public static ContextMenuText Default { get; } = new(
        "Scan for virus",
        "View file information",
        "Shred a file securely",
        "Open Zidimi Antivirus");
}
