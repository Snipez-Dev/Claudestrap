using System.Net.Sockets;

namespace Claudestrap.Core;

public static class Net
{
    public static HttpClient Client(TimeSpan timeout) => new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = async (ctx, ct) =>
        {
            var found = await Dns.GetHostAddressesAsync(ctx.DnsEndPoint.Host, ct);
            return new NetworkStream(await Connect(Mix(found), ctx.DnsEndPoint.Port, ct), true);
        }
    }) { Timeout = timeout };

    private static List<IPAddress> Mix(IPAddress[] all)
    {
        var first = all.Where(a => a.AddressFamily == all[0].AddressFamily).ToList();
        var other = all.Except(first).ToList();
        return first.SelectMany((a, i) => i < other.Count ? new[] { a, other[i] } : new[] { a }).Concat(other.Skip(first.Count)).ToList();
    }

    public static async Task<Socket> Connect(IReadOnlyList<IPAddress> hosts, int port, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var open = new List<Task<Socket>>();
        Exception? last = null;
        for (int i = 0; ;)
        {
            if (i < hosts.Count)
                open.Add(Open(hosts[i++], port, stop.Token));
            else if (open.Count == 0)
                throw last ?? new SocketException((int)SocketError.HostNotFound);

            var wait = Task.Delay(i < hosts.Count ? 250 : Timeout.Infinite, stop.Token);
            var done = await Task.WhenAny(open.Append(wait));
            ct.ThrowIfCancellationRequested();
            if (done is not Task<Socket> t)
                continue;

            open.Remove(t);
            if (t.IsCompletedSuccessfully)
            {
                foreach (var rest in open)
                    _ = rest.ContinueWith(r => { if (r.IsCompletedSuccessfully) r.Result.Dispose(); else _ = r.Exception; });
                stop.Cancel();
                return t.Result;
            }
            last = t.Exception?.InnerException ?? last;
        }
    }

    private static async Task<Socket> Open(IPAddress ip, int port, CancellationToken ct)
    {
        var s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await s.ConnectAsync(ip, port, ct);
            return s;
        }
        catch
        {
            s.Dispose();
            throw;
        }
    }
}
