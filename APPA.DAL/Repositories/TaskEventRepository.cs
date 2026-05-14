using APPA;
using APPA.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using Npgsql;
using System;
using System.Configuration;
using Pgvector;

namespace APPA.DAL;

public class TaskEventRepository
{
    private readonly AppaContext _appaContext;
    private readonly IConfiguration _configuration;
    private readonly EmbeddingService _embeddingService;
    public TaskEventRepository(AppaContext appaContext)
    {
        _appaContext = appaContext;
    }

    public async Task AddAsync(TaskEvent taskEvent)
    {
        _appaContext.Add(taskEvent);
        await _appaContext.SaveChangesAsync();
    }

    public async Task<List<TaskEvent>> GetTasks(
        string? what,
        string? who,
        DateTime? startTime,
        DateTime? endTime,
        string? location)
    {
        var sql = @"SELECT Id, UserId, Title, Objective, Who, ""Where"", StartTime, EndTime, IsCompleted 
                FROM Taskitems e WHERE 1=1";

        string[]? whoArray = null;

        if (!string.IsNullOrWhiteSpace(who))
        {
            sql += " AND e.\"Who\" && @who ";

            whoArray = who
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .ToArray();
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            sql += " AND e.Where ILIKE @location ";
        }

        if (startTime.HasValue)
            sql += " AND e.EndTime >= @startTime ";

        if (endTime.HasValue)
            sql += " AND e.StartTime <= @endTime ";

        bool useVector = !string.IsNullOrWhiteSpace(what);

        if (useVector)
        {
            sql += " ORDER BY e.embedding <=> @embedding ";
            sql += " LIMIT 3";
        }
        else
        {
            sql += " ORDER BY e.StartTime ASC ";
        }
        await using var connection =
            new NpgsqlConnection(_configuration.GetConnectionString("DefaultConnection"));

        await connection.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, connection);

        if (whoArray != null)
            cmd.Parameters.AddWithValue("who", whoArray);

        if (!string.IsNullOrWhiteSpace(location))
            cmd.Parameters.AddWithValue("location", $"%{location.ToLower()}%");

        if (startTime.HasValue)
            cmd.Parameters.AddWithValue("startTime", startTime.Value);

        if (endTime.HasValue)
            cmd.Parameters.AddWithValue("endTime", endTime.Value);

        if (useVector)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(what))
                parts.Add($"Task: {what}");

            if (!string.IsNullOrWhiteSpace(who))
                parts.Add($"Participants: {who}");

            if (!string.IsNullOrWhiteSpace(location))
                parts.Add($"Location: {location}");

            if (startTime.HasValue || endTime.HasValue)
            {
                string timeText;

                if (startTime.HasValue && endTime.HasValue)
                {
                    timeText =
                        $"Time: {startTime:yyyy-MM-dd HH:mm} - {endTime:yyyy-MM-dd HH:mm}";
                }
                else if (startTime.HasValue)
                {
                    timeText =
                        $"Time: {startTime:yyyy-MM-dd HH:mm}";
                }
                else
                {
                    timeText =
                        $"Time: {endTime:yyyy-MM-dd HH:mm}";
                }

                parts.Add(timeText);
            }

            var embeddingText = string.Join(" ", parts);

            var embeddingArray = await _embeddingService.Embed(embeddingText);
            cmd.Parameters.AddWithValue("embedding", new Vector(embeddingArray));
        }

        var results = new List<TaskEvent>();

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var dbWho = reader.GetFieldValue<string[]>(4);

            results.Add(new TaskEvent
            {
                Id = reader.GetInt32(0),
                UserId = reader.GetString(1),
                Title = reader.GetString(2),
                Objective = reader.GetString(3),
                Who = dbWho?.ToList() ?? new List<string?>(),
                Where = reader.GetString(5),
                StartTime = reader.GetDateTime(6),
                EndTime = reader.GetDateTime(7),
                IsCompleted = reader.GetBoolean(8)
            });
        }

        return results;
    }

    public async Task UpdateAsync(TaskEvent taskEvent)
    {
        var existing = await _appaContext.Taskitems.FindAsync(taskEvent.Id);

        if (existing == null)
            return;

        existing.Title = taskEvent.Title;
        existing.Objective = taskEvent.Objective;
        existing.Who = taskEvent.Who;
        existing.Where = taskEvent.Where;
        existing.StartTime = taskEvent.StartTime;
        existing.EndTime = taskEvent.EndTime;
        existing.IsCompleted = taskEvent.IsCompleted;

        await _appaContext.SaveChangesAsync();
    }


    public async Task DeleteAsync(int id)
    {
        var entity = await _appaContext.Taskitems.FindAsync(id);

        if (entity == null)
            return;

        _appaContext.Remove(entity);
        await _appaContext.SaveChangesAsync();
    }
}
