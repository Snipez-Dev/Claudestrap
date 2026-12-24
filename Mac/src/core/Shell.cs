namespace Claudestrap.Core;

public static class Shell
{
    public static async Task<(int Code, string Out)> Run(string file, params string[] args)
    {
        var psi = new ProcessStartInfo(file) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string a in args)
            psi.ArgumentList.Add(a);

        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        string text = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return (p.ExitCode, text + await err);
    }
}
