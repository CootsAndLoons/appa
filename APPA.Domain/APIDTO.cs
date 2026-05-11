using System.Text.Json.Serialization;

namespace APPA.Domain;

public record class AiRequest
{
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; }

    [JsonPropertyName("history")]
    public List<Message> History { get; set; } = new();
}

public class Message
{
    [JsonPropertyName("role")]
    public string Role { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; }
}

public record class AiResponse
{
    [JsonPropertyName("answer")]
    public Answer Answer { get; set; }
}

public class Answer
{
    [JsonPropertyName("response")]
    public Response Response { get; set; }

    [JsonPropertyName("Questions")]
    public List<Question> Questions { get; set; }
}

public class Response
{
    [JsonPropertyName("objectives")]
    public List<string> Objectives { get; set; }

    [JsonPropertyName("tasks")]
    public List<TaskItem> Tasks { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

public class TaskItem
{
    [JsonPropertyName("who")]
    public List<string> Who { get; set; }

    [JsonPropertyName("what")]
    public string What { get; set; }

    [JsonPropertyName("where")]
    public string? Where { get; set; }

    [JsonPropertyName("start_time")]
    public DateTime? StartTime { get; set; }

    [JsonPropertyName("end_time")]
    public DateTime? EndTime { get; set; }
}

public class Question
{
    [JsonPropertyName("field")]
    public string Field { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; }
}