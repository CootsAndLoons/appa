using System;
using System.Net.Http.Json;
using System.Text.Json;
using APPA.DAL;
using APPA.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using NuGet.Common;

namespace APPA.BLL;

public class TaskEventService
{
    private readonly HttpClient _httpClient;
    private readonly TaskEventRepository _taskEventRepository;
    private readonly EmbeddingService _embeddingService;
    public AiResponse? AiResult { get; set; }
    public TaskEventService(TaskEventRepository taskEventRepository, HttpClient httpClient, EmbeddingService embeddingService)
    {
        _taskEventRepository = taskEventRepository;
        _httpClient = httpClient;
        _embeddingService = embeddingService;

    }

    public async Task<string> HandleUserInput(string input, string userId)
    {
        try
        {
            // don't forget to do the history
            var requestBody = new AiRequest { Prompt = input, History = [] };
            var response = await _httpClient.PostAsJsonAsync("Parse/", requestBody);
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Yipepeeeee");
                AiResponse result = await response.Content.ReadFromJsonAsync<AiResponse>();

                foreach (var parsed in result.Answer.ParsedTasks)
                {
                    if (parsed.Questions.Count > 0)
                        continue;

                    var taskevent = parsed.Task;
                    switch (parsed.Objective)
                    {
                        case "CreateEvent":
                            Console.WriteLine("---------");
                            Console.WriteLine(userId);
                            Console.WriteLine("---------");
                            var newtask = new TaskEvent
                            {
                                UserId = userId,
                                Title = taskevent.What,
                                Objective = parsed.Objective,
                                Who = taskevent.Who ?? [],
                                Where = taskevent.Where,
                                StartTime = taskevent.StartTime.HasValue ? DateTime.SpecifyKind(taskevent.StartTime.Value, DateTimeKind.Utc) : DateTime.UtcNow,
                                EndTime = taskevent.EndTime.HasValue ? DateTime.SpecifyKind(taskevent.EndTime.Value, DateTimeKind.Utc) : DateTime.UtcNow.AddHours(2),
                                IsCompleted = false,
                                Embedding = await _embeddingService.Embed(
                                    $"Task: {taskevent.What} " +
                                    $"Location: {taskevent.Where} " +
                                    $"Participants: {string.Join(", ", taskevent.Who ?? [])} " +
                                    $"Time: {taskevent.StartTime:yyyy-MM-dd HH:mm} - {taskevent.EndTime:yyyy-MM-dd HH:mm}"
                                )
                            };
                            await _taskEventRepository.AddAsync(newtask);
                            break;
                    }
                }

                return result.Answer.Message ?? "Empty response.";
            }
            return "Sorry, I couldn't process your request.";
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }
}
