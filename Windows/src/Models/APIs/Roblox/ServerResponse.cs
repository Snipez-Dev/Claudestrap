namespace Claudestrap.Models.APIs.Roblox
{
    public sealed class ServerResponse
    {
        public List<Server> Data { get; set; } = new();
    }

    public sealed class Server
    {
        public string Id { get; set; } = "";
        public int MaxPlayers { get; set; }
        public int Playing { get; set; }
        public double FPS { get; set; }
        public int Ping { get; set; }
        public bool IsLowestPing { get; set; }
        public string? Tooltip { get; set; }
        public string Region { get; set; } = "";
        public string Age { get; set; } = "";
    }
}
