using System.Runtime.InteropServices;

namespace Claudestrap.Core;

public static class Links
{
    private const string Id = "io.github.snipez-dev.claudestrap", RobloxId = "com.roblox.RobloxPlayer";
    private const string Foundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation", Services = "/System/Library/Frameworks/CoreServices.framework/CoreServices";
    private const uint Utf8 = 0x08000100;
    private static readonly string[] Schemes = { "roblox-player", "roblox" };

    [DllImport(Foundation)]
    private static extern IntPtr CFStringCreateWithCString(IntPtr alloc, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, uint encoding);
    [DllImport(Foundation)]
    private static extern byte CFStringGetCString(IntPtr text, byte[] buf, nint size, uint encoding);
    [DllImport(Foundation)]
    private static extern void CFRelease(IntPtr obj);
    [DllImport(Services)]
    private static extern IntPtr LSCopyDefaultHandlerForURLScheme(IntPtr scheme);
    [DllImport(Services)]
    private static extern int LSSetDefaultHandlerForURLScheme(IntPtr scheme, IntPtr bundle);

    private static string? Handler(string scheme)
    {
        IntPtr name = CFStringCreateWithCString(IntPtr.Zero, scheme, Utf8), res = LSCopyDefaultHandlerForURLScheme(name);
        CFRelease(name);
        if (res == IntPtr.Zero)
            return null;

        var buf = new byte[512];
        bool ok = CFStringGetCString(res, buf, buf.Length, Utf8) != 0;
        CFRelease(res);
        return ok ? System.Text.Encoding.UTF8.GetString(buf, 0, Array.IndexOf(buf, (byte)0)) : null;
    }

    public static bool Mine() => OperatingSystem.IsMacOS() && Schemes.All(s => string.Equals(Handler(s), Id, StringComparison.OrdinalIgnoreCase));

    public static void Take(bool on)
    {
        foreach (string scheme in Schemes)
        {
            IntPtr name = CFStringCreateWithCString(IntPtr.Zero, scheme, Utf8), app = CFStringCreateWithCString(IntPtr.Zero, on ? Id : RobloxId, Utf8);
            int res = LSSetDefaultHandlerForURLScheme(name, app);
            CFRelease(name);
            CFRelease(app);
            if (res != 0)
                throw new RobloxException($"macOS did not change the program for Roblox links ({res}).");
        }
    }
}
