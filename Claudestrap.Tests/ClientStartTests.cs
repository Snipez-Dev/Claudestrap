using System.Diagnostics;
using Claudestrap.Utility;

public class ClientStartTests
{
    private static Task<ClientStartResult> Wait(Func<bool> log, Func<bool> exited, bool other = false, int timeout = 3000) =>
        ClientStart.WaitAsync(log, exited, () => other, default, timeout, 100, 10);

    [Fact]
    public async Task CrashIsNoticedLongBeforeTheTimeout()
    {
        var sw = Stopwatch.StartNew();
        Assert.Equal(ClientStartResult.Exited, await Wait(() => false, () => true));
        Assert.True(sw.ElapsedMilliseconds < 1500);
    }

    [Fact]
    public async Task HandingOverToAnOpenClientIsNoCrash() =>
        Assert.Equal(ClientStartResult.Started, await Wait(() => false, () => true, other: true));

    [Fact]
    public async Task LogFileMeansStarted() => Assert.Equal(ClientStartResult.Started, await Wait(() => true, () => false));

    [Fact]
    public async Task LogThatArrivesShortlyAfterTheExitCounts()
    {
        int calls = 0;
        Assert.Equal(ClientStartResult.Started, await Wait(() => ++calls > 3, () => true));
    }

    [Fact]
    public async Task SlowClientRunsIntoTheTimeout() =>
        Assert.Equal(ClientStartResult.TimedOut, await Wait(() => false, () => false, timeout: 200));

    [Theory]
    [InlineData("0.751_Player_AB441_CrashHandler_last.log", false)]
    [InlineData("0.751_Player_40A7D_last.log", true)]
    public void CrashHandlerLogIsNotTheClientLog(string name, bool expected) => Assert.Equal(expected, RobloxFileNames.IsLogFor(name, false));
}
