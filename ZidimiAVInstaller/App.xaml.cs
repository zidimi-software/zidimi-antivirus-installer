using System;
using System.Windows;

namespace ZidimiAVInstaller;

/// <summary>
/// The graphical setup wizard of Zidimi Antivirus. It shows what will be installed, checks the
/// machine, installs the services with the same engine the command line installer uses and
/// reports what happened.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}
