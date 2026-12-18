using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ZidimiAVInstallerEngine;

namespace ZidimiAVInstaller.Converters;

/// <summary>Shows an element when a flag is true.</summary>
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Visibility.Visible;
}

/// <summary>Shows an element when a flag is false.</summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Visibility.Collapsed;
}

/// <summary>The colour of a line in the installation log.</summary>
public sealed class LogLevelToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string key = value is InstallerLogLevel level ? level switch
        {
            InstallerLogLevel.Step => "AccentBrush",
            InstallerLogLevel.Success => "SuccessBrush",
            InstallerLogLevel.Warning => "WarningBrush",
            InstallerLogLevel.Error => "DangerBrush",
            _ => "TextSecondaryBrush"
        } : "TextSecondaryBrush";

        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>The colour of the mark in front of a check of the system check.</summary>
public sealed class CheckStateToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string key = value is Services.CheckState state ? state switch
        {
            Services.CheckState.Pass => "SuccessBrush",
            Services.CheckState.Warning => "WarningBrush",
            _ => "DangerBrush"
        } : "TextSecondaryBrush";

        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>The mark in front of a check of the system check.</summary>
public sealed class CheckStateToIconConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string path = value is Services.CheckState state ? state switch
        {
            Services.CheckState.Pass => "M4 12.5 L9.5 18 L20 6",
            Services.CheckState.Warning => "M12 4 L21.5 20 H2.5 Z M12 10 V14.5 M12 17 V17.5",
            _ => "M6 6 L18 18 M18 6 L6 18"
        } : "M12 11 V17 M12 7 V7.5";

        return Geometry.Parse(path);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>Shows an element when a collection has lines in it.</summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int count && count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>The word behind a state of the system check.</summary>
public sealed class CheckStateToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Services.CheckState state ? state switch
        {
            Services.CheckState.Pass => Services.InstallerStrings.T("check_pass"),
            Services.CheckState.Warning => Services.InstallerStrings.T("check_warning"),
            _ => Services.InstallerStrings.T("check_fail")
        } : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Binding.DoNothing;
}
