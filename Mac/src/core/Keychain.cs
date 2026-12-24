using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Claudestrap.Core;

public static class Keychain
{
    private const string Lib = "/System/Library/Frameworks/Security.framework/Security";
    private const int NotFound = -25300;

    [DllImport(Lib)]
    private static extern int SecKeychainFindGenericPassword(IntPtr keychain, uint serviceLen, byte[] service, uint accountLen, byte[] account, out uint len, out IntPtr data, IntPtr item);
    [DllImport(Lib)]
    private static extern int SecKeychainAddGenericPassword(IntPtr keychain, uint serviceLen, byte[] service, uint accountLen, byte[] account, uint len, byte[] data, IntPtr item);
    [DllImport(Lib)]
    private static extern int SecKeychainItemFreeContent(IntPtr attrs, IntPtr data);

    private static byte[]? _key;

    private static byte[] Key()
    {
        if (_key is not null)
            return _key;

        byte[] service = Encoding.UTF8.GetBytes("Claudestrap"), account = Encoding.UTF8.GetBytes("accounts");
        int res = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)account.Length, account, out uint len, out IntPtr ptr, IntPtr.Zero);

        if (res == 0)
        {
            var found = new byte[len];
            Marshal.Copy(ptr, found, 0, (int)len);
            SecKeychainItemFreeContent(IntPtr.Zero, ptr);
            return _key = found;
        }

        if (res != NotFound)
            throw new CryptographicException($"Keychain access failed ({res}).");

        byte[] key = RandomNumberGenerator.GetBytes(32);
        res = SecKeychainAddGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)account.Length, account, 32, key, IntPtr.Zero);
        if (res != 0)
            throw new CryptographicException($"Could not save to the keychain ({res}).");
        return _key = key;
    }

    public static string Protect(string text)
    {
        byte[] plain = Encoding.UTF8.GetBytes(text), buf = new byte[28 + plain.Length];
        RandomNumberGenerator.Fill(buf.AsSpan(0, 12));
        using var aes = new AesGcm(Key(), 16);
        aes.Encrypt(buf.AsSpan(0, 12), plain, buf.AsSpan(28), buf.AsSpan(12, 16));
        return Convert.ToBase64String(buf);
    }

    public static string? Unprotect(string value)
    {
        try
        {
            byte[] buf = Convert.FromBase64String(value), plain = new byte[buf.Length - 28];
            using var aes = new AesGcm(Key(), 16);
            aes.Decrypt(buf.AsSpan(0, 12), buf.AsSpan(28), buf.AsSpan(12, 16), plain);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or OverflowException)
        {
            App.Logger.WriteLine("Keychain::Unprotect", ex.Message);
            return null;
        }
    }
}
