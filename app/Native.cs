using System.Runtime.InteropServices;

namespace Lockpick;

/// <summary>Win11 DWM helpers for rounded window corners on frameless windows.</summary>
internal static class Native
{
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    /// <summary>Render the native title bar in dark mode (Win10 2004+ / Win11).</summary>
    public static void UseDarkTitleBar(IntPtr hwnd)
    {
        try
        {
            int on = 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));
        }
        catch
        {
            // Older OS — ignore.
        }
    }

    private enum DwmWindowCornerPreference
    {
        Default = 0,
        DoNotRound = 1,
        Round = 2,
        RoundSmall = 3,
    }

    /// <summary>Ask DWM to round the window's corners (no-op on Windows 10).</summary>
    public static void RoundCorners(IntPtr hwnd)
    {
        try
        {
            int pref = (int)DwmWindowCornerPreference.Round;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
        }
        catch
        {
            // Older OS without the attribute — ignore.
        }
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
