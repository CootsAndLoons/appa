using APPA.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Pgvector;

namespace APPA.DAL;

public class TaskEventRepository
{
    private readonly AppaContext _appaContext;
    private readonly NpgsqlDataSource _dataSource;
    private readonly EmbeddingEngine _embeddingEngine;

    public TaskEventRepository(AppaContext appaContext, NpgsqlDataSource dataSource, EmbeddingEngine embeddingEngine)
    {
        _appaContext = appaContext;
        _dataSource = dataSource;
        _embeddingEngine = embeddingEngine;
    }

    public async Task<NpgsqlTsVector> ComputeSearchVectorAsync(string text)
    {
        await using var cmd = _dataSource.CreateCommand("SELECT to_tsvector('english', @text)");
        cmd.Parameters.AddWithValue("text", text);
        var result = await cmd.ExecuteScalarAsync();
        return (NpgsqlTsVector)result!;
    }

    public async Task<List<TaskEvent>> GetTasksForCalendar(string userId)
    {
        return await _appaContext.TaskEvent
            .Where(t => t.UserId == userId)
            .Select(t => new TaskEvent
            {
                Id = t.Id,
                Title = t.Title,
                StartTime = (t.StartTime - TimeSpan.FromHours(2)),
                EndTime = (t.EndTime - TimeSpan.FromHours(2)),
                Who = t.Who,
                Where = t.Where,
            })
            .ToListAsync();
    }

    public async Task AddAsync(TaskEvent taskEvent)
    {
        _appaContext.Add(taskEvent);
        await _appaContext.SaveChangesAsync();
    }

    public async Task<List<TaskEvent>> GetTasks(TaskItem taskItem, string userId)
    {
        bool useVector = !string.IsNullOrWhiteSpace(taskItem.What);
        string orderBy;
        Action<NpgsqlCommand>? addExtraParams = null;

        if (useVector)
        {
            orderBy = @"""Embedding"" <=> @embedding";
            var embeddingText = BuildSearchText(taskItem);
            addExtraParams = async cmd =>
            {
                var embeddingArray = await _embeddingEngine.Embed(embeddingText);
                cmd.Parameters.AddWithValue("embedding", new Vector(embeddingArray)).DataTypeName = "vector";
            };
        }
        else
        {
            orderBy = @"""StartTime"" ASC";
        }

        // For vector search we need to await the embedding before executing
        if (useVector)
        {
            var embeddingText = BuildSearchText(taskItem);
            var embeddingArray = await _embeddingEngine.Embed(embeddingText);
            return await ExecuteTaskQuery(taskItem, userId, orderBy, limit: 3, cmd =>
            {
                cmd.Parameters.AddWithValue("embedding", new Vector(embeddingArray)).DataTypeName = "vector";
            });
        }

        return await ExecuteTaskQuery(taskItem, userId, orderBy);
    }

    public async Task<List<TaskEvent>> GetTasksByTextRank(TaskItem taskItem, string userId)
    {
        var searchText = BuildSearchText(taskItem);
        var orderBy = @"ts_rank(COALESCE(e.""SearchVector"", ''::tsvector), plainto_tsquery('english', @searchText)) DESC";
        int? limit = !string.IsNullOrWhiteSpace(taskItem.What) ? 3 : null;

        return await ExecuteTaskQuery(taskItem, userId, orderBy, limit, cmd =>
        {
            cmd.Parameters.AddWithValue("searchText", searchText);
        });
    }

    private async Task<List<TaskEvent>> ExecuteTaskQuery(
        TaskItem taskItem,
        string userId,
        string orderByClause,
        int? limit = null,
        Action<NpgsqlCommand>? addExtraParams = null)
    {
        var sql = @"SELECT ""Id"", ""UserId"", ""Title"", ""Objective"", ""Who"", ""Where"", ""StartTime"", ""EndTime"", ""IsCompleted""
                FROM ""TaskEvent"" e WHERE e.""UserId"" = @userId";

        string[]? whoArray = taskItem.Who?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .ToArray();

        if (whoArray?.Length > 0)
            sql += @" AND EXISTS (SELECT 1 FROM unnest(e.""Who"") AS w WHERE EXISTS (SELECT 1 FROM unnest(@who) AS input WHERE w ILIKE '%' || input || '%'))";

        if (!string.IsNullOrWhiteSpace(taskItem.Where))
            sql += @" AND e.""Where"" ILIKE @location";

        if (taskItem.StartTime.HasValue)
            sql += @" AND e.""EndTime"" >= @startTime";

        if (taskItem.EndTime.HasValue)
            sql += @" AND e.""StartTime"" <= @endTime";

        sql += $" ORDER BY {orderByClause}";

        if (limit.HasValue)
            sql += $" LIMIT {limit.Value}";

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);

        cmd.Parameters.AddWithValue("userId", userId);

        if (whoArray != null)
            cmd.Parameters.AddWithValue("@who", whoArray);

        if (!string.IsNullOrWhiteSpace(taskItem.Where))
            cmd.Parameters.AddWithValue("@location", $"%{taskItem.Where.ToLower()}%");

        if (taskItem.StartTime.HasValue)
            cmd.Parameters.AddWithValue("@startTime", taskItem.StartTime.Value);

        if (taskItem.EndTime.HasValue)
            cmd.Parameters.AddWithValue("@endTime", taskItem.EndTime.Value);

        addExtraParams?.Invoke(cmd);

        return await ReadTaskEvents(cmd);
    }

    private static async Task<List<TaskEvent>> ReadTaskEvents(NpgsqlCommand cmd)
    {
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

    private static string BuildSearchText(TaskItem taskItem)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(taskItem.What))
            parts.Add($"Task: {taskItem.What}");

        if (taskItem.Who != null && taskItem.Who.Count > 0)
            parts.Add($"Participants: {string.Join(", ", taskItem.Who)}");

        if (!string.IsNullOrWhiteSpace(taskItem.Where))
            parts.Add($"Location: {taskItem.Where}");

        if (taskItem.StartTime.HasValue && taskItem.EndTime.HasValue)
            parts.Add($"Time: {taskItem.StartTime:yyyy-MM-dd HH:mm} - {taskItem.EndTime:yyyy-MM-dd HH:mm}");
        else if (taskItem.StartTime.HasValue)
            parts.Add($"Time: {taskItem.StartTime:yyyy-MM-dd HH:mm}");
        else if (taskItem.EndTime.HasValue)
            parts.Add($"Time: {taskItem.EndTime:yyyy-MM-dd HH:mm}");

        return string.Join(" ", parts);
    }

    public async Task UpdateAsync(TaskEvent taskEvent)
    {
        var existing = await _appaContext.TaskEvent.FindAsync(taskEvent.Id);

        if (existing == null)
            return;

        existing.Title = taskEvent.Title;
        existing.Objective = taskEvent.Objective;
        existing.Who = taskEvent.Who;
        existing.Where = taskEvent.Where;
        existing.StartTime = taskEvent.StartTime;
        existing.EndTime = taskEvent.EndTime;
        existing.IsCompleted = taskEvent.IsCompleted;
        existing.Embedding = taskEvent.Embedding;
        existing.SearchVector = taskEvent.SearchVector;

        await _appaContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _appaContext.TaskEvent.FindAsync(id);

        if (entity == null)
            return;

        _appaContext.Remove(entity);
        await _appaContext.SaveChangesAsync();
    }
}
