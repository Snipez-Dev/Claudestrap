namespace Claudestrap.Utility
{
    internal enum ClientStartResult { Started, Exited, TimedOut }

    internal static class ClientStart
    {
        public static async Task<ClientStartResult> WaitAsync(Func<bool> logFound, Func<bool> exited, Func<bool> otherClient,
            CancellationToken ct, int timeoutMs = 35_000, int graceMs = 1500, int intervalMs = 200)
        {
            long start = Environment.TickCount64;
            long? gone = null;

            while (true)
            {
                if (logFound()) return ClientStartResult.Started;

                long now = Environment.TickCount64;
                if (gone is null && exited()) gone = now;
                if (gone is not null && now - gone >= graceMs)
                    return otherClient() ? ClientStartResult.Started : ClientStartResult.Exited;
                if (now - start >= timeoutMs) return ClientStartResult.TimedOut;

                await Task.Delay(intervalMs, ct).ConfigureAwait(false);
            }
        }
    }
}
