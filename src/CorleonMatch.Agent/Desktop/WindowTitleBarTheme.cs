using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace CorleonMatch.Agent.Desktop;

/// <summary>Applies window title bar appearance.</summary>
internal static class WindowTitleBarTheme
{
    public static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        int darkMode = 1;
        if (DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref darkMode, sizeof(int));

        // Unsupported attributes on older versions of Windows leave the native chrome intact.
        int caption = 0x0017110D;
        int border = 0x003C322B;
        int text = 0x00F5F3F1;
        DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
        DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
        DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
