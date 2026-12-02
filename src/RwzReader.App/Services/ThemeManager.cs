using System.Windows;
using Microsoft.Win32;

namespace RwzReader.App.Services;

public static class ThemeManager
{
    public static bool IsDarkMode { get; private set; }

    public static void ApplyInitialTheme()
    {
        bool dark = DetectSystemDarkMode();
        Apply(dark);
    }

    public static void Toggle()
    {
        Apply(!IsDarkMode);
    }

    private static void Apply(bool dark)
    {
        IsDarkMode = dark;
        var uri = new Uri($"Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative);
        var dictionary = new ResourceDictionary { Source = uri };
        var merged = Application.Current.Resources.MergedDictionaries;
        merged.Clear();
        merged.Add(dictionary);
    }

    private static bool DetectSystemDarkMode()
    {
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int light && light == 0;
        }
        catch
        {
            return false;
        }
    }
}
