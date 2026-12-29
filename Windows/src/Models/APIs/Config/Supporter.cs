namespace Claudestrap.Models.APIs.Config
{
    public class Supporter
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = null!;

        [JsonPropertyName("Image")]
        public string? Image { get; set; }
    }
}
