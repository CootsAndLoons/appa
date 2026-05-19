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
    private readonly EmbeddingEngine _embeddingEngine;
    public AiResponse? AiResult { get; set; }
    public TaskEventService(TaskEventRepository taskEventRepository, HttpClient httpClient, EmbeddingEngine embeddingEngine)
    {
        _taskEventRepository = taskEventRepository;
        _httpClient = httpClient;
        _embeddingEngine = embeddingEngine;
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
                var raw = await response.Content.ReadAsStringAsync();
                Console.WriteLine("RAW JSON: " + raw);
                AiResponse result = JsonSerializer.Deserialize<AiResponse>(raw);

                foreach (var parsed in result.Answer.ParsedTasks)
                {
                    /*
                    if (parsed.Questions.Count > 0)
                        continue;
                    */
                    var taskevent = parsed.Task;
                    switch (parsed.Objective)
                    {
                        case "CreateEvent":
                            var searchText = BuildSearchText(taskevent);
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
                                Embedding = await _embeddingEngine.Embed(searchText),
                                SearchVector = await _taskEventRepository.ComputeSearchVectorAsync(searchText)
                            };
                            await _taskEventRepository.AddAsync(newtask);
                            break;

                        case "QueryEvent":
                            /// RAG
                            /// TF-IDF (not implemented W's)
                            /// formula RRF_score = 1/(k + rank_from_embedding) + 1/(k + rank_from_tfidf)
                            ///  cw 0.0325
                            Console.WriteLine("we are here let's goooooo");
                            Console.WriteLine("---------------------");
                            List<TaskEvent> ragResults = await _taskEventRepository.GetTasks(parsed.Task);
                            foreach (var item in ragResults)
                            {
                                Console.WriteLine(item.Title);
                            }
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

    private static string BuildSearchText(TaskItem task)
    {
        return $"Task: {task.What} " +
               $"Location: {task.Where} " +
               $"Participants: {string.Join(", ", task.Who ?? [])} " +
               $"Time: {task.StartTime:yyyy-MM-dd HH:mm} - {task.EndTime:yyyy-MM-dd HH:mm}";
    }
}
