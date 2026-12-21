using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace LibrarySupport.App;

internal static partial class NativeMethods
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>
    /// 테두리 없는 창도 Windows 11의 둥근 모서리를 쓰게 합니다.
    /// Windows 10 이하에서는 아무 일도 하지 않습니다.
    /// </summary>
    public static void UseRoundedCorners(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SourceInitialized += (_, _) =>
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            {
                return;
            }

            var preference = DwmwcpRound;
            _ = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        };
    }
}
