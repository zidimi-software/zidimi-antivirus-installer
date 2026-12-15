using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using ZidimiAVInstaller.Services;
using ZidimiAVKernelInstaller;

namespace ZidimiAVInstaller;

/// <summary>
/// The setup wizard of Zidimi Antivirus. It walks through the steps in the sidebar and uses the
/// engine of the kernel installer (ZidimiAVKernelInstaller) to do the real work.
/// </summary>
public partial class MainWindow : Zidimi.UI.Wpf.Controls.Window.ZidimiWindow, IInstallerLog
{
    /// <summary>The panels of the window: welcome, check, components, install, finish.</summary>
    const int PanelWelcome = 0;
    const int PanelCheck = 1;
    const int PanelComponents = 2;
    const int PanelInstall = 3;
    const int PanelFinish = 4;

    readonly InstallerViewModel _model;
    CancellationTokenSource? _cancellation;
    int _step;
    bool _removeMode;

    /// <summary>The panel behind every step of the sidebar.</summary>
    int[] _panels = { PanelWelcome, PanelCheck, PanelComponents, PanelInstall, PanelFinish };

    public MainWindow()
    {
        InitializeComponent();

        _model = new InstallerViewModel(Dispatcher);
        DataContext = _model;

        _model.LogAppended += (_, _) => LogScroll.ScrollToEnd();
        InstallerStrings.LanguageChanged += (_, _) => RefreshText();

        SetLanguage(InstallerStrings.SystemLanguage());
        BuildComponents();
        GoToStep(0);
    }

    // ------------------------------------------------------------------ steps

    void BuildSteps()
    {
        _model.Steps.Clear();

        _model.Steps.Add(new StepItem
        {
            Number = 1,
            Title = InstallerStrings.T("nav_welcome"),
            Subtitle = InstallerStrings.T("nav_welcome_sub")
        });

        _model.Steps.Add(new StepItem
        {
            Number = 2,
            Title = InstallerStrings.T("nav_check"),
            Subtitle = InstallerStrings.T("nav_check_sub")
        });

        if (!_removeMode)
        {
            _model.Steps.Add(new StepItem
            {
                Number = 3,
                Title = InstallerStrings.T("nav_components"),
                Subtitle = InstallerStrings.T("nav_components_sub")
            });
        }

        _model.Steps.Add(new StepItem
        {
            Number = _removeMode ? 3 : 4,
            Title = InstallerStrings.T("nav_install"),
            Subtitle = InstallerStrings.T("nav_install_sub")
        });

        _model.Steps.Add(new StepItem
        {
            Number = _removeMode ? 4 : 5,
            Title = InstallerStrings.T("nav_finish"),
            Subtitle = InstallerStrings.T("nav_finish_sub")
        });

        _panels = _removeMode
            ? new[] { PanelWelcome, PanelCheck, PanelInstall, PanelFinish }
            : new[] { PanelWelcome, PanelCheck, PanelComponents, PanelInstall, PanelFinish };
    }

    void GoToStep(int step)
    {
        _step = step;
        int panel = _panels[Math.Clamp(step, 0, _panels.Length - 1)];

        WelcomePanel.Visibility = panel == PanelWelcome ? Visibility.Visible : Visibility.Collapsed;
        CheckPanel.Visibility = panel == PanelCheck ? Visibility.Visible : Visibility.Collapsed;
        ComponentsPanel.Visibility = panel == PanelComponents ? Visibility.Visible : Visibility.Collapsed;
        InstallPanel.Visibility = panel == PanelInstall ? Visibility.Visible : Visibility.Collapsed;
        FinishPanel.Visibility = panel == PanelFinish ? Visibility.Visible : Visibility.Collapsed;

        FooterBar.Visibility = panel is PanelCheck or PanelComponents ? Visibility.Visible : Visibility.Collapsed;

        for (int index = 0; index < _model.Steps.Count; index++)
        {
            _model.Steps[index].IsActive = index == step;
            _model.Steps[index].IsDone = index < step;
        }

        switch (panel)
        {
            case PanelWelcome:
                _model.Headline = InstallerStrings.T("welcome_title");
                _model.SubHeadline = InstallerStrings.T("welcome_body");
                break;

            case PanelCheck:
                _model.Headline = InstallerStrings.T(_removeMode ? "mode_uninstall_title" : "check_title");
                _model.SubHeadline = InstallerStrings.T(_removeMode ? "mode_uninstall_body" : "check_body");
                SystemCheck.Run(_model);
                AdminWarning.Visibility = InstallerEngine.IsAdministrator() ? Visibility.Collapsed : Visibility.Visible;
                break;

            case PanelComponents:
                _model.Headline = InstallerStrings.T("components_title");
                _model.SubHeadline = InstallerStrings.T("components_body");
                break;

            case PanelInstall:
                _model.Headline = InstallerStrings.T(_removeMode ? "mode_uninstall_title" : "install_title");
                _model.SubHeadline = InstallerStrings.T(_removeMode ? "mode_uninstall_body" : "install_body");
                break;

            case PanelFinish:
                if (_removeMode)
                {
                    _model.Headline = InstallerStrings.T(_model.InstallSucceeded ? "finish_removed_title" : "finish_failed_title");
                    _model.SubHeadline = InstallerStrings.T(_model.InstallSucceeded ? "finish_removed_body" : "finish_failed_body");
                }
                else
                {
                    _model.Headline = InstallerStrings.T(_model.InstallSucceeded ? "finish_installed_title" : "finish_failed_title");
                    _model.SubHeadline = InstallerStrings.T(_model.InstallSucceeded ? "finish_installed_body" : "finish_failed_body");
                }
                SystemCheck.FillServiceStatus(_model);
                break;
        }

        _model.BackText = InstallerStrings.T("common_back");
        _model.NextText = InstallerStrings.T(panel == PanelComponents ? "common_install" : "common_next");
    }

    // ------------------------------------------------------------------ the text of the window

    void RefreshText()
    {
        Version version = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
        _model.AppName = InstallerStrings.T("app_name");
        _model.VersionText = InstallerStrings.T("app_version", version.ToString(3));
        _model.WelcomeBody = InstallerStrings.T("welcome_body");
        _model.WelcomeBanner = InstallerStrings.T("welcome_banner");
        _model.WhatTitle = InstallerStrings.T("welcome_what_title");
        _model.WhatBody = InstallerStrings.T("welcome_what_body");
        _model.InstallNowText = InstallerStrings.T("welcome_install");
        _model.RepairText = InstallerStrings.T("welcome_repair");
        _model.AdminWarningText = InstallerStrings.T("check_admin_warning");
        _model.AdminWarningHint = InstallerStrings.T("check_elevate_hint");
        _model.ElevateText = InstallerStrings.T("check_elevate");
        _model.ServicesTitle = InstallerStrings.T("components_services");
        _model.IntegrationTitle = InstallerStrings.T("components_integration");
        _model.ShellText = InstallerStrings.T("components_shell");
        _model.ShellBody = InstallerStrings.T("components_shell_body");
        _model.MenuText = InstallerStrings.T("components_menu");
        _model.MenuBody = InstallerStrings.T("components_menu_body");
        _model.StartText = InstallerStrings.T("components_start");
        _model.StartBody = InstallerStrings.T("components_start_body");
        _model.FolderTitle = InstallerStrings.T("components_folder");
        _model.InstallFolder = InstallerEngine.InstallFolder;
        _model.LogTitle = InstallerStrings.T("install_log");
        _model.CancelText = InstallerStrings.T("install_cancel");
        _model.LaunchText = InstallerStrings.T("finish_launch");
        _model.FolderText = InstallerStrings.T("finish_folder");
        _model.CloseText = InstallerStrings.T("finish_close");
        _model.AdminHint = InstallerStrings.T("welcome_admin_needed");
        _model.LanguageText = InstallerStrings.Language == InstallerLanguage.Vietnamese ? "English" : "Tiếng Việt";
        _model.ThemeText = InstallerStrings.T(ThemeManager.Mode switch
        {
            ThemeMode.Light => "theme_light",
            ThemeMode.Dark => "theme_dark",
            _ => "theme_system"
        });

        BuildSteps();
        BuildServiceSummary();
        BuildComponents();
        GoToStep(_step);
    }

    /// <summary>The services that are shown on the welcome page.</summary>
    void BuildServiceSummary()
    {
        _model.ServiceSummary.Clear();
        foreach (var service in InstallerEngine.Services)
        {
            _model.ServiceSummary.Add(new ServiceSummaryItem
            {
                Title = service.DisplayName,
                Description = service.Description
            });
        }
    }

    /// <summary>The services the person can switch on or off.</summary>
    void BuildComponents()
    {
        if (_model.Components.Count > 0) return;

        foreach (var service in InstallerEngine.Services)
        {
            _model.Components.Add(new ComponentItem
            {
                Id = service.ServiceId,
                Title = service.DisplayName,
                Description = service.Description
            });
        }
    }

    void SetLanguage(InstallerLanguage language)
    {
        InstallerStrings.SetLanguage(language);
        RefreshText();
    }

    // ------------------------------------------------------------------ the buttons

    void InstallNowButton_Click(object sender, RoutedEventArgs e)
    {
        _removeMode = false;
        BuildSteps();
        GoToStep(1);
    }

    void RepairButton_Click(object sender, RoutedEventArgs e)
    {
        _removeMode = true;
        BuildSteps();
        GoToStep(1);
    }

    void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step > 0) GoToStep(_step - 1);
    }

    async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_removeMode)
        {
            if (_step == 1)
            {
                if (!InstallerEngine.IsAdministrator() && !AskForAdministrator())
                {
                    return;
                }

                GoToStep(2);
                await RunUninstallAsync();
            }
            return;
        }

        if (_step == 1) GoToStep(2);
        else if (_step == 2)
        {
            // The services can only be registered by an administrator. The wizard asks for
            // the rights and starts again with them.
            if (!InstallerEngine.IsAdministrator() && !AskForAdministrator())
            {
                return;
            }

            GoToStep(3);
            await RunInstallAsync();
        }
    }

    void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        SetLanguage(InstallerStrings.Language == InstallerLanguage.English
            ? InstallerLanguage.Vietnamese
            : InstallerLanguage.English);
    }

    void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        ThemeMode next = ThemeManager.Mode switch
        {
            ThemeMode.System => ThemeMode.Light,
            ThemeMode.Light => ThemeMode.Dark,
            _ => ThemeMode.System
        };

        ThemeManager.Apply(next);
        RefreshText();
    }

    void ElevateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string path = Environment.ProcessPath ?? "ZidimiAVInstaller.exe";
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Verb = "runas" });
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            // The person said no at the question of Windows.
            MessageBox.Show(this, ex.Message, "Zidimi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    void CancelButton_Click(object sender, RoutedEventArgs e) => _cancellation?.Cancel();

    /// <summary>
    /// Asks Windows for the rights of an administrator and starts the wizard again with them.
    /// False when the person said no, so the work does not start.
    /// </summary>
    bool AskForAdministrator()
    {
        MessageBoxResult answer = MessageBox.Show(
            this,
            InstallerStrings.T("check_admin_warning") + "\n\n" + InstallerStrings.T("check_elevate_hint"),
            "Zidimi Antivirus",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer != MessageBoxResult.Yes) return false;

        try
        {
            string path = Environment.ProcessPath ?? "ZidimiAVInstaller.exe";
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Verb = "runas" });
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Zidimi", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }

        return true;
    }

    void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        string gui = Path.Combine(InstallerEngine.InstallFolder, "ZidimiAVGui.exe");
        try
        {
            if (!File.Exists(gui)) gui = Path.Combine(InstallerEngine.BaseDirectory, "ZidimiAVGui.exe");

            if (File.Exists(gui))
            {
                Process.Start(new ProcessStartInfo(gui) { UseShellExecute = true });
                Application.Current.Shutdown();
                return;
            }

            Process.Start(new ProcessStartInfo(InstallerEngine.BaseDirectory) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Zidimi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    void FolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string folder = Directory.Exists(InstallerEngine.InstallFolder)
                ? InstallerEngine.InstallFolder
                : InstallerEngine.BaseDirectory;
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Zidimi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    void CloseButton_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    // ------------------------------------------------------------------ the work

    async Task RunInstallAsync()
    {
        _cancellation = new CancellationTokenSource();
        _model.Log.Clear();
        _model.Progress = 0;

        var options = new InstallerOptions
        {
            ServiceIds = _model.Components.Where(c => c.IsSelected).Select(c => c.Id).ToList(),
            RegisterShellExtension = _model.ShellSelected,
            RegisterExplorerMenu = _model.MenuSelected,
            StartServices = _model.StartSelected
        };

        InstallerOutcome outcome = await Task.Run(
            () => InstallerEngine.Install(options, this, _cancellation.Token));

        ShowOutcome(outcome, installed: true);

        GoToStep(_panels.Length - 1);
    }

    async Task RunUninstallAsync()
    {
        _cancellation = new CancellationTokenSource();
        _model.Log.Clear();
        _model.Progress = 0;

        InstallerOutcome outcome = await Task.Run(
            () => InstallerEngine.Uninstall(this, _cancellation.Token));

        ShowOutcome(outcome, installed: false);

        GoToStep(_panels.Length - 1);
    }

    /// <summary>Paints the result of the work on the last page of the wizard.</summary>
    void ShowOutcome(InstallerOutcome outcome, bool installed)
    {
        _model.InstallSucceeded = outcome.Success;
        _model.FinishTitle = InstallerStrings.T(outcome.Success
            ? installed ? "finish_installed_title" : "finish_removed_title"
            : "finish_failed_title");
        _model.FinishBody = InstallerStrings.T(outcome.Success
            ? installed ? "finish_installed_body" : "finish_removed_body"
            : "finish_failed_body");

        FinishIcon.Data = Application.Current.TryFindResource(
            outcome.Success ? "Icon.Status.Check" : "Icon.Status.Error") as System.Windows.Media.Geometry;
        FinishIcon.Stroke = Application.Current.TryFindResource(
            outcome.Success ? "SuccessBrush" : "DangerBrush") as System.Windows.Media.Brush;
    }

    // ------------------------------------------------------------------ the log of the engine

    /// <summary>One line of the installation.</summary>
    public void Write(InstallerLogLevel level, string message) => _model.AddLog(level, message);

    /// <summary>The stage that is running.</summary>
    public void Progress(string stage, double fraction) => _model.SetProgress(stage, fraction);
}
