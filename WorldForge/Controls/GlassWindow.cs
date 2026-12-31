using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace WorldForge.Controls;

public static class GlassWindow
{
    private const int UseImmersiveDarkMode = 20;
    private const int WindowCornerPreference = 33;
    private const int SystemBackdropType = 38;
    private const int RoundCorners = 2;
    private const int NoBackdrop = 1;
    private const int DesktopAcrylic = 3;

    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(GlassWindow), new PropertyMetadata(false, OnEnabledChanged));

    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Window window) return;

        if ((bool)args.NewValue)
        {
            window.SourceInitialized += OnSourceInitialized;
            window.Loaded += OnLoaded;
            Apply(window);
        }
        else
        {
            window.SourceInitialized -= OnSourceInitialized;
            window.Loaded -= OnLoaded;
            Apply(window);
        }
    }

    private static void OnSourceInitialized(object? sender, EventArgs args) => Apply((Window)sender!);

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (((Window)sender).Content is FrameworkElement content) Motion.Reveal(content);
    }

    public static void Refresh()
    {
        if (Application.Current == null) return;
        foreach (Window window in Application.Current.Windows)
            if (GetEnabled(window)) Apply(window);
    }

    private static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero || HwndSource.FromHwnd(handle)?.CompositionTarget is not { } target)
            return;

        bool glass = false;
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int dark = Application.Current.TryFindResource("LightTheme") is true ? 0 : 1;
            DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref dark, sizeof(int));
            int corner = RoundCorners;
            DwmSetWindowAttribute(handle, WindowCornerPreference, ref corner, sizeof(int));
        }

        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
        {
            bool requested = GetEnabled(window) && Application.Current.TryFindResource("Glass") is not false
                && !SystemParameters.HighContrast;
            int backdrop = requested ? DesktopAcrylic : NoBackdrop;
            var margins = requested ? new Margins(-1) : new Margins(0);
            glass = DwmSetWindowAttribute(handle, SystemBackdropType, ref backdrop, sizeof(int)) >= 0
                && DwmExtendFrameIntoClientArea(handle, ref margins) >= 0 && requested;

            if (!glass)
            {
                backdrop = NoBackdrop;
                margins = new Margins(0);
                DwmSetWindowAttribute(handle, SystemBackdropType, ref backdrop, sizeof(int));
                DwmExtendFrameIntoClientArea(handle, ref margins);
            }
        }

        target.BackgroundColor = glass ? Colors.Transparent : Colors.Black;
        window.SetResourceReference(Window.BackgroundProperty, glass ? "GlassGround" : "Ground");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
        public Margins(int value) => Left = Right = Top = Bottom = value;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
}
