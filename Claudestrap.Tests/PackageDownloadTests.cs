using System.Net;
using System.Net.Http.Headers;
using Claudestrap.Utility;

public class PackageDownloadTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("claudestrap-pkg").FullName;
    private string Target => Path.Combine(_dir, "package.zip");
    private long _progress;

    public void Dispose() => Directory.Delete(_dir, true);

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reply) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            return reply(request, ct);
        }
    }

    private static byte[] Data(int size)
    {
        var data = new byte[size];
        new Random(7).NextBytes(data);
        return data;
    }

    private static HttpResponseMessage Serve(HttpRequestMessage req, byte[] data, bool ranges)
    {
        var range = req.Headers.Range?.Ranges.Single();
        bool partial = ranges && range is not null;
        int from = partial ? (int)range!.From! : 0, to = partial ? (int)range!.To! : data.Length - 1;
        var res = new HttpResponseMessage(partial ? HttpStatusCode.PartialContent : HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(data, from, to - from + 1)
        };
        res.Headers.AcceptRanges.Add("bytes");
        return res;
    }

    private Task Run(Handler handler, byte[] expected, TimeSpan? timeout = null, int attempts = 3, CancellationToken ct = default)
    {
        var http = new HttpClient(handler) { Timeout = timeout ?? TimeSpan.FromSeconds(20) };
        var download = new PackageDownload(http, 64 * 1024, n => Interlocked.Add(ref _progress, n), _ => { }) { MaxAttempts = attempts, RetryDelayMs = 1 };
        return download.RunAsync("https://example.test/package.zip", Target, MD5Hash.FromBytes(expected), ct);
    }

    [Theory]
    [InlineData(200_000)]
    [InlineData(6_000_001)]
    public async Task CompleteFileIsSavedAndProgressMatchesItsSize(int size)
    {
        var data = Data(size);
        await Run(new Handler((r, _) => Task.FromResult(Serve(r, data, true))), data);
        Assert.Equal(data, File.ReadAllBytes(Target));
        Assert.Equal(size, _progress);
    }

    [Fact]
    public async Task ServerIgnoringRangesFallsBackToOneStream()
    {
        var data = Data(6_000_001);
        await Run(new Handler((r, _) => Task.FromResult(Serve(r, data, false))), data);
        Assert.Equal(data, File.ReadAllBytes(Target));
        Assert.Equal(data.Length, _progress);
    }

    [Fact]
    public async Task TimeoutIsAnErrorAndNotASilentSuccess()
    {
        var handler = new Handler(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; });
        await Assert.ThrowsAsync<TimeoutException>(() => Run(handler, Data(10), TimeSpan.FromMilliseconds(50), 2));
        Assert.Equal(2, handler.Calls);
        Assert.False(File.Exists(Target));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task MissingPackageFailsAtOnce(HttpStatusCode code)
    {
        var handler = new Handler((_, _) => Task.FromResult(new HttpResponseMessage(code)));
        await Assert.ThrowsAsync<HttpRequestException>(() => Run(handler, Data(10)));
        Assert.Equal(1, handler.Calls);
        Assert.False(File.Exists(Target));
    }

    [Fact]
    public async Task ServerErrorIsRetried()
    {
        var data = Data(1000);
        int n = 0;
        var handler = new Handler((r, _) => Task.FromResult(++n == 1 ? new HttpResponseMessage(HttpStatusCode.BadGateway) : Serve(r, data, true)));
        await Run(handler, data);
        Assert.Equal(data, File.ReadAllBytes(Target));
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task WrongContentIsRejectedAndProgressIsTakenBack()
    {
        await Assert.ThrowsAsync<ChecksumFailedException>(() => Run(new Handler((r, _) => Task.FromResult(Serve(r, Data(1000), true))), Data(500)));
        Assert.False(File.Exists(Target));
        Assert.Equal(0, _progress);
        Assert.Empty(Directory.GetFiles(_dir));
    }

    [Fact]
    public async Task CancellingStopsTheDownload()
    {
        using var cts = new CancellationTokenSource(50);
        var handler = new Handler(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Run(handler, Data(10), ct: cts.Token));
        Assert.Equal(1, handler.Calls);
    }
}
