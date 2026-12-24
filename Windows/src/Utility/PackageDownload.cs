using System.Buffers;
using System.Net;
using System.Net.Http.Headers;

namespace Claudestrap.Utility
{
    internal sealed class PackageDownload
    {
        private const long MultiPartMinSize = 4L * 1024 * 1024;
        private const int Segments = 4;

        private readonly HttpClient _http;
        private readonly int _bufferSize;
        private readonly Action<long> _progress;
        private readonly Action<string> _log;

        public int MaxAttempts { get; init; } = 10;
        public int RetryDelayMs { get; init; } = 2000;

        public PackageDownload(HttpClient http, int bufferSize, Action<long> progress, Action<string> log)
        {
            _http = http;
            _bufferSize = bufferSize;
            _progress = progress;
            _log = log;
        }

        public async Task RunAsync(string url, string destination, string md5, CancellationToken ct)
        {
            string temp = destination + ".part";

            for (int attempt = 1; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                long received = 0;

                try
                {
                    await FetchAsync(url, temp, attempt == 1, n =>
                    {
                        Interlocked.Add(ref received, n);
                        _progress(n);
                    }, ct).ConfigureAwait(false);

                    string hash = MD5Hash.FromFile(temp);
                    if (!hash.Equals(md5, StringComparison.OrdinalIgnoreCase))
                        throw new ChecksumFailedException($"Checksum mismatch for {Path.GetFileName(url)}: expected {md5}, got {hash}");

                    File.Move(temp, destination, true);
                    return;
                }
                catch (Exception ex)
                {
                    _progress(-Interlocked.Read(ref received));
                    File.Delete(temp);

                    ct.ThrowIfCancellationRequested();
                    bool missing = ex is HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.NotFound };
                    if (missing || attempt >= MaxAttempts || (ex is ChecksumFailedException && attempt > 1))
                    {
                        if (ex is OperationCanceledException)
                            throw new TimeoutException($"Timed out downloading {url}", ex);
                        throw;
                    }

                    _log($"Attempt {attempt}/{MaxAttempts}: {ex.Message}");
                }

                await Task.Delay(Math.Min(RetryDelayMs * attempt, 10_000), ct).ConfigureAwait(false);
            }
        }

        private async Task FetchAsync(string url, string temp, bool allowSegments, Action<long> count, CancellationToken ct)
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            long length = response.Content.Headers.ContentLength ?? 0;
            await using var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);

            if (!allowSegments || length < MultiPartMinSize || !response.Headers.AcceptRanges.Contains("bytes"))
            {
                await using var net = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await CopyAsync(net, file, 0, count, ct).ConfigureAwait(false);
                return;
            }

            response.Dispose();
            file.SetLength(length);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
            long size = length / Segments;

            await Task.WhenAll(Enumerable.Range(0, Segments).Select(async i =>
            {
                try
                {
                    long start = i * size;
                    long end = i == Segments - 1 ? length - 1 : start + size - 1;
                    using var req = new HttpRequestMessage(HttpMethod.Get, url);
                    req.Headers.Range = new RangeHeaderValue(start, end);

                    using var part = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
                    if (part.StatusCode != HttpStatusCode.PartialContent)
                        throw new HttpRequestException($"Range request returned {(int)part.StatusCode}", null, part.StatusCode);

                    await using var net = await part.Content.ReadAsStreamAsync(stop.Token).ConfigureAwait(false);
                    await CopyAsync(net, file, start, count, stop.Token).ConfigureAwait(false);
                }
                catch
                {
                    stop.Cancel();
                    throw;
                }
            })).ConfigureAwait(false);
        }

        private async Task CopyAsync(Stream net, FileStream file, long position, Action<long> count, CancellationToken ct)
        {
            byte[] buf = ArrayPool<byte>.Shared.Rent(_bufferSize);
            try
            {
                int read;
                while ((read = await net.ReadAsync(buf.AsMemory(0, _bufferSize), ct).ConfigureAwait(false)) > 0)
                {
                    await RandomAccess.WriteAsync(file.SafeFileHandle, buf.AsMemory(0, read), position, ct).ConfigureAwait(false);
                    position += read;
                    count(read);
                }
            }
            finally { ArrayPool<byte>.Shared.Return(buf); }
        }
    }
}
