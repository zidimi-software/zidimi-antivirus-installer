using System;
using System.Collections.Generic;
using System.Text;
using ZidimiAVInstallerEngine;

namespace ZidimiAVKernelInstaller;

/// <summary>
/// The command line part of the installer. It does the work in the kernel
/// (InstallerEngine) that the graphical setup wizard ZidimiAVInstaller.exe also uses.
/// The engine itself lives in this repository, in the project ZidimiAVInstallerEngine.
///
///   ZidimiAVKernelInstaller.exe /install    -> install all services found next to this program
///   ZidimiAVKernelInstaller.exe /uninstall  -> uninstall all services
///   ZidimiAVKernelInstaller.exe /status     -> show status of all services
///   ZidimiAVKernelInstaller.exe /start      -> start all services
///   ZidimiAVKernelInstaller.exe /stop       -> stop all services
///   ZidimiAVKernelInstaller.exe /dry-run    -> show which files would be installed
///   ZidimiAVKernelInstaller.exe /applyupdate -> put the staged program files in place
/// </summary>
class Program
{
    const string Rule = "---------------------------------------------------------------";

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        string command = args.Length > 0 ? args[0].ToLowerInvariant() : "/install";

        if (command == "/?" || command == "/help" || command == "-h" || command == "--help")
        {
            PrintHelp();
            return 0;
        }

        // Only the commands that change the machine need the rights of an administrator.
        bool needsAdministrator = command is "/install" or "/uninstall" or "/start" or "/stop" or "/applyupdate";

        if (needsAdministrator && !InstallerEngine.IsAdministrator())
        {
            Console.Error.WriteLine("error: this command needs Administrator rights.");
            Console.Error.WriteLine("       Open PowerShell or Command Prompt with \"Run as administrator\" and try again.");
            return 1;
        }

        var log = new ConsoleInstallerLog();

        switch (command)
        {
            case "/install":
                return InstallerEngine.Install(new InstallerOptions(), log).Success ? 0 : 1;

            case "/uninstall":
                return InstallerEngine.Uninstall(log).Success ? 0 : 1;

            case "/status":
                ShowAllStatus(log);
                return 0;

            case "/start":
                return InstallerEngine.StartAll(log).Success ? 0 : 1;

            case "/stop":
                return InstallerEngine.StopAll(log).Success ? 0 : 1;

            case "/dry-run":
                return ShowDryRun(log);

            case "/applyupdate":
                return InstallerEngine.ApplyStagedUpdate(log);

            default:
                Console.Error.WriteLine("error: unknown command: " + command);
                PrintHelp();
                return 2;
        }
    }

    /// <summary>Shows where the files of the services are taken from. Changes nothing.</summary>
    static int ShowDryRun(IInstallerLog log)
    {
        string baseDir = InstallerEngine.BaseDirectory;

        log.Write(InstallerLogLevel.Info, "Installer folder: " + baseDir);
        log.Write(InstallerLogLevel.Info, "Folders searched for service binaries:");

        foreach (var plan in InstallerEngine.PlanFiles(baseDir))
        {
            log.Write(plan.Found ? InstallerLogLevel.Success : InstallerLogLevel.Error,
                (plan.Found ? "  found    " : "  missing  ") + plan.Name.PadRight(28) + (plan.Found ? plan.Path : "not built"));
        }

        int missing = 0;
        foreach (var plan in InstallerEngine.PlanFiles(baseDir))
        {
            if (!plan.Found) missing++;
        }

        if (missing > 0)
        {
            log.Write(InstallerLogLevel.Error, "Build the solution first: dotnet build ZidimiAV.sln -c Debug");
            return 1;
        }

        return 0;
    }

    static void ShowAllStatus(IInstallerLog log)
    {
        log.Write(InstallerLogLevel.Step, "Service status");

        foreach (var status in InstallerEngine.GetStatus())
        {
            string state = !status.Installed ? "not installed"
                : status.Running ? "running"
                : "stopped";

            log.Write(status.Running ? InstallerLogLevel.Success : InstallerLogLevel.Info,
                "  " + status.DisplayName.PadRight(25) + state + (status.Pid > 0 ? "  pid " + status.Pid : string.Empty));
        }
    }

    static void PrintHelp()
    {
        Console.WriteLine();
        Console.WriteLine(Rule);
        Console.WriteLine("  ZIDIMI KERNEL INSTALLER - service manager for Zidimi Antivirus");
        Console.WriteLine(Rule);
        Console.WriteLine();
        Console.WriteLine("Usage (run from the build output as Administrator):");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /install     install all services (Shield, Network, HIPS, Firewall)");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /uninstall   uninstall all services");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /status      show status of all services");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /start       start all services");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /stop        stop all services");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /dry-run     show which files would be installed");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /applyupdate put the staged program files in place");
        Console.WriteLine("  ZidimiAVKernelInstaller.exe /help        show this help");
        Console.WriteLine();
        Console.WriteLine("The graphical setup wizard is ZidimiAVInstaller.exe.");
        Console.WriteLine();
        Console.WriteLine("Example:");
        Console.WriteLine("  .\\bin\\release\\ZidimiAVKernelInstaller.exe /install");
        Console.WriteLine();
    }
}

/// <summary>Writes the log of the engine to the console.</summary>
sealed class ConsoleInstallerLog : IInstallerLog
{
    public void Write(InstallerLogLevel level, string message) => Console.WriteLine(message);

    public void Progress(string stage, double fraction)
    {
        // The console shows the stage as a line, so the person can see what happens now.
        Console.WriteLine("  ... " + stage);
    }
}
