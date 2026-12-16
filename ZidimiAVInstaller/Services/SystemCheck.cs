using System;
using System.IO;
using System.Runtime.InteropServices;
using ZidimiAVInstallerEngine;

namespace ZidimiAVInstaller.Services;

/// <summary>
/// Looks at the things the installation needs: the version of Windows, the rights of the
/// person, the runtime, the free space of the disk, what is already installed and the shared
/// data folder. Nothing is changed here.
/// </summary>
public static class SystemCheck
{
    /// <summary>Runs every check and fills the list of the wizard.</summary>
    public static void Run(InstallerViewModel model)
    {
        model.Checks.Clear();

        // 1. The version of Windows.
        Version os = Environment.OSVersion.Version;
        bool modern = os.Major >= 10;
        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_windows"),
            Detail = modern
                ? InstallerStrings.T("check_windows_ok")
                : InstallerStrings.T("check_windows_fail"),
            State = modern ? CheckState.Pass : CheckState.Fail,
            Value = Environment.OSVersion.VersionString
        });

        // 2. The rights of the person. The services are only registered by an administrator.
        bool admin = InstallerEngine.IsAdministrator();
        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_admin"),
            Detail = InstallerStrings.T("check_admin_warning"),
            State = admin ? CheckState.Pass : CheckState.Warning,
            Value = admin
                ? InstallerStrings.T("check_admin_value_admin")
                : InstallerStrings.T("check_admin_value_user")
        });

        // 3. The runtime of the program.
        string framework = RuntimeInformation.FrameworkDescription;
        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_runtime"),
            Detail = InstallerStrings.T("check_runtime_body"),
            State = CheckState.Pass,
            Value = framework
        });

        // 4. The free space of the disk the program is on.
        long free = 0;
        try
        {
            string root = Path.GetPathRoot(InstallerEngine.InstallFolder) ?? "C:\\";
            free = new DriveInfo(root).AvailableFreeSpace;
        }
        catch
        {
            free = 0;
        }

        bool enoughSpace = free >= 500L * 1024 * 1024;
        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_disk"),
            Detail = InstallerStrings.T("check_disk_body"),
            State = enoughSpace ? CheckState.Pass : CheckState.Warning,
            Value = free > 0 ? FormatSize(free) : InstallerStrings.T("value_unknown")
        });

        // 5. What is already installed.
        var status = InstallerEngine.GetStatus();
        int installed = 0;
        foreach (var service in status)
        {
            if (service.Installed) installed++;
        }

        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_installed"),
            Detail = installed == 0
                ? InstallerStrings.T("check_installed_none")
                : InstallerStrings.T("check_installed_existing"),
            State = installed == 0 ? CheckState.Pass : CheckState.Warning,
            Value = installed + " / " + status.Count
        });

        // 6. The shared data folder.
        bool dataReady = false;
        string dataDetail = InstallerStrings.T("check_data_missing");
        try
        {
            string root = InstallerEngine.DataRoot;
            if (Directory.Exists(root))
            {
                dataReady = true;
                dataDetail = InstallerStrings.T("check_data_exists");
            }
        }
        catch
        {
            dataDetail = InstallerStrings.T("check_data_unreadable");
        }

        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_data"),
            Detail = dataDetail,
            State = dataReady ? CheckState.Pass : CheckState.Warning,
            Value = InstallerEngine.DataRoot
        });

        // 7. The program files of the suite: in the package next to the wizard or next to
        //    the wizard itself.
        InstallerSource source = InstallerEngine.DetermineSource();
        bool packageReady = source.Found;
        string packageDetail = source.Kind == InstallerSourceKind.Package
            ? InstallerStrings.T("check_package_body")
            : packageReady
                ? InstallerStrings.T("check_package_flat")
                : InstallerStrings.T("check_package_missing");

        model.Checks.Add(new CheckItem
        {
            Title = InstallerStrings.T("check_package"),
            Detail = packageDetail,
            State = packageReady ? CheckState.Pass : CheckState.Fail,
            Value = source.Kind == InstallerSourceKind.Package
                ? Path.GetFileName(source.PackagePath)
                : packageReady
                    ? InstallerEngine.BaseDirectory
                    : InstallerStrings.T("value_not_found")
        });
    }

    /// <summary>Reads the state of the services for the last page of the wizard.</summary>
    public static void FillServiceStatus(
        InstallerViewModel model,
        IReadOnlyCollection<string>? serviceIds = null)
    {
        model.ServiceStatus.Clear();

        IReadOnlyList<InstallerServiceStatus> statuses = InstallerEngine.GetStatus();
        if (serviceIds is not null)
        {
            statuses = statuses
                .Where(service => serviceIds.Contains(service.ServiceId, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        foreach (var service in statuses)
        {
            model.ServiceStatus.Add(new CheckItem
            {
                Title = service.DisplayName,
                Detail = service.Description,
                State = service.Running ? CheckState.Pass : service.Installed ? CheckState.Warning : CheckState.Fail,
                Value = service.Running
                    ? InstallerStrings.T("status_running")
                    : service.Installed
                        ? InstallerStrings.T("status_stopped")
                        : InstallerStrings.T("status_not_installed")
            });
        }
    }

    /// <summary>Turns a number of bytes into a short text.</summary>
    static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return value.ToString("0.#") + " " + units[unit];
    }
}
