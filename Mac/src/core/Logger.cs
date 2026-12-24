namespace Claudestrap.Core;

public class Logger
{
    private readonly object _lock = new();

    public void WriteLine(string ident, string message)
    {
        string line = $"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ} [{ident}] {message}".Replace(Paths.Home, "~");
        lock (_lock)
        {
            try { File.AppendAllText(Paths.Log, line + "\n"); }
            catch (IOException) { }
        }
    }

    public void WriteException(string ident, Exception ex) => WriteLine(ident, ex.ToString());
}
