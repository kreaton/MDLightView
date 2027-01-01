using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace MarkdownView.Services;

/// <summary>Applies the Fluent light/dark theme and tells documents when it changes.</summary>
public static class ThemeService
{
    private const int DwmUseImmersiveDarkMode = 20;

    public static bool IsDark { get; private set; }

    /// <summary>Raised when the effective light/dark theme flips.</summary>
    public static event Action? Changed;

    public static void Initialize()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)
                Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
        Apply();
    }

    public static void Apply()
    {
        var preference = Settings.Current.Theme;
        bool dark = preference switch
        {
            ThemePreference.Dark => true,
            ThemePreference.Light => false,
            _ => SystemUsesDarkTheme()
        };

        if (SystemParameters.HighContrast)
            dark = false;

        var app = Application.Current;
        if (app != null)
        {
            app.ThemeMode = preference switch
            {
                ThemePreference.Dark => ThemeMode.Dark,
                ThemePreference.Light => ThemeMode.Light,
                _ => ThemeMode.System
            };
            ApplyPalette(app.Resources, dark);
            foreach (Window window in app.Windows)
                ApplyTitleBar(window, dark);
        }

        bool changed = dark != IsDark;
        IsDark = dark;
        if (changed)
            Changed?.Invoke();
    }

    public static void ApplyTitleBar(Window window, bool? dark = null)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
            return;
        int value = (dark ?? IsDark) ? 1 : 0;
        DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref value, sizeof(int));
    }

    private static void ApplyPalette(ResourceDictionary resources, bool dark)
    {
        void Set(string key, string light, string darkColor)
        {
            var brush = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(dark ? darkColor : light));
            brush.Freeze();
            resources[key] = brush;
        }

        Set("AppStripBrush", "#F3F3F3", "#202020");
        Set("AppTabSelectedBrush", "#FFFFFF", "#2D2D2D");
        Set("AppTabHoverBrush", "#E7E7E7", "#333333");
        Set("AppAccentBrush", "#4F46E5", "#8B87F5");
        Set("AppDividerBrush", "#E1E1E1", "#3A3A3A");
        Set("AppMutedTextBrush", "#5F6368", "#A6A6A6");
        Set("AppCardBrush", "#FFFFFF", "#2B2B2B");
        Set("AppErrorBrush", "#C42B1C", "#FF99A4");

        // The title bar: the greys of the app icon's page with its black ink, darkening to the right;
        // dark greys with white text in dark mode.
        Set("AppTitleTextBrush", "#000000", "#FFFFFF");
        Set("AppTitleHoverBrush", "#1F000000", "#26FFFFFF");
        Set("AppTitlePressedBrush", "#33000000", "#40FFFFFF");
        Set("AppTitleSeparatorBrush", "#4D000000", "#59FFFFFF");
        var bar = new System.Windows.Media.LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        foreach (var (light, darkColor, offset) in new[] { ("#D3D0D9", "#625E6C", 0.0), ("#B3AFBC", "#423F4A", 1.0) })
            bar.GradientStops.Add(new System.Windows.Media.GradientStop(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(dark ? darkColor : light), offset));
        bar.Freeze();
        resources["AppTitleBarBrush"] = bar;
    }

    private static bool SystemUsesDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
