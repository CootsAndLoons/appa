using System.Text.Json.Serialization;

namespace APPA.Domain;

public record ChatResponse
{
    [JsonPropertyName("message")]
    public required string message { get; set; }
}

public record CreateEventResponse
{
    [JsonPropertyName("objective")]
    public required string objective { get; set; }
    
    [JsonPropertyName("what")]
    public required string what { get; set; }
    
    [JsonPropertyName("who")]
    public List<string> who { get; set; } = [];
    
    [JsonPropertyName("where")]
    public string where { get; set; } = "";
    
    [JsonPropertyName("when")]
    public string when { get; set; } = "";
}

public record ApiResponse
{
    [JsonPropertyName("answer")]
    public required object answer { get; set; }
}



