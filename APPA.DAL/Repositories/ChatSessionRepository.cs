using APPA.Domain;
using Microsoft.EntityFrameworkCore;

namespace APPA.DAL;

public class ChatSessionRepository
{
    private readonly AppaContext _appaContext;

    public ChatSessionRepository(AppaContext appaContext)
    {
        _appaContext = appaContext;
    }

    public async Task<ChatSession> CreateAsync(string userId)
    {
        var session = new ChatSession { UserId = userId };
        _appaContext.ChatSessions.Add(session);
        await _appaContext.SaveChangesAsync();
        return session;
    }

    public async Task<ChatSession?> GetByIdAsync(Guid id)
    {
        return await _appaContext.ChatSessions
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task UpdateAsync(ChatSession session)
    {
        session.UpdatedAt = DateTime.UtcNow;
        await _appaContext.SaveChangesAsync();
    }

    public async Task<List<ChatSession>> GetByUserIdAsync(string userId)
    {
        return await _appaContext.ChatSessions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var session = await _appaContext.ChatSessions.FindAsync(id);
        if (session == null)
            return;

        _appaContext.ChatSessions.Remove(session);
        await _appaContext.SaveChangesAsync();
    }
}
