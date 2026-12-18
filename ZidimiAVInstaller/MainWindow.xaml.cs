using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Navigation;
using ZidimiAVInstaller.Services;
using ZidimiAVInstallerEngine;

namespace ZidimiAVInstaller;

/// <summary>
/// The setup wizard of Zidimi Antivirus. It walks through the steps in the sidebar and uses the
/// engine of the installer (ZidimiAVInstallerEngine) to do the real work.
/// </summary>
public partial class MainWindow : Zidimi.UI.Wpf.Controls.Window.ZidimiWindow, IInstallerLog
{
    /// <summary>The panels of the window: welcome, options, installing, done.</summary>
    const int PanelWelcome = 0;
    const int PanelOptions = 1;
    const int PanelInstall = 2;
    const int PanelFinish = 3;

    readonly InstallerViewModel _model;
    CancellationTokenSource? _cancellation;
    int _step;
    bool _removeMode;
    IReadOnlyCollection<string>? _serviceStatusFilter;

    /// <summary>The panel behind every step of the sidebar.</summary>
    int[] _panels = { PanelWelcome, PanelOptions, PanelInstall, PanelFinish };

    public MainWindow()
    {
        InitializeComponent();

        _model = new InstallerViewModel(Dispatcher);
        DataContext = _model;

        _model.LogAppended += (_, _) => LogScroll.ScrollToEnd();
        InstallerStrings.LanguageChanged += (_, _) => RefreshText();

        // The wizard starts in English. The combobox on the welcome page brings the other
        // languages; every one of them is written in its own language.
        SetLanguage(InstallerStrings.DefaultLanguage);
        BuildComponents();
        GoToStep(0);
    }

    // ------------------------------------------------------------------ window frame

    void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // No browser is available on this machine.
        }

        e.Handled = true;
    }

    // ------------------------------------------------------------------ steps

    void BuildSteps()
    {
        _model.Steps.Clear();

        _model.Steps.Add(new StepItem
        {
            Number = 1,
            Title = InstallerStrings.T("nav_welcome")
        });

        if (!_removeMode)
        {
            _model.Steps.Add(new StepItem
            {
                Number = 2,
                Title = InstallerStrings.T("nav_options")
            });

            _model.Steps.Add(new StepItem
            {
                Number = 3,
                Title = InstallerStrings.T("nav_install")
            });

            _model.Steps.Add(new StepItem
            {
                Number = 4,
                Title = InstallerStrings.T("nav_finish")
            });

            _panels = new[] { PanelWelcome, PanelOptions, PanelInstall, PanelFinish };
        }
        else
        {
            _model.Steps.Add(new StepItem
            {
                Number = 2,
                Title = InstallerStrings.T("nav_remove")
            });

            _model.Steps.Add(new StepItem
            {
                Number = 3,
                Title = InstallerStrings.T("nav_finish")
            });

            _panels = new[] { PanelWelcome, PanelInstall, PanelFinish };
        }
    }

    void GoToStep(int step)
    {
        _step = step;
        int panel = _panels[Math.Clamp(step, 0, _panels.Length - 1)];

        WelcomePanel.Visibility = panel == PanelWelcome ? Visibility.Visible : Visibility.Collapsed;
        OptionsPanel.Visibility = panel == PanelOptions ? Visibility.Visible : Visibility.Collapsed;
        InstallingPanel.Visibility = panel == PanelInstall ? Visibility.Visible : Visibility.Collapsed;
        DonePanel.Visibility = panel == PanelFinish ? Visibility.Visible : Visibility.Collapsed;

        WelcomeFooter.Visibility = panel == PanelWelcome ? Visibility.Visible : Visibility.Collapsed;
        OptionsFooter.Visibility = panel == PanelOptions ? Visibility.Visible : Visibility.Collapsed;
        InstallingFooter.Visibility = panel == PanelInstall ? Visibility.Visible : Visibility.Collapsed;
        DoneFooter.Visibility = panel == PanelFinish ? Visibility.Visible : Visibility.Collapsed;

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

            case PanelOptions:
                _model.Headline = InstallerStrings.T("options_title");
                _model.SubHeadline = InstallerStrings.T("options_body");
                AdminWarning.Visibility = InstallerEngine.IsAdministrator() ? Visibility.Collapsed : Visibility.Visible;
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
                SystemCheck.FillServiceStatus(_model, _serviceStatusFilter);
                break;
        }

        _model.BackText = InstallerStrings.T("common_back");
        _model.NextText = InstallerStrings.T(panel == PanelOptions ? "common_install" : "common_next");
    }

    // ------------------------------------------------------------------ the text of the window

    void RefreshText()
    {
        Version version = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
        _model.WindowTitle = InstallerStrings.T("window_title");
        _model.AppName = InstallerStrings.T("app_name");
        _model.VersionText = InstallerStrings.T("app_version", version.ToString(3));
        _model.WelcomeBody = InstallerStrings.T("welcome_body");
        _model.WelcomeTermsText = InstallerStrings.T("welcome_terms");
        _model.WelcomeTermsPrefix = InstallerStrings.T("welcome_terms_prefix");
        _model.WelcomeTermsLink = InstallerStrings.T("welcome_terms_link");
        _model.WelcomeTermsAnd = InstallerStrings.T("welcome_terms_and");
        _model.WelcomePrivacyLink = InstallerStrings.T("welcome_privacy_link");
        _model.WelcomeTermsSuffix = InstallerStrings.T("welcome_terms_suffix");
        _model.WelcomeSamplesText = InstallerStrings.T("welcome_samples");
        _model.WhatTitle = InstallerStrings.T("welcome_what_title");
        _model.ComponentsLabel = InstallerStrings.T("options_components");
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
        _model.ProgressLabel = InstallerStrings.T("install_progress");
        _model.LogTitle = InstallerStrings.T("install_log");
        _model.CancelText = InstallerStrings.T("common_cancel");
        _model.LaunchText = InstallerStrings.T("finish_launch");
        _model.FolderText = InstallerStrings.T("finish_folder");
        _model.CloseText = InstallerStrings.T("finish_close");
        _model.RestartHintText = InstallerStrings.T("finish_restart_hint");
        _model.LanguageLabel = InstallerStrings.T("language_label");
        _model.RepairText = InstallerStrings.T("welcome_repair");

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
        // SetLanguage raises LanguageChanged, which refreshes the window. When the language
        // did not change there is no event, so the text is refreshed here instead.
        if (InstallerStrings.Language == language) RefreshText();
        else InstallerStrings.SetLanguage(language);
    }

    // ------------------------------------------------------------------ the buttons

    void ContinueButton_Click(object sender, RoutedEventArgs e)
    {
        _removeMode = false;
        BuildSteps();
        GoToStep(1);
    }

    async void UninstallButton_Click(object sender, RoutedEventArgs e)
    {
        _removeMode = true;
        BuildSteps();

        if (!EnsureAdministrator()) return;

        GoToStep(1);
        await RunUninstallAsync();
    }

    void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step > 0) GoToStep(_step - 1);
    }

    async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step != 1) return;

        // The services can only be registered by an administrator. The wizard asks for
        // the rights and starts again with them.
        if (!EnsureAdministrator()) return;

        GoToStep(2);
        await RunInstallAsync();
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
    /// Makes sure that the work may continue in this process. When administrator rights are
    /// needed, a new elevated copy of the wizard is started and this copy stops. False means
    /// that the work must not continue here.
    /// </summary>
    bool EnsureAdministrator()
    {
        if (InstallerEngine.IsAdministrator()) return true;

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
        }

        // The elevated copy owns the work from now on. The unelevated copy must not start
        // the same installation in parallel.
        return false;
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

    // ------------------------------------------------------------------ the work

    async Task RunInstallAsync()
    {
        _cancellation = new CancellationTokenSource();
        _model.Log.Clear();
        _model.Progress = 0;

        List<string> selectedServices = _model.Components
            .Where(c => c.IsSelected)
            .Select(c => c.Id)
            .ToList();

        var options = new InstallerOptions
        {
            ServiceIds = selectedServices,
            InstallAllServicesWhenNoneSelected = false,
            RegisterShellExtension = _model.ShellSelected,
            RegisterExplorerMenu = _model.MenuSelected,
            StartServices = _model.StartSelected,
            StartServicesWithWindows = _model.StartSelected
        };

        _serviceStatusFilter = selectedServices;

        InstallerOutcome outcome;
        try
        {
            outcome = await Task.Run(
                () => InstallerEngine.Install(options, this, _cancellation.Token));
        }
        catch (Exception ex)
        {
            _model.AddLog(InstallerLogLevel.Error, "The installation stopped with an error: " + ex.Message);
            outcome = new InstallerOutcome(false, 0, 1, "The installation stopped with an error.");
        }

        ShowOutcome(outcome, installed: true);

        GoToStep(_panels.Length - 1);
    }

    async Task RunUninstallAsync()
    {
        _cancellation = new CancellationTokenSource();
        _model.Log.Clear();
        _model.Progress = 0;

        _serviceStatusFilter = null;

        InstallerOutcome outcome;
        try
        {
            outcome = await Task.Run(
                () => InstallerEngine.Uninstall(this, _cancellation.Token));
        }
        catch (Exception ex)
        {
            _model.AddLog(InstallerLogLevel.Error, "The removal stopped with an error: " + ex.Message);
            outcome = new InstallerOutcome(false, 0, 1, "The removal stopped with an error.");
        }

        ShowOutcome(outcome, installed: false);

        GoToStep(_panels.Length - 1);
    }

    /// <summary>Paints the result of the work on the last page of the wizard.</summary>
    void ShowOutcome(InstallerOutcome outcome, bool installed)
    {
        _model.InstallSucceeded = outcome.Success;
        _model.RestartHintVisible = installed && outcome.Success;
        _model.FinishTitle = InstallerStrings.T(outcome.Success
            ? installed ? "finish_installed_title" : "finish_removed_title"
            : "finish_failed_title");
        _model.FinishBody = InstallerStrings.T(outcome.Success
            ? installed ? "finish_installed_body" : "finish_removed_body"
            : "finish_failed_body");

        FinishIcon.Data = Geometry.Parse(outcome.Success
            ? "M5 12.5 L9.5 17 L19 7.5"
            : "M7 7 L17 17 M17 7 L7 17");
        FinishBadge.Background = Application.Current.TryFindResource(
            outcome.Success ? "AccentBrush" : "DangerBrush") as Brush ?? Brushes.Gray;
    }

    // ------------------------------------------------------------------ the log of the engine

    /// <summary>One line of the installation.</summary>
    public void Write(InstallerLogLevel level, string message) => _model.AddLog(level, message);

    /// <summary>The stage that is running.</summary>
    public void Progress(string stage, double fraction) => _model.SetProgress(stage, fraction);
}
