using System;
using APPA.Domain;

namespace APPA.DAL;

public class TaskEventRepository
{
    private readonly AppaContext _appaContext;
    public TaskEventRepository(AppaContext appaContext)
    {
        _appaContext = appaContext;
    }

    public async Task AddAsync(TaskEvent taskEvent)
    {
        _appaContext.Add(taskEvent);
        await _appaContext.SaveChangesAsync();
    }
}
