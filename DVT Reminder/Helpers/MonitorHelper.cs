using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;

namespace DVTReminder.Helpers;

public static class MonitorHelper
{
    public static List<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();
        var screens = Screen.AllScreens;

        for (int i = 0; i < screens.Length; i++)
        {
            var screen = screens[i];
            monitors.Add(new MonitorInfo
            {
                Index = i,
                Name = screen.Primary ? $"Monitor {i + 1} (Primary)" : $"Monitor {i + 1}",
                Bounds = screen.WorkingArea
            });
        }

        return monitors;
    }

    public static void CenterWindowOnMonitor(Window window, int monitorIndex)
    {
        var screens = Screen.AllScreens;
        if (screens.Length == 0) return;

        if (monitorIndex < 0 || monitorIndex >= screens.Length)
            monitorIndex = 0;

        var workAreaPx = screens[monitorIndex].WorkingArea; // pixels

        // Ensure window handle exists
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        // Ensure layout measured (gives sensible ActualWidth/ActualHeight in DIPs)
        window.UpdateLayout();

        // Get DPI for the target monitor
        var hMonitor = MonitorFromPoint(new POINT(workAreaPx.Left + 1, workAreaPx.Top + 1), MONITOR_DEFAULTTONEAREST);
        uint dpiX = 96, dpiY = 96;
        if (GetDpiForMonitor(hMonitor, MonitorDpiType.MDT_EFFECTIVE_DPI, out dpiX, out dpiY) != 0)
            dpiX = dpiY = 96;

        double scaleX = dpiX / 96.0;
        double scaleY = dpiY / 96.0;

        // Convert window size (DIPs) to pixels for the target monitor
        int windowWidthPx = (int)Math.Round(window.ActualWidth * scaleX);
        int windowHeightPx = (int)Math.Round(window.ActualHeight * scaleY);

        int leftPx = workAreaPx.Left + (workAreaPx.Width - windowWidthPx) / 2;
        int topPx = workAreaPx.Top + (workAreaPx.Height - windowHeightPx) / 2;

        // Position using Win32 API in pixels - bypasses WPF coordinate conversion
        SetWindowPos(hwnd, IntPtr.Zero, leftPx, topPx, 0, 0,
            SWP_NOZORDER | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    // ---- P/Invoke ----

    private const int MONITOR_DEFAULTTONEAREST = 2;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
        public POINT(int x, int y) { X = x; Y = y; }
    }

    private enum MonitorDpiType
    {
        MDT_EFFECTIVE_DPI = 0,
        MDT_ANGULAR_DPI = 1,
        MDT_RAW_DPI = 2,
        MDT_DEFAULT = MDT_EFFECTIVE_DPI
    }

    [DllImport("User32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, int dwFlags);

    [DllImport("Shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, MonitorDpiType dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}

public class MonitorInfo
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public System.Drawing.Rectangle Bounds { get; set; }
}