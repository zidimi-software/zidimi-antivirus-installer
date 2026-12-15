using System;
using System.Windows;
using Microsoft.Win32;

namespace ZidimiAVInstaller.Services;

/// <summary>How the wizard is painted.</summary>
public enum ThemeMode
{
    /// <summary>The theme of Windows.</summary>
    System,
    /// <summary>The light theme.</summary>
    Light,
    /// <summary>The dark theme.</summary>
    Dark
}

/// <summary>
/// Swaps the palette of the SDK between light and dark. The wizard starts with the theme of
/// Windows and the person can pick another one in the sidebar.
/// </summary>
public static class ThemeManager
{
    const string ThemeFolder = "pack://application:,,,/Zidimi.UI.Wpf;component/Themes/";

    /// <summary>The mode that is used now.</summary>
    public static ThemeMode Mode { get; private set; } = ThemeMode.System;

    /// <summary>Puts a palette in place.</summary>
    public static void Apply(ThemeMode mode)
    {
        Mode = mode;
        bool dark = mode == ThemeMode.Dark || (mode == ThemeMode.System && !WindowsUsesLightTheme());

        var application = Application.Current;
        if (application is null) return;

        var dictionaries = application.Resources.MergedDictionaries;
        for (int index = 0; index < dictionaries.Count; index++)
        {
            string source = dictionaries[index].Source?.OriginalString ?? string.Empty;
            if (!source.Contains("Zidimi.UI.Wpf;component/Themes/Light.xaml") &&
                !source.Contains("Zidimi.UI.Wpf;component/Themes/Dark.xaml"))
            {
                continue;
            }

            dictionaries[index] = new ResourceDictionary
            {
                Source = new Uri(ThemeFolder + (dark ? "Dark.xaml" : "Light.xaml"), UriKind.Absolute)
            };
            return;
        }
    }

    /// <summary>True when Windows asks for the light theme.</summary>
    public static bool WindowsUsesLightTheme()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value) return value != 0;
        }
        catch
        {
            // A machine that does not answer keeps the light theme.
        }

        return true;
    }
}
