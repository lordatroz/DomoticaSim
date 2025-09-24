using System;
using System.Text.Json.Serialization;

namespace DomoticaSim.Models;

public class LightEvent
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("light_id")]
    public long LightId { get; set; }

    [JsonPropertyName("user_id")]
    public Guid UserId { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; } = "ON";

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }
}
