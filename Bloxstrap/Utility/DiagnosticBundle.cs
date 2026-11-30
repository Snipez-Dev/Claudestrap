using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Claudestrap.Utility;

public static class DiagnosticBundle
{
    private const int MaxLogBytes = 5 * 1024 * 1024;
    private static readonly Regex SensitiveLine = new(
        @"https?://|\.ROBLOSECURITY|cookie|token|ticket|account|user|oauth|authorization|email|[A-Z]:\\|\\\\|\b\S+@\S+\.\S+\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static void Create(string destination, string? logPath, string appVersion)
    {
        if (string.IsNullOrWhiteSpace(logPath) || !File.Exists(logPath))
            throw new FileNotFoundException("No current Claudestrap log is available.");

        string directory = Path.GetDirectoryName(Path.GetFullPath(destination))!;
        string temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.zip");

        try
        {
            using (var archive = ZipFile.Open(temporary, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "environment.txt",
                    $"Claudestrap: {appVersion}\nWindows: {Environment.OSVersion.Version}\n"
                    + $"Architecture: {RuntimeInformation.ProcessArchitecture}\n.NET: {Environment.Version}\n"
                    + $"Created UTC: {DateTime.UtcNow:O}\n");
                WriteEntry(archive, "claudestrap.log", ReadRedactedLog(logPath));
            }

            File.Move(temporary, destination, true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public static string Redact(string log)
    {
        var output = new StringBuilder();
        foreach (string line in log.Split('\n'))
        {
            string clean = line.TrimEnd('\r');
            output.AppendLine(SensitiveLine.IsMatch(clean) ? "[redacted]" : clean);
        }
        return output.ToString();
    }

    private static string ReadRedactedLog(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        bool truncated = file.Length > MaxLogBytes;
        if (truncated)
            file.Seek(-MaxLogBytes, SeekOrigin.End);

        using var reader = new StreamReader(file, Encoding.UTF8, true);
        if (truncated)
            reader.ReadLine();

        string log = reader.ReadToEnd();
        return (truncated ? "[Earlier log lines omitted.]\n" : string.Empty) + Redact(log);
    }

    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
