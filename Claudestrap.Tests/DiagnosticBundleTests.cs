using Claudestrap.Utility;
using System.IO.Compression;

namespace Claudestrap.Tests;

public class DiagnosticBundleTests
{
    [Fact]
    public void ExportContainsOnlyRedactedLogAndEnvironment()
    {
        string directory = Path.Combine(Path.GetTempPath(), "claudestrap-diagnostics-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string log = Path.Combine(directory, "current.log");
        string zip = Path.Combine(directory, "diagnostics.zip");

        try
        {
            File.WriteAllText(log, "Launcher started\nLaunched Roblox for TestAccount\nGET https://example.test/?token=secret\nReady\n");
            DiagnosticBundle.Create(zip, log, "1.2.2-test");

            using var archive = ZipFile.OpenRead(zip);
            Assert.Equal(new[] { "claudestrap.log", "environment.txt" }, archive.Entries.Select(x => x.FullName).Order());
            using var reader = new StreamReader(archive.GetEntry("claudestrap.log")!.Open());
            string exported = reader.ReadToEnd();
            Assert.Contains("Launcher started", exported);
            Assert.Contains("Ready", exported);
            Assert.DoesNotContain("TestAccount", exported);
            Assert.DoesNotContain("token=secret", exported);
            Assert.Contains("[redacted]", exported);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void MissingCurrentLogDoesNotCreateArchive()
    {
        string zip = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".zip");
        Assert.Throws<FileNotFoundException>(() => DiagnosticBundle.Create(zip, null, "test"));
        Assert.False(File.Exists(zip));
    }
}
