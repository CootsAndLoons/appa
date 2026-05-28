using System;
using System.Net.Http.Json;
using System.Text.Json;
using APPA.DAL;
using APPA.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using NuGet.Common;
using Microsoft.AspNetCore.Http.Timeouts;

namespace APPA.BLL;

public class TaskEventService
{
    private readonly HttpClient _httpClient;
    private readonly TaskEventRepository _taskEventRepository;
    private readonly ChatSessionRepository _chatSessionRepository;
    private readonly EmbeddingEngine _embeddingEngine;
    public AiResponse? AiResult { get; set; }
    public TaskEventService(TaskEventRepository taskEventRepository, ChatSessionRepository chatSessionRepository, HttpClient httpClient, EmbeddingEngine embeddingEngine)
    {
        _taskEventRepository = taskEventRepository;
        _chatSessionRepository = chatSessionRepository;
        _httpClient = httpClient;
        _embeddingEngine = embeddingEngine;
    }

    public async Task<(string Message, Guid SessionId)> HandleUserInput(string input, string userId, Guid? sessionId = null)
    {
        try
        {
            ChatSession session;
            if (sessionId.HasValue)
            {
                session = await _chatSessionRepository.GetByIdAsync(sessionId.Value)
                    ?? await _chatSessionRepository.CreateAsync(userId);
            }
            else
            {
                session = await _chatSessionRepository.CreateAsync(userId);
            }

            var requestBody = new AiRequest { Prompt = input, History = session.Messages };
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
                            Console.WriteLine();
                            List<TaskEvent> ragResults = await _taskEventRepository.GetTasks(parsed.Task);
                            List<TaskEvent> tfidfResults = await _taskEventRepository.GetTasksByTextRank(parsed.Task);

                            double k = 0.60;
                            double threshold = 0.0325;
                            var scored = new List<(TaskEvent Event, double Score)>();
                            for (int i = 0; i < ragResults.Count; i++)
                            {
                                for (int j = 0; j < tfidfResults.Count; j++)
                                {
                                    if (ragResults[i].Id == tfidfResults[j].Id)
                                    {
                                        double rrfScore = 1.0 / (k + (i + 1)) + 1.0 / (k + (j + 1));
                                        if (rrfScore > threshold)
                                            scored.Add((ragResults[i], rrfScore));
                                        break;
                                    }
                                }
                            }

                            scored.Sort((a, b) => b.Score.CompareTo(a.Score));

                            foreach (var (item, score) in scored)
                            {
                                Console.WriteLine($"{item.Title} (RRF: {score:F4})");
                            }
                            break;

                        case "Chat":
                            break;

                    }
                }

                var assistantMessage = result.Answer.Message ?? "Empty response.";

                session.Messages.Add(new Message { Role = "user", Content = input });
                session.Messages.Add(new Message { Role = "assistant", Content = assistantMessage });
                await _chatSessionRepository.UpdateAsync(session);

                return (assistantMessage, session.Id);
            }
            return ("Sorry, I couldn't process your request.", session.Id);
        }
        catch (Exception ex)
        {
            return ($"Error: {ex.Message}", sessionId ?? Guid.Empty);
        }
    }

    public async Task<List<TaskEvent>> GetTasksForCalendar()
    {
        return await _taskEventRepository.GetTasksForCalendar();
    }

    private static string BuildSearchText(TaskItem task)
    {
        return $"Task: {task.What} " +
               $"Location: {task.Where} " +
               $"Participants: {string.Join(", ", task.Who ?? [])} " +
               $"Time: {task.StartTime:yyyy-MM-dd HH:mm} - {task.EndTime:yyyy-MM-dd HH:mm}";
    }
}
