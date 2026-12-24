using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KatanaRGB;

internal static class WindowThemeHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWCP_ROUND = 2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    /// <summary>
    /// Applies Windows 11 dark DWM attributes (dark titlebar, custom caption/border color, rounded corners).
    /// Gracefully ignored on older Windows builds.
    /// </summary>
    public static void ApplyDarkDwm(Window window, bool setCaptionColor = true)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int useDark = 1;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));

        int round = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

        // Subtle dark slate border (#2D3446 in COLORREF 0x00BBGGRR)
        int borderColor = 0x0046342D;
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

        if (setCaptionColor)
        {
            // Deep obsidian caption (#11141B in COLORREF 0x00BBGGRR)
            int captionColor = 0x001B1411;
            DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
        }
    }
}
