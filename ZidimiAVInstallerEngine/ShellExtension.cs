using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security;

namespace ZidimiAVInstallerEngine;

/// <summary>
/// The keys the Windows shell needs to start the shell extension of Zidimi and to let it take
/// the open verb of the file types it watches.
///
/// The extension itself lives in the program folder of the suite and is found through
/// <see cref="ZidimiInstallerPaths.ShellExtensionFile"/>. The service writes these keys when the
/// scan-on-open layer is switched on or off, because only the service can write to the classes
/// of the machine; the installer writes the class of the extension when it installs the suite.
/// </summary>
public static class ShellExtension
{
    /// <summary>
    /// The class of the shell extension. The extension and this file have to name the same one,
    /// because the shell looks the class up in the registry before it starts the program.
    /// </summary>
    public const string ClassId = "{2C7A9E51-6B3D-4F8A-9E14-7D5C0B3A8F26}";

    /// <summary>The name of the extension under its class.</summary>
    public const string ProgId = "ZidimiAVContextMenu.ExplorerCommand";

    /// <summary>The name the shell shows for the extension.</summary>
    public const string FriendlyName = "Zidimi Antivirus";

    /// <summary>The verb the extension answers to in the context menu of the shell.</summary>
    public const string VerbName = "ZidimiAVScan";

    /// <summary>
    /// The file types the extension takes the open verb of. They are the ones that carry
    /// programs, scripts, archives and documents, because those are the files a user opens
    /// without looking at them first.
    /// </summary>
    public static readonly string[] WatchedExtensions =
    {
        ".exe", ".dll", ".scr", ".com", ".cpl", ".msi", ".msp", ".jar", ".lnk", ".reg",
        ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".hta",
        ".zip", ".rar", ".7z", ".iso", ".img",
        ".doc", ".docx", ".docm", ".xls", ".xlsx", ".xlsm", ".ppt", ".pptx", ".pdf", ".rtf"
    };

    /// <summary>
    /// Writes the class of the extension, so the shell can start it. The command is the
    /// program of the extension; it is started out of process, because Explorer cannot load a
    /// managed assembly of the current runtime into its own space.
    /// </summary>
    public static bool RegisterClass(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath)) return false;

        try
        {
            // The classes of the machine are written below the root of the classes, and not
            // below a key of the same name: that key does not exist.
            using RegistryKey classKey = Registry.ClassesRoot
                .CreateSubKey($@"CLSID\{ClassId}")!;

            classKey.SetValue(string.Empty, FriendlyName);
            classKey.SetValue("AppID", ClassId);

            using RegistryKey serverKey = classKey.CreateSubKey("LocalServer32")!;
            serverKey.SetValue(string.Empty, QuoteLocalServerPath(executablePath));

            using RegistryKey progIdKey = Registry.ClassesRoot
                .CreateSubKey(ProgId)!;

            progIdKey.SetValue(string.Empty, FriendlyName);
            progIdKey.SetValue("CLSID", ClassId);

            NotifyShell();
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>Quotes the path of the out-of-process COM server for the shell.</summary>
    private static string QuoteLocalServerPath(string path)
    {
        string value = path.Trim();
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            return value;
        }

        return '"' + value + '"';
    }

    /// <summary>Removes the class of the extension again.</summary>
    public static bool UnregisterClass()
    {
        try
        {
            Registry.ClassesRoot.DeleteSubKeyTree($@"CLSID\{ClassId}", false);
            Registry.ClassesRoot.DeleteSubKeyTree(ProgId, false);
            NotifyShell();
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>
    /// Gives the extension the open verb of the file types it watches, so a file is scanned
    /// before Windows hands it to the program that opens it.
    ///
    /// The key that is written is the "DelegateExecute" of the open command. The command
    /// itself is left alone, so the extension can always start the program that was going to
    /// open the file when the scan found nothing wrong.
    /// </summary>
    public static bool RegisterScanOnOpen()
    {
        int written = 0;

        try
        {
            foreach (string extension in WatchedExtensions)
            {
                if (WriteDelegateExecute($@".{extension}\shell\open\command")) written++;

                foreach (string progId in ProgramIdsOf(extension))
                {
                    if (WriteDelegateExecute($@"{progId}\shell\open\command")) written++;
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }

        NotifyShell();
        return written > 0;
    }

    /// <summary>
    /// Gives the open verb back to Windows. Only the keys that still point at the extension of
    /// Zidimi are touched, so a program that took the verb over in the meantime keeps it.
    /// </summary>
    public static bool UnregisterScanOnOpen()
    {
        try
        {
            foreach (string extension in WatchedExtensions)
            {
                RemoveDelegateExecute($@".{extension}\shell\open\command");

                foreach (string progId in ProgramIdsOf(extension))
                {
                    RemoveDelegateExecute($@"{progId}\shell\open\command");
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }

        NotifyShell();
        return true;
    }

    /// <summary>True when the extension of Zidimi holds the open verb of the watched types.</summary>
    public static bool IsScanOnOpenRegistered()
    {
        try
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(
                $@".{WatchedExtensions[0]}\shell\open\command");

            return key?.GetValue("DelegateExecute") as string == ClassId;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>The programs the shell knows for one file type.</summary>
    private static IReadOnlyList<string> ProgramIdsOf(string extension)
    {
        var names = new List<string>();

        // The default program of the file type is not necessarily listed in OpenWithProgids.
        try
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey($@".{extension}");
            string? defaultProgram = key?.GetValue(null) as string;
            if (!string.IsNullOrWhiteSpace(defaultProgram)) names.Add(defaultProgram);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            // A file type the user cannot read is simply skipped.
        }

        try
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(
                $@".{extension}\OpenWithProgids");

            if (key is null) return names;

            foreach (string name in key.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            // A file type the user cannot read is simply skipped.
        }

        return names;
    }

    /// <summary>Writes the key that hands the open verb to the extension.</summary>
    private static bool WriteDelegateExecute(string keyPath)
    {
        try
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(keyPath, writable: true);
            if (key is null) return false;

            // The command has to exist before the shell can delegate it.
            string? command = key.GetValue(string.Empty) as string;
            if (string.IsNullOrWhiteSpace(command)) return false;

            // Another shell extension may already own the open verb. Its registration is
            // never replaced by Zidimi.
            using (RegistryKey? existing = key.OpenSubKey("DelegateExecute"))
            {
                string? owner = existing?.GetValue(null) as string;
                if (!string.IsNullOrWhiteSpace(owner) &&
                    !string.Equals(owner, ClassId, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            using RegistryKey delegateKey = key.CreateSubKey("DelegateExecute")!;
            delegateKey.SetValue(string.Empty, ClassId);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            return false;
        }
    }

    /// <summary>Removes the key that hands the open verb to the extension.</summary>
    private static void RemoveDelegateExecute(string keyPath)
    {
        try
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(keyPath, writable: true);
            if (key is null) return;

            using RegistryKey? delegateKey = key.OpenSubKey("DelegateExecute", writable: true);
            if (delegateKey is null) return;

            if (delegateKey.GetValue(string.Empty) as string != ClassId) return;

            key.DeleteSubKey("DelegateExecute", false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            // The key stays as it is; the next try takes it away.
        }
    }

    /// <summary>Tells the shell that the file types of the machine changed.</summary>
    private static void NotifyShell()
    {
        try
        {
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch (DllNotFoundException)
        {
            // The shell is not there; the keys are written all the same.
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
