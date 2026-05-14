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
            var response = await _httpClient.PostAsJsonAsync("Create/", requestBody);
            if (response.IsSuccessStatusCode)
            {

                AiResponse result = await response.Content.ReadFromJsonAsync<AiResponse>();
                List<string> intents = result.Answer.Response.Objectives;
                List<TaskItem> taskevents = result.Answer.Response.Tasks;
                foreach (string item in intents)
                {
                    switch (item)
                    {
                        case "CreateEvent":
                            foreach (var taskevent in taskevents)
                            {
                                var newtask = new TaskEvent
                                {
                                    UserId = userId,
                                    Title = taskevent.What ?? "soccer game",
                                    Objective = item,
                                    Who = taskevent.Who ?? ["mom"],
                                    Where = taskevent.Where ?? "Eindhoven",
                                    StartTime = taskevent.StartTime.HasValue ? DateTime.SpecifyKind(taskevent.StartTime.Value, DateTimeKind.Utc) : DateTime.UtcNow,
                                    EndTime = taskevent.EndTime.HasValue ? DateTime.SpecifyKind(taskevent.EndTime.Value, DateTimeKind.Utc) : DateTime.UtcNow.AddHours(2),
                                    IsCompleted = false,
                                    Embedding = await _embeddingService.Embed(
                                                                                $"Task: {taskevent.What} " +
                                                                                $"Location: {taskevent.Where} " +
                                                                                $"Participants: {string.Join(", ", taskevent.Who)} " +
                                                                                $"Time: {taskevent.StartTime:yyyy-MM-dd HH:mm} - {taskevent.EndTime:yyyy-MM-dd HH:mm}"
                                                                            )
                                };
                                await _taskEventRepository.AddAsync(newtask);
                                Console.WriteLine("yipeeee");
                            }
                            break;


                    }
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
