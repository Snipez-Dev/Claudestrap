using System.Runtime.InteropServices;

namespace Claudestrap.Utility
{
    public static class RobloxForeground
    {
        private static IntPtr _lastWindow;
        private static bool _lastResult;

        public static bool IsActive() => IsActive(out _);

        public static bool IsActive(out IntPtr hwnd)
        {
            hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;
            if (hwnd == _lastWindow) return _lastResult;

            GetWindowThreadProcessId(hwnd, out uint pid);
            string? path = RobloxProcessDetector.GetExecutablePath((int)pid);
            string name = Path.GetFileNameWithoutExtension(path ?? "");

            _lastResult = name.Equals(App.RobloxPlayerAppName, StringComparison.OrdinalIgnoreCase)
                || (name.Equals("eurotrucks2", StringComparison.OrdinalIgnoreCase) && RobloxFileNames.IsRobloxProcess(name, path));
            _lastWindow = hwnd;
            return _lastResult;
        }

        public static bool TryGetClientCenter(out System.Windows.Point center)
        {
            center = default;
            if (!IsActive(out IntPtr hwnd) || !GetClientRect(hwnd, out var rect)) return false;

            var pt = new POINT { X = rect.Right / 2, Y = rect.Bottom / 2 };
            if (rect.Right == 0 || !ClientToScreen(hwnd, ref pt)) return false;

            center = new System.Windows.Point(pt.X, pt.Y);
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CLIENTRECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out CLIENTRECT rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);
    }
}
