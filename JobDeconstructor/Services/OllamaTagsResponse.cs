using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace JobDeconstructor.Services
{
    public class OllamaTagsResponse
    {
        [JsonPropertyName("models")]
        public List<OllamaModelTag> Models { get; set; } = new();
    }

    public class OllamaModelTag
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
