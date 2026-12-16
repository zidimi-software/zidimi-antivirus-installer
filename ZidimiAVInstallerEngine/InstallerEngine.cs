using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Principal;
using System.Threading;

namespace ZidimiAVInstallerEngine;

/// <summary>How a line of the installation log is marked.</summary>
public enum InstallerLogLevel
{
    /// <summary>A stage of the installation, for example the name of a service.</summary>
    Step,
    /// <summary>An ordinary line of information.</summary>
    Info,
    /// <summary>Something that worked.</summary>
    Success,
    /// <summary>Something that did not work but does not stop the installation.</summary>
    Warning,
    /// <summary>Something that failed.</summary>
    Error
}

/// <summary>
/// Receives the lines of the installation. The graphical installer implements this interface
/// to show the log on screen, the command line version writes it to the console.
/// </summary>
public interface IInstallerLog
{
    /// <summary>One line of the installation log.</summary>
    void Write(InstallerLogLevel level, string message);

    /// <summary>
    /// The stage that is running and how far the whole operation is (0 to 1). The command
    /// line version does not need it, so the method has a default body.
    /// </summary>
    void Progress(string stage, double fraction) { }
}

/// <summary>What the installer has to do.</summary>
public sealed class InstallerOptions
{
    /// <summary>
    /// The services that are installed. An empty list means every service of the catalog,
    /// unless <see cref="InstallAllServicesWhenNoneSelected"/> says otherwise.
    /// </summary>
    public IReadOnlyList<string> ServiceIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// True when an empty service list means that every service should be installed. The
    /// command line installer uses this default; the wizard turns it off so that a person
    /// who switches every service off really gets no service.
    /// </summary>
    public bool InstallAllServicesWhenNoneSelected { get; init; } = true;

    /// <summary>Registers the shell extension that scans a file when it is opened.</summary>
    public bool RegisterShellExtension { get; init; } = true;

    /// <summary>
    /// Writes the right-click menu of Explorer for the person who is logged in. The menu lives
    /// below the classes of the current user, so the program can switch it on and off later
    /// without administrator rights.
    /// </summary>
    public bool RegisterExplorerMenu { get; init; } = true;

    /// <summary>Removes the old right-click entry of the flat installer.</summary>
    public bool RemoveLegacyMenuEntries { get; init; } = true;

    /// <summary>Starts the services right after they are registered.</summary>
    public bool StartServices { get; init; } = true;

    /// <summary>Registers the services to start automatically when Windows starts.</summary>
    public bool StartServicesWithWindows { get; init; } = true;

    /// <summary>Creates the shared data folder and gives the ordinary users write access.</summary>
    public bool CreateDataFolder { get; init; } = true;
}

/// <summary>What the installer did.</summary>
/// <param name="Success">True when nothing failed.</param>
/// <param name="Succeeded">How many services were installed or removed.</param>
/// <param name="Failed">How many services failed.</param>
/// <param name="Summary">A sentence that can be shown to the person using the computer.</param>
public sealed record InstallerOutcome(bool Success, int Succeeded, int Failed, string Summary)
{
    /// <summary>An outcome for an operation that did nothing.</summary>
    public static InstallerOutcome Empty { get; } = new(true, 0, 0, string.Empty);
}

/// <summary>The state of one service on this computer.</summary>
public sealed record InstallerServiceStatus(
    string ServiceId,
    string DisplayName,
    string Description,
    bool Installed,
    bool Running,
    int Pid);

/// <summary>One file the installer expects to find next to itself.</summary>
public sealed record InstallerFilePlan(string Name, string Path, bool Found, string Role);

/// <summary>Where the program files of the suite come from.</summary>
public enum InstallerSourceKind
{
    /// <summary>The program files sit next to the installer.</summary>
    Flat,

    /// <summary>The program files are in the package that sits next to the installer.</summary>
    Package,

    /// <summary>There are no program files at all.</summary>
    Missing
}

/// <summary>
/// Where the installer takes the program files of the suite from: either the folder it
/// runs in, or the package next to it that is unpacked into the install folder.
/// </summary>
public sealed record InstallerSource(InstallerSourceKind Kind, string Root, string PackagePath)
{
    /// <summary>The source that says: there is nothing to install.</summary>
    public static InstallerSource Missing { get; } = new(InstallerSourceKind.Missing, string.Empty, string.Empty);

    /// <summary>True when the program files were found.</summary>
    public bool Found => Kind != InstallerSourceKind.Missing;
}

/// <summary>
/// The part of the installation that does the real work. The command line program
/// (ZidimiAVKernelInstaller.exe) and the graphical setup wizard (ZidimiAVInstaller.exe) both
/// call this class, so both do exactly the same thing.
/// </summary>
public static class InstallerEngine
{
    /// <summary>Every service of the suite, in the order the installer registers them.</summary>
    public static IReadOnlyList<ZidimiServiceInfo> Services => ZidimiServiceCatalog.All;

    /// <summary>The folder that holds the shared data of the suite.</summary>
    public static string DataRoot => ZidimiInstallerPaths.DataRoot;

    /// <summary>The folder the suite is installed in: C:\Program Files\Zidimi\Antivirus.</summary>
    public static string InstallFolder => ZidimiInstallerPaths.InstallFolder;

    /// <summary>The name of the package that holds the program files of the suite.</summary>
    public const string PackageFileName = "ZidimiAVSuite.zip";

    /// <summary>The folder the installer is running from.</summary>
    public static string BaseDirectory => AppContext.BaseDirectory;

    /// <summary>True when the program runs with the rights of an administrator.</summary>
    public static bool IsAdministrator()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>
    /// Registers the chosen services, the right-click menu of Explorer and the shell extension.
    /// </summary>
    public static InstallerOutcome Install(InstallerOptions options, IInstallerLog log, CancellationToken token = default)
    {
        string baseDir = BaseDirectory;
        log.Write(InstallerLogLevel.Step, "Service installer");
        log.Write(InstallerLogLevel.Info, "Installer folder: " + baseDir);

        int failed = 0;
        int installed = 0;

        if (options.CreateDataFolder)
        {
            EnsureDataFolder(log);
        }

        // The program files are either next to this program or in the package next to it.
        InstallerSource source = DetermineSource(baseDir);
        if (!source.Found)
        {
            log.Write(InstallerLogLevel.Error, "The program files of the suite were not found.");
            log.Write(InstallerLogLevel.Info, "looked next to: " + baseDir);
            log.Write(InstallerLogLevel.Info, "expected package: " + Path.Combine(baseDir, PackageFileName));
            return new InstallerOutcome(false, 0, 1, "The program files were not found.");
        }

        // From here on the program files are in this folder.
        string programFolder = source.Root;
        if (source.Kind == InstallerSourceKind.Package)
        {
            // The package is unpacked into the install folder. A running service holds its
            // own file, so the services are stopped before the files are written.
            log.Progress("package", 0.02);
            log.Write(InstallerLogLevel.Step, "Program files");
            log.Write(InstallerLogLevel.Info, "Package: " + source.PackagePath);

            if (!StopInstalledServices(log))
            {
                log.Write(InstallerLogLevel.Error, "The services did not stop, so the program files were left untouched.");
                return new InstallerOutcome(false, 0, 1, "The services did not stop.");
            }

            if (!UnpackPackage(source.PackagePath, programFolder, log, out int unpacked, out string? unpackError))
            {
                log.Write(InstallerLogLevel.Error, "The package could not be unpacked: " + unpackError);
                return new InstallerOutcome(false, 0, 1, "The package could not be unpacked.");
            }

            log.Write(InstallerLogLevel.Success, unpacked + " file(s) written to " + programFolder);
        }

        List<ZidimiServiceInfo> services = SelectedServices(options);
        log.Progress("services", 0.05);

        for (int index = 0; index < services.Count; index++)
        {
            if (token.IsCancellationRequested)
            {
                log.Write(InstallerLogLevel.Warning, "The installation was cancelled.");
                return new InstallerOutcome(false, installed, failed, "Cancelled");
            }

            ZidimiServiceInfo svc = services[index];
            double fraction = 0.1 + (0.7 * (index + 1) / Math.Max(1, services.Count));
            log.Progress(svc.DisplayName, fraction);
            log.Write(InstallerLogLevel.Step, svc.DisplayName);

            string? exePath = ResolveExecutable(programFolder, svc);
            if (exePath is null)
            {
                log.Write(InstallerLogLevel.Error, "Service binary not found: " + svc.ExeName);
                foreach (string root in SearchRoots(programFolder))
                    log.Write(InstallerLogLevel.Info, "looked in: " + root);
                log.Write(InstallerLogLevel.Info, "Build the solution first: dotnet build ZidimiAV.sln -c Debug");
                failed++;
                continue;
            }

            if (InstallService(svc, exePath, log, options.StartServices, options.StartServicesWithWindows) != 0) failed++;
            else installed++;
        }

        if (options.RemoveLegacyMenuEntries)
        {
            log.Progress("context menu", 0.85);
            log.Write(InstallerLogLevel.Step, "Explorer context menu");
            if (ExplorerContextMenu.RemoveLegacyMachineEntries())
                log.Write(InstallerLogLevel.Success, "The old right-click entry was removed.");
            else
                log.Write(InstallerLogLevel.Warning, "The old right-click entry could not be removed.");
        }

        if (options.RegisterExplorerMenu)
        {
            string? application = ResolveApplication(programFolder);
            if (application is null)
            {
                log.Write(InstallerLogLevel.Error, "ZidimiAVGui.exe was not found, so the right-click menu was not written.");
                failed++;
            }
            else if (ExplorerContextMenu.RegisterForCurrentUser(application))
            {
                log.Write(InstallerLogLevel.Success, "The right-click menu of Explorer is in place.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error, "The right-click menu of Explorer could not be written.");
                failed++;
            }
        }

        if (options.RegisterShellExtension)
        {
            log.Progress("shell extension", 0.92);
            log.Write(InstallerLogLevel.Step, "Shell extension");
            string? shellExe = ResolveShellExtension(programFolder);
            if (shellExe is null)
            {
                log.Write(InstallerLogLevel.Error, "The shell extension was not found next to this installer.");
                failed++;
            }
            else if (ShellExtension.RegisterClass(shellExe))
            {
                log.Write(InstallerLogLevel.Success, "The shell extension is registered.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error, "The shell extension could not be registered.");
                failed++;
            }
        }

        log.Progress("done", 1.0);

        if (failed == 0)
        {
            string summary = installed + " of " + services.Count + " services installed.";
            log.Write(InstallerLogLevel.Success, summary);
            return new InstallerOutcome(true, installed, failed, summary);
        }

        string failedSummary = failed + " failed, " + installed + " of " + services.Count + " installed.";
        log.Write(InstallerLogLevel.Error, failedSummary);
        return new InstallerOutcome(false, installed, failed, failedSummary);
    }

    /// <summary>Removes every service, the right-click menu and the shell extension.</summary>
    public static InstallerOutcome Uninstall(IInstallerLog log, CancellationToken token = default, bool removeProgramFiles = true)
    {
        log.Write(InstallerLogLevel.Step, "Service uninstaller");

        List<ZidimiServiceInfo> services = new List<ZidimiServiceInfo>(Services);
        services.Reverse();
        int failed = 0;
        int removed = 0;

        for (int index = 0; index < services.Count; index++)
        {
            if (token.IsCancellationRequested)
            {
                log.Write(InstallerLogLevel.Warning, "The removal was cancelled.");
                return new InstallerOutcome(false, removed, failed, "Cancelled");
            }

            ZidimiServiceInfo svc = services[index];
            log.Progress(svc.DisplayName, 0.1 + (0.7 * (index + 1) / Math.Max(1, services.Count)));
            log.Write(InstallerLogLevel.Step, svc.DisplayName);
            if (UninstallService(svc, log) != 0) failed++;
            else removed++;
        }

        log.Progress("context menu", 0.9);
        log.Write(InstallerLogLevel.Step, "Explorer context menu");

        bool menuRemoved = ExplorerContextMenu.UnregisterAll();
        log.Write(menuRemoved ? InstallerLogLevel.Success : InstallerLogLevel.Error,
            menuRemoved
                ? "The right-click menu was removed."
                : "The right-click menu could not be removed.");
        if (!menuRemoved) failed++;

        bool openHandlersRemoved = ShellExtension.UnregisterScanOnOpen();
        log.Write(openHandlersRemoved ? InstallerLogLevel.Success : InstallerLogLevel.Error,
            openHandlersRemoved
                ? "The scan-on-open handlers were removed."
                : "The scan-on-open handlers could not be removed.");
        if (!openHandlersRemoved) failed++;

        bool shellRemoved = ShellExtension.UnregisterClass();
        log.Write(shellRemoved ? InstallerLogLevel.Success : InstallerLogLevel.Error,
            shellRemoved
                ? "The shell extension was removed."
                : "The shell extension could not be removed.");
        if (!shellRemoved) failed++;

        if (removeProgramFiles && !RemoveProgramFiles(log))
        {
            failed++;
        }

        log.Progress("done", 1.0);

        if (failed == 0)
        {
            log.Write(InstallerLogLevel.Success, "Every service is uninstalled.");
            return new InstallerOutcome(true, removed, failed, "Every service is uninstalled.");
        }

        log.Write(InstallerLogLevel.Error, failed + " operation(s) could not be completed.");
        return new InstallerOutcome(false, removed, failed, failed + " operation(s) could not be completed.");
    }

    /// <summary>Starts every service of the suite.</summary>
    public static InstallerOutcome StartAll(IInstallerLog log, CancellationToken token = default)
    {
        log.Write(InstallerLogLevel.Step, "Starting every Zidimi service");
        int failed = 0;

        List<ZidimiServiceInfo> services = new List<ZidimiServiceInfo>(Services);
        for (int index = 0; index < services.Count; index++)
        {
            if (token.IsCancellationRequested)
            {
                log.Write(InstallerLogLevel.Warning, "The start was cancelled.");
                return new InstallerOutcome(false, index, services.Count - index, "Cancelled");
            }

            ZidimiServiceInfo svc = services[index];
            log.Progress(svc.DisplayName, 0.1 + (0.8 * (index + 1) / Math.Max(1, services.Count)));
            var (ok, output) = RunSc("start", svc.ServiceId);
            if (IsServiceRunning(svc.ServiceId) || (ok && WaitForServiceRunning(svc.ServiceId)))
            {
                log.Write(InstallerLogLevel.Success, svc.DisplayName + " is running.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error, svc.DisplayName + " did not start: " + output.Trim());
                failed++;
            }
        }

        log.Progress("done", 1.0);
        return new InstallerOutcome(failed == 0, services.Count - failed, failed,
            failed == 0 ? "Every service is running." : failed + " service(s) did not start.");
    }

    /// <summary>Stops every service of the suite.</summary>
    public static InstallerOutcome StopAll(IInstallerLog log, CancellationToken token = default)
    {
        log.Write(InstallerLogLevel.Step, "Stopping every Zidimi service");
        int failed = 0;

        List<ZidimiServiceInfo> services = new List<ZidimiServiceInfo>(Services);
        services.Reverse();
        for (int index = 0; index < services.Count; index++)
        {
            if (token.IsCancellationRequested)
            {
                log.Write(InstallerLogLevel.Warning, "The stop was cancelled.");
                return new InstallerOutcome(false, index, services.Count - index, "Cancelled");
            }

            ZidimiServiceInfo svc = services[index];
            log.Progress(svc.DisplayName, 0.1 + (0.8 * (index + 1) / Math.Max(1, services.Count)));
            RunSc("stop", svc.ServiceId);
            if (WaitForServiceStopped(svc.ServiceId))
            {
                log.Write(InstallerLogLevel.Success, svc.DisplayName + " is stopped.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error, svc.DisplayName + " did not stop.");
                failed++;
            }
        }

        log.Progress("done", 1.0);
        return new InstallerOutcome(failed == 0, services.Count - failed, failed,
            failed == 0 ? "Every service is stopped." : failed + " service(s) did not stop.");
    }

    /// <summary>Reads the state of every service from the service control manager.</summary>
    public static IReadOnlyList<InstallerServiceStatus> GetStatus()
    {
        var result = new List<InstallerServiceStatus>();

        foreach (ZidimiServiceInfo svc in Services)
        {
            bool installed = ServiceExists(svc.ServiceId);
            bool running = installed && IsServiceRunning(svc.ServiceId);
            int pid = running ? GetServicePid(svc.ServiceId) : -1;

            result.Add(new InstallerServiceStatus(svc.ServiceId, svc.DisplayName, svc.Description, installed, running, pid));
        }

        return result;
    }

    /// <summary>
    /// Shows where the files of the services are taken from. Changes nothing.
    /// </summary>
    public static IReadOnlyList<InstallerFilePlan> PlanFiles(string? baseDir = null)
    {
        string folder = baseDir ?? BaseDirectory;
        var plan = new List<InstallerFilePlan>();

        InstallerSource source = DetermineSource(folder);

        if (source.Kind == InstallerSourceKind.Package)
        {
            // The files are in the package. They are put in the install folder when the
            // installation starts, so that is where they will be.
            HashSet<string> entries = PackageEntries(source.PackagePath);

            foreach (ZidimiServiceInfo svc in Services)
            {
                plan.Add(new InstallerFilePlan(
                    svc.ExeName,
                    Path.Combine(source.Root, svc.ExeName),
                    entries.Contains(svc.ExeName),
                    svc.DisplayName));
            }

            plan.Add(new InstallerFilePlan(
                "ZidimiAVContextMenu.exe",
                Path.Combine(source.Root, "ZidimiAVContextMenu.exe"),
                entries.Contains("ZidimiAVContextMenu.exe"),
                "Explorer shell extension"));

            plan.Add(new InstallerFilePlan(
                "ZidimiAVGui.exe",
                Path.Combine(source.Root, "ZidimiAVGui.exe"),
                entries.Contains("ZidimiAVGui.exe"),
                "The window of the suite"));

            return plan;
        }

        foreach (ZidimiServiceInfo svc in Services)
        {
            string? exe = ResolveExecutable(folder, svc);
            plan.Add(new InstallerFilePlan(svc.ExeName, exe ?? string.Empty, exe is not null, svc.DisplayName));
        }

        string? shell = ResolveShellExtension(folder);
        plan.Add(new InstallerFilePlan("ZidimiAVContextMenu.exe", shell ?? string.Empty, shell is not null, "Explorer shell extension"));

        string? application = ResolveApplication(folder);
        plan.Add(new InstallerFilePlan("ZidimiAVGui.exe", application ?? string.Empty, application is not null, "The window of the suite"));

        return plan;
    }

    /// <summary>
    /// Puts the program files of a new release in place. The updater downloads them into the
    /// staging folder; this copies them over the installed ones and starts the services again,
    /// so the new version really runs.
    /// </summary>
    public static int ApplyStagedUpdate(IInstallerLog log)
    {
        log.Write(InstallerLogLevel.Step, "Software update");
        string baseDir = Directory.Exists(InstallFolder) ? InstallFolder : BaseDirectory;
        log.Write(InstallerLogLevel.Info, "Install folder: " + baseDir);

        StagedUpdateState state = StagedUpdateState.Load();
        string? version = state.PendingSoftwareVersion;

        if (string.IsNullOrWhiteSpace(version))
        {
            log.Write(InstallerLogLevel.Info, "No new version is waiting in the staging folder.");
            return 0;
        }

        if (!IsSafeVersionName(version))
        {
            log.Write(InstallerLogLevel.Error, "The pending version name is not safe, so the update was not applied.");
            return 1;
        }

        string staged = Path.Combine(ZidimiInstallerPaths.StagingFolder, "software", version);
        if (!Directory.Exists(staged))
        {
            log.Write(InstallerLogLevel.Error, "The staged files of version " + version + " are not there.");
            return 1;
        }

        string[] files = Directory.GetFiles(staged);
        if (files.Length == 0)
        {
            log.Write(InstallerLogLevel.Error, "The staging folder is empty.");
            return 1;
        }

        log.Write(InstallerLogLevel.Step, "Services");
        StopAll(log);

        int copied = 0;
        int failed = 0;

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            string target = Path.Combine(baseDir, name);

            try
            {
                File.Copy(file, target, overwrite: true);
                copied++;
                log.Write(InstallerLogLevel.Success, "updated " + name);
            }
            catch (Exception ex)
            {
                failed++;
                log.Write(InstallerLogLevel.Error, "could not update " + name + ": " + ex.Message);
            }
        }

        log.Write(InstallerLogLevel.Step, "Services");
        InstallerOutcome startOutcome = StartAll(log);
        if (!startOutcome.Success) failed++;

        log.Progress("done", 1.0);
        log.Write(failed == 0 ? InstallerLogLevel.Success : InstallerLogLevel.Error,
            copied + " file(s) updated, " + failed + " failed.");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>
    /// True when a version can be used as one folder name. A version comes from a status file
    /// that an ordinary user can change, so a path such as "..\..\other" must never be
    /// accepted here.
    /// </summary>
    static bool IsSafeVersionName(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return false;
        if (version is "." or "..") return false;

        foreach (char character in version)
        {
            if (!char.IsLetterOrDigit(character) && character is not ('.' or '-' or '_'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The services the caller asked for, or every service when nothing was chosen.</summary>
    static List<ZidimiServiceInfo> SelectedServices(InstallerOptions options)
    {
        if (options.ServiceIds.Count == 0)
        {
            return options.InstallAllServicesWhenNoneSelected
                ? new List<ZidimiServiceInfo>(Services)
                : new List<ZidimiServiceInfo>();
        }

        var chosen = new List<ZidimiServiceInfo>();
        foreach (ZidimiServiceInfo svc in Services)
        {
            foreach (string id in options.ServiceIds)
            {
                if (string.Equals(id, svc.ServiceId, StringComparison.OrdinalIgnoreCase))
                {
                    chosen.Add(svc);
                    break;
                }
            }
        }
        return chosen;
    }

    /// <summary>
    /// Creates C:\ProgramData\Zidimi\Antivirus and lets an ordinary user write in it. Everything the
    /// suite saves lives there, and it is written both by the services (LocalSystem) and by the
    /// window (the person using the machine), so the folder is prepared once, here.
    /// </summary>
    static void EnsureDataFolder(IInstallerLog log)
    {
        string root = ZidimiInstallerPaths.DataRoot;
        try
        {
            Directory.CreateDirectory(root);
        }
        catch (Exception ex)
        {
            log.Write(InstallerLogLevel.Warning, "Could not create " + root + ": " + ex.Message);
            return;
        }

        // S-1-5-32-545 is BUILTIN\Users. The SID is used instead of the name so the command works
        // on a machine whose display language is not English.
        var acl = RunTool("icacls.exe", root, "/grant", "*S-1-5-32-545:(OI)(CI)M");
        if (acl.Ok) log.Write(InstallerLogLevel.Success, "Data folder: " + root);
        else log.Write(InstallerLogLevel.Warning, "Could not set the permissions of " + root + ": " + acl.Output);
    }

    /// <summary>Registers one service and starts it.</summary>
    static int InstallService(
        ZidimiServiceInfo svc,
        string exePath,
        IInstallerLog log,
        bool start,
        bool startWithWindows)
    {
        if (ServiceExists(svc.ServiceId))
        {
            log.Write(InstallerLogLevel.Info, "Stopping the old service...");
            RunSc("stop", svc.ServiceId);

            // The service is given time to stop, so that its files can be written.
            if (!WaitForServiceStopped(svc.ServiceId))
            {
                log.Write(InstallerLogLevel.Error, "The old service did not stop, so its registration was left alone.");
                return 1;
            }

            log.Write(InstallerLogLevel.Info, "Deleting the old registration...");
            RunSc("delete", svc.ServiceId);

            DateTime deadline = DateTime.Now.AddSeconds(20);
            while (DateTime.Now < deadline)
            {
                if (!ServiceExists(svc.ServiceId)) break;
                Thread.Sleep(500);
            }
        }

        log.Write(InstallerLogLevel.Info, "Registering the service...");
        var (ok, output) = CreateService(svc, exePath, startWithWindows);

        if (!ok)
        {
            log.Write(InstallerLogLevel.Error, "Registration failed: " + output.Trim());
            return 1;
        }

        var (descriptionOk, descriptionOutput) = RunSc("description", svc.ServiceId, ScValue(svc.Description));
        if (!descriptionOk)
        {
            log.Write(InstallerLogLevel.Warning, "The description was not set: " + descriptionOutput.Trim());
        }

        // The arguments of "sc failure" have no spaces, so ArgumentList leaves them as they are.
        RunSc("failure", svc.ServiceId, "reset=", "86400", "actions=", "restart/60000/restart/60000/restart/60000");

        log.Write(InstallerLogLevel.Success, "Registered as " + svc.ServiceId);
        log.Write(InstallerLogLevel.Info, "Binary: " + exePath);

        if (start)
        {
            log.Write(InstallerLogLevel.Info, "Starting the service...");
            var (startOk, startOutput) = RunSc("start", svc.ServiceId);
            if (startOk && WaitForServiceRunning(svc.ServiceId))
            {
                log.Write(InstallerLogLevel.Success, "The service is running.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error,
                    "The service did not start: " + (startOutput.Trim().Length > 0 ? startOutput.Trim() : "the service did not reach the running state."));
                return 1;
            }
        }

        return 0;
    }

    /// <summary>
    /// Registers the service. The binary path is given last, because that is the only order
    /// every version of sc.exe understands.
    /// </summary>
    static (bool Ok, string Output) CreateService(ZidimiServiceInfo svc, string exePath, bool startWithWindows)
    {
        string[] arguments =
        {
            "create", svc.ServiceId,
            "type=", "own",
            "start=", startWithWindows ? "auto" : "demand",
            "error=", "normal",
            "DisplayName=", ScValue(svc.DisplayName),
            "obj=", "LocalSystem",
            "binPath=", ScImagePath(exePath)
        };

        (bool ok, string output) = RunSc(arguments);

        // The old registration can still be held by the service control manager for a short
        // time after it was deleted. The name is taken again once the hold is gone.
        for (int attempt = 0; attempt < 10 && !ok && IsMarkedForDeletion(output); attempt++)
        {
            Thread.Sleep(1000);
            (ok, output) = RunSc(arguments);
        }

        return (ok, output);
    }

    static bool IsMarkedForDeletion(string output)
        => output.Contains("1072") ||
           output.Contains("marked for deletion", StringComparison.OrdinalIgnoreCase);

    /// <summary>Removes one service from the service control manager.</summary>
    static int UninstallService(ZidimiServiceInfo svc, IInstallerLog log)
    {
        if (!ServiceExists(svc.ServiceId))
        {
            log.Write(InstallerLogLevel.Info, svc.ServiceId + " is not installed.");
            return 0;
        }

        log.Write(InstallerLogLevel.Info, "Stopping the service...");
        RunSc("stop", svc.ServiceId);
        if (!WaitForServiceStopped(svc.ServiceId))
        {
            log.Write(InstallerLogLevel.Error, "The service did not stop, so it was not removed.");
            return 1;
        }

        log.Write(InstallerLogLevel.Info, "Deleting the registration...");
        var (ok, output) = RunSc("delete", svc.ServiceId);
        if (!ok)
        {
            log.Write(InstallerLogLevel.Error, "Could not remove " + svc.ServiceId + ": " + output.Trim());
            return 1;
        }

        DateTime deadline = DateTime.Now.AddSeconds(20);
        while (ServiceExists(svc.ServiceId) && DateTime.Now < deadline)
        {
            Thread.Sleep(500);
        }

        if (ServiceExists(svc.ServiceId))
        {
            log.Write(InstallerLogLevel.Error, "The service is still marked for deletion.");
            return 1;
        }

        log.Write(InstallerLogLevel.Success, "Removed " + svc.ServiceId);
        return 0;
    }

    /// <summary>
    /// True when the service control manager knows the service. The question is asked with
    /// sc.exe, so a service that does not exist is a normal answer and not an error.
    /// </summary>
    static bool ServiceExists(string serviceName)
    {
        var (ok, _) = RunSc("query", serviceName);
        return ok;
    }

    /// <summary>True when the service control manager says that the service is running.</summary>
    static bool IsServiceRunning(string serviceName)
        => TryGetServiceStateCode(serviceName, out int stateCode) && stateCode == 4;

    /// <summary>Reads the numeric state of a service from sc.exe.</summary>
    static bool TryGetServiceStateCode(string serviceName, out int stateCode)
    {
        stateCode = 0;
        var (ok, output) = RunSc("query", serviceName);
        if (!ok) return false;

        foreach (string line in output.Split('\n'))
        {
            int separator = line.IndexOf(':');
            if (separator < 0) continue;
            if (!line[..separator].Trim().Equals("STATE", StringComparison.OrdinalIgnoreCase)) continue;

            string value = line[(separator + 1)..].Trim();
            int space = value.IndexOf(' ');
            if (space > 0) value = value[..space];
            return int.TryParse(value, out stateCode);
        }

        return false;
    }

    /// <summary>Waits until a service is stopped or has gone from the service manager.</summary>
    static bool WaitForServiceStopped(string serviceName, int timeoutSeconds = 20)
    {
        DateTime deadline = DateTime.Now.AddSeconds(timeoutSeconds);
        do
        {
            if (TryGetServiceStateCode(serviceName, out int stateCode))
            {
                if (stateCode == 1) return true;
            }
            else if (!ServiceExists(serviceName))
            {
                return true;
            }

            Thread.Sleep(500);
        }
        while (DateTime.Now < deadline);

        return false;
    }

    /// <summary>Waits until a service reports that it is running.</summary>
    static bool WaitForServiceRunning(string serviceName, int timeoutSeconds = 20)
    {
        DateTime deadline = DateTime.Now.AddSeconds(timeoutSeconds);
        do
        {
            if (TryGetServiceStateCode(serviceName, out int stateCode) && stateCode == 4) return true;
            Thread.Sleep(500);
        }
        while (DateTime.Now < deadline);

        return false;
    }

    static int GetServicePid(string serviceName)
    {
        var (ok, output) = RunSc("queryex", serviceName);
        if (!ok) return -1;

        foreach (string line in output.Split('\n'))
        {
            if (!line.Contains("PID", StringComparison.OrdinalIgnoreCase)) continue;

            string[] parts = line.Split(':');
            if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out int pid)) return pid;
        }

        return -1;
    }

    /// <summary>
    /// Finds the executable of the window of the suite. The right-click menu of Explorer starts
    /// this program, so it has to be the one that was installed.
    /// </summary>
    static string? ResolveApplication(string baseDir)
    {
        foreach (string root in SearchRoots(baseDir))
        {
            string flat = Path.Combine(root, "ZidimiAVGui.exe");
            if (File.Exists(flat)) return flat;
        }

        return null;
    }

    /// <summary>Finds the shell extension in the folders that hold the services.</summary>
    static string? ResolveShellExtension(string baseDir)
    {
        foreach (string root in SearchRoots(baseDir))
        {
            string flat = Path.Combine(root, "ZidimiAVContextMenu.exe");
            if (File.Exists(flat)) return flat;
        }

        return null;
    }

    static (bool Ok, string Output) RunSc(params string[] args) => RunTool("sc.exe", args);

    static (bool Ok, string Output) RunTool(string exe, params string[] args)
    {
        var startInfo = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (string arg in args) startInfo.ArgumentList.Add(arg);

        try
        {
            using Process? process = Process.Start(startInfo);
            if (process is null) return (false, exe + " could not be started");

            // Both streams have to be read at the same time. Reading one of them until the
            // end while the other one waits for space blocks the tool forever.
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(15000))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return (false, exe + " did not answer within 15 seconds");
            }

            Task.WhenAll(stdout, stderr).GetAwaiter().GetResult();
            string output = (stdout.Result + stderr.Result).Trim();
            return (process.ExitCode == 0, output);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Prepares a value that is handed over to sc.exe. ProcessStartInfo.ArgumentList quotes a
    /// value that contains a space, so a value that is quoted here as well reaches sc.exe with
    /// the quote characters still inside it and ends up in the registry that way.
    /// </summary>
    static string ScValue(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            return value.Substring(1, value.Length - 2);

        return value;
    }

    /// <summary>
    /// The image path of a service needs its own quotes: without them the service control
    /// manager cuts the path at the first space and the service cannot be started.
    /// </summary>
    static string ScImagePath(string exePath) => "\"" + ScValue(exePath) + "\"";

    /// <summary>
    /// Finds the executable of a service. The build output is used first: every project
    /// writes its files into the same folder (bin\debug or bin\release), so the service
    /// sits right next to this program. The folders of a publish run are only a fallback.
    /// </summary>
    static string? ResolveExecutable(string baseDir, ZidimiServiceInfo svc)
    {
        foreach (string root in SearchRoots(baseDir))
        {
            string flat = Path.Combine(root, svc.ExeName);
            if (File.Exists(flat)) return flat;

            string nested = Path.Combine(root, svc.ExecutableName, svc.ExeName);
            if (File.Exists(nested)) return nested;
        }

        return null;
    }

    /// <summary>The folders that are searched for the executables of the services.</summary>
    static List<string> SearchRoots(string baseDir)
    {
        var roots = new List<string>();

        void Add(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;

            string full;
            try { full = Path.GetFullPath(path); }
            catch { return; }

            full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (full.Length == 0) full = Path.GetPathRoot(full)!;

            if (!roots.Contains(full, StringComparer.OrdinalIgnoreCase)) roots.Add(full);
        }

        Add(baseDir);

        string? parent = Path.GetDirectoryName(baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (parent is not null && Path.GetFileName(parent).Equals("bin", StringComparison.OrdinalIgnoreCase))
        {
            Add(Path.Combine(parent, "debug"));
            Add(Path.Combine(parent, "release"));
        }

        string? solutionRoot = FindSolutionRoot(baseDir);
        if (solutionRoot is not null) Add(Path.Combine(solutionRoot, "publish"));

        return roots;
    }

    /// <summary>
    /// Finds the program files of the suite. They are either next to this program (that is
    /// how the command line installer of the suite finds them) or in the package that sits
    /// next to it and is unpacked into the install folder.
    /// </summary>
    public static InstallerSource DetermineSource(string? baseDir = null)
    {
        string folder = baseDir ?? BaseDirectory;

        bool flat = Services.All(svc => File.Exists(Path.Combine(folder, svc.ExeName)));
        if (flat) return new InstallerSource(InstallerSourceKind.Flat, folder, string.Empty);

        string? package = FindPackage(folder);
        if (package is not null) return new InstallerSource(InstallerSourceKind.Package, InstallFolder, package);

        return InstallerSource.Missing;
    }

    /// <summary>Finds the package with the program files next to the installer.</summary>
    static string? FindPackage(string folder)
    {
        string exact = Path.Combine(folder, PackageFileName);
        if (File.Exists(exact)) return exact;

        try
        {
            string[] packages = Directory.GetFiles(folder, "ZidimiAVSuite*.zip", SearchOption.TopDirectoryOnly);
            Array.Sort(packages, StringComparer.OrdinalIgnoreCase);
            return packages.Length > 0 ? packages[0] : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The names of the files the package holds.</summary>
    static HashSet<string> PackageEntries(string packagePath)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using ZipArchive archive = ZipFile.OpenRead(packagePath);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                names.Add(Path.GetFileName(entry.FullName));
            }
        }
        catch
        {
            // A package that cannot be opened is reported later, when it is unpacked.
        }
        return names;
    }

    /// <summary>
    /// Writes the files of the package into the install folder. A file that points outside
    /// of that folder is refused: a package is an archive that comes from outside, and it
    /// must never be able to write anywhere else on the disk.
    /// </summary>
    static bool UnpackPackage(string packagePath, string targetFolder, IInstallerLog log, out int written, out string error)
    {
        written = 0;
        error = string.Empty;

        try
        {
            string root = Path.GetFullPath(targetFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                          + Path.DirectorySeparatorChar;
            Directory.CreateDirectory(root);

            using ZipArchive archive = ZipFile.OpenRead(packagePath);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal) ||
                    entry.FullName.EndsWith("\\", StringComparison.Ordinal))
                {
                    continue;
                }

                string destination = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    error = "the package holds a file outside of the install folder: " + entry.FullName;
                    return false;
                }

                string? folder = Path.GetDirectoryName(destination);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

                entry.ExtractToFile(destination, overwrite: true);
                written++;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Stops the services that are running, so that their files can be written.</summary>
    static bool StopInstalledServices(IInstallerLog log)
    {
        bool allStopped = true;

        foreach (ZidimiServiceInfo svc in Services)
        {
            if (!ServiceExists(svc.ServiceId)) continue;
            log.Write(InstallerLogLevel.Info, "Stopping " + svc.DisplayName + "...");
            RunSc("stop", svc.ServiceId);

            if (WaitForServiceStopped(svc.ServiceId))
            {
                log.Write(InstallerLogLevel.Success, svc.DisplayName + " is stopped.");
            }
            else
            {
                log.Write(InstallerLogLevel.Error, svc.DisplayName + " did not stop.");
                allStopped = false;
            }
        }

        return allStopped;
    }

    /// <summary>
    /// Removes the program files of the install folder. The shared data folder is kept:
    /// the settings, the quarantine and the signatures belong to the person, not to the
    /// program.
    /// </summary>
    static bool RemoveProgramFiles(IInstallerLog log)
    {
        string folder = InstallFolder;
        if (!Directory.Exists(folder)) return true;

        log.Write(InstallerLogLevel.Step, "Program files");
        log.Write(InstallerLogLevel.Info, folder);

        int removed = 0;
        int failed = 0;

        string[] files;
        try
        {
            files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
        }
        catch (Exception ex)
        {
            log.Write(InstallerLogLevel.Error, "The folder could not be read: " + ex.Message);
            return false;
        }

        foreach (string file in files)
        {
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
                removed++;
            }
            catch (Exception ex)
            {
                failed++;
                log.Write(InstallerLogLevel.Warning, "could not remove " + Path.GetFileName(file) + ": " + ex.Message);
            }
        }

        // The empty folders go too. The folder of the program itself stays.
        string[] folders = Directory.GetDirectories(folder, "*", SearchOption.AllDirectories);
        Array.Sort(folders, (a, b) => b.Length.CompareTo(a.Length));
        foreach (string child in folders)
        {
            try { Directory.Delete(child); }
            catch { }
        }

        if (failed == 0)
        {
            log.Write(InstallerLogLevel.Success, removed + " file(s) removed.");
            return true;
        }

        log.Write(InstallerLogLevel.Error, removed + " file(s) removed, " + failed + " could not be removed.");
        return false;
    }

    /// <summary>
    /// Walks up the tree until the folder of a solution is found. The wizard lives in a
    /// repository of its own, so any solution file counts, not only the one of the suite.
    /// </summary>
    static string? FindSolutionRoot(string startDirectory)
    {
        DirectoryInfo? directory;
        try { directory = new DirectoryInfo(startDirectory); }
        catch { return null; }

        while (directory is not null)
        {
            if (Directory.EnumerateFiles(directory.FullName, "*.sln").Any() ||
                Directory.EnumerateFiles(directory.FullName, "*.slnx").Any())
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
