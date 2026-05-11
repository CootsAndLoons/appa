using System;
using System.Net.Http.Json;
using System.Text.Json;
using APPA.DAL;
using APPA.Domain;

namespace APPA.BLL;

public class TaskEventService
{
    private readonly HttpClient _httpClient;
    private readonly TaskEventRepository _taskEventRepository;
    public AiResponse? AiResult { get; set; }
    public TaskEventService(TaskEventRepository taskEventRepository, HttpClient httpClient)
    {
        _taskEventRepository = taskEventRepository;
        _httpClient = httpClient;
    }

    public async Task<string> HandleUserInput(string input, string userId)
    {
        try
        {
            // don't forget to do the history
            var requestBody = new AiRequest { Prompt = input, History = [] };
            var response = await _httpClient.PostAsJsonAsync("Create/", requestBody);
            if (response.IsSuccessStatusCode)
            {
                /*
                    var content = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(content);
                    var answerElement = doc.RootElement.GetProperty("answer");
                    var answerJson = answerElement.GetRawText();
                    if (answerElement.TryGetProperty("objective", out var objectiveElement))
                    {
                        var createResponse = JsonSerializer.Deserialize<CreateEventResponse>(answerJson);
                        if (createResponse != null)
                        {
                            var taskEvent = new TaskEvent
                            {
                                UserId = userId,
                                What = createResponse.what,
                                Objective = createResponse.objective,
                                Who = string.Join(", ", createResponse.who ?? []),
                                Where = createResponse.where,
                                When = createResponse.when,
                                IsCompleted = false
                            };

                            await _taskEventRepository.AddAsync(taskEvent);
                            return $"Event created: {taskEvent.What}";
                        }
                    }
                    else if (answerElement.TryGetProperty("message", out var messageElement))
                    {
                        var chatResponse = JsonSerializer.Deserialize<ChatResponse>(answerJson);
                        return chatResponse?.message ?? "No message";
                    }
                */
                System.Console.WriteLine(response);
                AiResponse result = await response.Content.ReadFromJsonAsync<AiResponse>();
                List<string> intents = result.Answer.Response.Objectives;
                foreach (string item in intents)
                {
                    Console.WriteLine(item);
                }


                return result.Answer.Response.Message ?? "Empty response.";
            }
            return "Sorry, I couldn't process your request.";
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }
}
