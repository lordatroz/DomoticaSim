using System;
using System.Text.Json.Serialization;

namespace DomoticaSim.Models;

public class Light
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("is_on")]
    public bool IsOn { get; set; }

    [JsonPropertyName("owner")]
    public Guid Owner { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }
}
