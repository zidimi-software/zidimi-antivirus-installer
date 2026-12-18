using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Windows.Threading;
using ZidimiAVInstallerEngine;

namespace ZidimiAVInstaller.Services;

/// <summary>How a check of the system check ended.</summary>
public enum CheckState
{
    /// <summary>Everything is there.</summary>
    Pass,
    /// <summary>It works, but the person should know.</summary>
    Warning,
    /// <summary>It does not work.</summary>
    Fail
}

/// <summary>One step of the wizard in the sidebar.</summary>
public sealed class StepItem : INotifyPropertyChanged
{
    bool _isActive;
    bool _isDone;

    /// <summary>The number of the step.</summary>
    public int Number { get; init; }

    /// <summary>The name of the step.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>A short explanation under the name.</summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>True when this is the step that is shown.</summary>
    public bool IsActive
    {
        get => _isActive;
        set { if (_isActive != value) { _isActive = value; OnChanged(); } }
    }

    /// <summary>True when the step is behind the person.</summary>
    public bool IsDone
    {
        get => _isDone;
        set { if (_isDone != value) { _isDone = value; OnChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    void OnChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One line of the system check.</summary>
public sealed class CheckItem : INotifyPropertyChanged
{
    string _value = string.Empty;

    /// <summary>What is checked.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>What the person should know about it.</summary>
    public string Detail { get; init; } = string.Empty;

    /// <summary>How the check ended.</summary>
    public CheckState State { get; init; }

    /// <summary>The value that was found, for example the version of Windows.</summary>
    public string Value
    {
        get => _value;
        set { if (_value != value) { _value = value; OnChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    void OnChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One component the person can switch on or off.</summary>
public sealed class ComponentItem : INotifyPropertyChanged
{
    bool _isSelected = true;

    /// <summary>The id of the service in the catalog of the installer.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The name of the component.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>What the component does.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>True when the component is part of the installation.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    void OnChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One line of the installation log.</summary>
public sealed class LogItem
{
    /// <summary>How the line is marked.</summary>
    public InstallerLogLevel Level { get; init; }

    /// <summary>What the line says.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>One service of the welcome page.</summary>
public sealed class ServiceSummaryItem
{
    /// <summary>The name of the service.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>What the service does.</summary>
    public string Description { get; init; } = string.Empty;
}

/// <summary>Everything the wizard shows.</summary>
public sealed class InstallerViewModel : INotifyPropertyChanged
{
    readonly Dispatcher _dispatcher;

    string _windowTitle = "Zidimi Antivirus";
    string _appName = "Zidimi Antivirus";
    string _versionText = string.Empty;
    string _headline = string.Empty;
    string _subHeadline = string.Empty;
    string _progressText = "0%";
    string _stageText = string.Empty;
    string _logTitle = string.Empty;
    string _nextText = string.Empty;
    string _backText = string.Empty;
    string _welcomeBody = string.Empty;
    string _welcomeBanner = string.Empty;
    string _whatTitle = string.Empty;
    string _whatBody = string.Empty;
    string _servicesTitle = string.Empty;
    string _integrationTitle = string.Empty;
    string _componentsLabel = string.Empty;
    string _progressLabel = string.Empty;
    string _restartHintText = string.Empty;
    string _welcomeTermsText = string.Empty;
    string _welcomeTermsPrefix = string.Empty;
    string _welcomeTermsLink = string.Empty;
    string _welcomeTermsAnd = string.Empty;
    string _welcomePrivacyLink = string.Empty;
    string _welcomeTermsSuffix = string.Empty;
    string _welcomeSamplesText = string.Empty;
    bool _restartHintVisible;
    bool _welcomeTermsAccepted = true;
    bool _welcomeSamplesAccepted;
    string _folderTitle = string.Empty;
    string _installFolder = string.Empty;
    string _adminHint = string.Empty;
    string _languageLabel = string.Empty;
    InstallerLanguageOption? _selectedLanguage;
    string _themeText = string.Empty;
    string _launchText = string.Empty;
    string _folderText = string.Empty;
    string _closeText = string.Empty;
    string _finishTitle = string.Empty;
    string _finishBody = string.Empty;
    string _installNowText = string.Empty;
    string _repairText = string.Empty;
    string _adminWarningText = string.Empty;
    string _adminWarningHint = string.Empty;
    string _elevateText = string.Empty;
    string _shellText = string.Empty;
    string _shellBody = string.Empty;
    string _menuText = string.Empty;
    string _menuBody = string.Empty;
    string _startText = string.Empty;
    string _startBody = string.Empty;
    string _cancelText = string.Empty;
    bool _installSucceeded = true;
    bool _shellSelected = true;
    bool _menuSelected = true;
    bool _startSelected = true;
    double _progress;
    string _stage = string.Empty;

    /// <summary>Creates the model and the four steps of the wizard.</summary>
    public InstallerViewModel(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        Steps = new ObservableCollection<StepItem>
        {
            new() { Number = 1, Title = InstallerStrings.T("nav_welcome") },
            new() { Number = 2, Title = InstallerStrings.T("nav_options") },
            new() { Number = 3, Title = InstallerStrings.T("nav_install") },
            new() { Number = 4, Title = InstallerStrings.T("nav_finish") }
        };

        Languages = new ObservableCollection<InstallerLanguageOption>(InstallerStrings.AvailableLanguages);
        _selectedLanguage = Languages.FirstOrDefault(option => option.Language == InstallerStrings.Language);

        Checks = new ObservableCollection<CheckItem>();
        Components = new ObservableCollection<ComponentItem>();
        Log = new ObservableCollection<LogItem>();
        ServiceStatus = new ObservableCollection<CheckItem>();
        ServiceSummary = new ObservableCollection<ServiceSummaryItem>();
    }

    /// <summary>The steps in the sidebar.</summary>
    public ObservableCollection<StepItem> Steps { get; }

    /// <summary>The languages the person can pick in the combobox.</summary>
    public ObservableCollection<InstallerLanguageOption> Languages { get; }

    /// <summary>The lines of the system check.</summary>
    public ObservableCollection<CheckItem> Checks { get; }

    /// <summary>The components that can be switched on or off.</summary>
    public ObservableCollection<ComponentItem> Components { get; }

    /// <summary>The lines of the installation log.</summary>
    public ObservableCollection<LogItem> Log { get; }

    /// <summary>The state of the services on this computer.</summary>
    public ObservableCollection<CheckItem> ServiceStatus { get; }

    /// <summary>The services that are shown on the welcome page.</summary>
    public ObservableCollection<ServiceSummaryItem> ServiceSummary { get; }

    /// <summary>Raised after a line was added to the log.</summary>
    public event EventHandler? LogAppended;

    public string WindowTitle { get => _windowTitle; set => SetText(ref _windowTitle, value); }
    public string AppName { get => _appName; set => SetText(ref _appName, value); }
    public string VersionText { get => _versionText; set => SetText(ref _versionText, value); }
    public string Headline { get => _headline; set => SetText(ref _headline, value); }
    public string SubHeadline { get => _subHeadline; set => SetText(ref _subHeadline, value); }
    public string ProgressText { get => _progressText; set => SetText(ref _progressText, value); }
    public string StageText { get => _stageText; set => SetText(ref _stageText, value); }
    public string LogTitle { get => _logTitle; set => SetText(ref _logTitle, value); }
    public string NextText { get => _nextText; set => SetText(ref _nextText, value); }
    public string BackText { get => _backText; set => SetText(ref _backText, value); }
    public string WelcomeBody { get => _welcomeBody; set => SetText(ref _welcomeBody, value); }
    public string WelcomeBanner { get => _welcomeBanner; set => SetText(ref _welcomeBanner, value); }
    public string WhatTitle { get => _whatTitle; set => SetText(ref _whatTitle, value); }
    public string WhatBody { get => _whatBody; set => SetText(ref _whatBody, value); }
    public string ServicesTitle { get => _servicesTitle; set => SetText(ref _servicesTitle, value); }
    public string IntegrationTitle { get => _integrationTitle; set => SetText(ref _integrationTitle, value); }
    public string ComponentsLabel { get => _componentsLabel; set => SetText(ref _componentsLabel, value); }
    public string ProgressLabel { get => _progressLabel; set => SetText(ref _progressLabel, value); }
    public string RestartHintText { get => _restartHintText; set => SetText(ref _restartHintText, value); }
    public string WelcomeTermsText { get => _welcomeTermsText; set => SetText(ref _welcomeTermsText, value); }
    public string WelcomeTermsPrefix { get => _welcomeTermsPrefix; set => SetText(ref _welcomeTermsPrefix, value); }
    public string WelcomeTermsLink { get => _welcomeTermsLink; set => SetText(ref _welcomeTermsLink, value); }
    public string WelcomeTermsAnd { get => _welcomeTermsAnd; set => SetText(ref _welcomeTermsAnd, value); }
    public string WelcomePrivacyLink { get => _welcomePrivacyLink; set => SetText(ref _welcomePrivacyLink, value); }
    public string WelcomeTermsSuffix { get => _welcomeTermsSuffix; set => SetText(ref _welcomeTermsSuffix, value); }
    public string WelcomeSamplesText { get => _welcomeSamplesText; set => SetText(ref _welcomeSamplesText, value); }

    /// <summary>True when the person agrees to the terms of use and the privacy policy.</summary>
    public bool WelcomeTermsAccepted
    {
        get => _welcomeTermsAccepted;
        set { if (_welcomeTermsAccepted != value) { _welcomeTermsAccepted = value; OnChanged(); } }
    }

    /// <summary>True when the person agrees to send suspicious files anonymously.</summary>
    public bool WelcomeSamplesAccepted
    {
        get => _welcomeSamplesAccepted;
        set { if (_welcomeSamplesAccepted != value) { _welcomeSamplesAccepted = value; OnChanged(); } }
    }

    /// <summary>True when the last page should tell the person to restart Windows.</summary>
    public bool RestartHintVisible
    {
        get => _restartHintVisible;
        set { if (_restartHintVisible != value) { _restartHintVisible = value; OnChanged(); } }
    }
    public string FolderTitle { get => _folderTitle; set => SetText(ref _folderTitle, value); }
    public string InstallFolder { get => _installFolder; set => SetText(ref _installFolder, value); }
    public string AdminHint { get => _adminHint; set => SetText(ref _adminHint, value); }
    public string LanguageLabel { get => _languageLabel; set => SetText(ref _languageLabel, value); }

    /// <summary>
    /// The language that is shown in the combobox. Picking another one switches the whole
    /// wizard to that language.
    /// </summary>
    public InstallerLanguageOption? SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (_selectedLanguage == value) return;
            _selectedLanguage = value;
            OnChanged();

            if (value != null) InstallerStrings.SetLanguage(value.Language);
        }
    }
    public string ThemeText { get => _themeText; set => SetText(ref _themeText, value); }
    public string LaunchText { get => _launchText; set => SetText(ref _launchText, value); }
    public string FolderText { get => _folderText; set => SetText(ref _folderText, value); }
    public string CloseText { get => _closeText; set => SetText(ref _closeText, value); }
    public string FinishTitle { get => _finishTitle; set => SetText(ref _finishTitle, value); }
    public string FinishBody { get => _finishBody; set => SetText(ref _finishBody, value); }
    public string InstallNowText { get => _installNowText; set => SetText(ref _installNowText, value); }
    public string RepairText { get => _repairText; set => SetText(ref _repairText, value); }
    public string AdminWarningText { get => _adminWarningText; set => SetText(ref _adminWarningText, value); }
    public string AdminWarningHint { get => _adminWarningHint; set => SetText(ref _adminWarningHint, value); }
    public string ElevateText { get => _elevateText; set => SetText(ref _elevateText, value); }
    public string ShellText { get => _shellText; set => SetText(ref _shellText, value); }
    public string ShellBody { get => _shellBody; set => SetText(ref _shellBody, value); }
    public string MenuText { get => _menuText; set => SetText(ref _menuText, value); }
    public string MenuBody { get => _menuBody; set => SetText(ref _menuBody, value); }
    public string StartText { get => _startText; set => SetText(ref _startText, value); }
    public string StartBody { get => _startBody; set => SetText(ref _startBody, value); }
    public string CancelText { get => _cancelText; set => SetText(ref _cancelText, value); }

    /// <summary>True when the last run of the installer finished without an error.</summary>
    public bool InstallSucceeded
    {
        get => _installSucceeded;
        set { if (_installSucceeded != value) { _installSucceeded = value; OnChanged(); } }
    }

    /// <summary>True when the shell extension is installed.</summary>
    public bool ShellSelected { get => _shellSelected; set { if (_shellSelected != value) { _shellSelected = value; OnChanged(); } } }

    /// <summary>True when the right-click menu of Explorer is installed.</summary>
    public bool MenuSelected { get => _menuSelected; set { if (_menuSelected != value) { _menuSelected = value; OnChanged(); } } }

    /// <summary>True when the services start with Windows.</summary>
    public bool StartSelected { get => _startSelected; set { if (_startSelected != value) { _startSelected = value; OnChanged(); } } }

    /// <summary>How far the installation is, in percent.</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            if (Math.Abs(_progress - value) < 0.01) return;
            _progress = value;
            OnChanged();
            ProgressText = Math.Round(value).ToString() + "%";
        }
    }

    /// <summary>What the installer is doing right now.</summary>
    public string Stage
    {
        get => _stage;
        set { if (_stage != value) { _stage = value; OnChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Adds a line to the log. Safe to call from the thread of the installer.</summary>
    public void AddLog(InstallerLogLevel level, string message)
    {
        void Add()
        {
            Log.Add(new LogItem { Level = level, Message = message });
            LogAppended?.Invoke(this, EventArgs.Empty);
        }

        if (_dispatcher.CheckAccess()) Add();
        else _dispatcher.BeginInvoke(Add);
    }

    /// <summary>Shows the stage of the installer. Safe to call from the thread of the installer.</summary>
    public void SetProgress(string stage, double fraction)
    {
        void Apply()
        {
            Stage = stage;
            Progress = Math.Clamp(fraction, 0, 1) * 100;
            StageText = InstallerStrings.T("install_stage", stage);
        }

        if (_dispatcher.CheckAccess()) Apply();
        else _dispatcher.BeginInvoke(Apply);
    }

    void SetText(ref string field, string value, [CallerMemberName] string? name = null)
    {
        if (field == value) return;
        field = value;
        OnChanged(name);
    }

    void OnChanged([CallerMemberName] string? name = null)
    {
        if (_dispatcher.CheckAccess())
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        else
        {
            _dispatcher.BeginInvoke(() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)));
        }
    }
}
