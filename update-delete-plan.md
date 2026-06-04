# Implementation Plan: Update & Delete + Operation Chaining

## Current State

- BamlAPI already returns `UpdateEvent` and `DeleteEvent` parsed tasks
- `TaskEventRepository` already has `UpdateAsync()` and `DeleteAsync()`
- The `switch` in `HandleUserInput` only handles `CreateEvent`, `QueryEvent`, and `Chat`
- Operations can't chain properly — pending questions cause early returns that drop other results

## The Core Problem: Chaining

Right now, the foreach loop processes tasks sequentially, but results are stored in single variables
(`queryResults`, `pendingTasks`) that overwrite each other. If a user says:

> "Create a meeting at McDonald's at 3pm, then show me all my meetings, then delete the one with Ivan"

BamlAPI returns 3 parsed tasks: CreateEvent, QueryEvent, DeleteEvent. We need ALL of them
to execute in order and ALL their results to reach the UI.

---

## Plan

### Step 1: Replace Single Results with a Result List

Instead of separate variables for each result type, collect all operation outcomes into one list.

**New domain type in `APPA.Domain`:**

```csharp
public class OperationResult
{
    public string Objective { get; set; }          // "CreateEvent", "QueryEvent", "UpdateEvent", "DeleteEvent"
    public string Message { get; set; }            // confirmation/summary text
    public List<TaskEvent>? MatchedEvents { get; set; }  // for Query, Update, Delete — the events found
    public List<TaskEvent>? DeleteCandidates { get; set; } // for Delete — events awaiting confirmation
}
```

**Change `HandleUserInput` return type:**

```
Before: (string Message, Guid SessionId, List<ParsedTask> PendingTasks, List<TaskEvent>? QueryResults)
After:  (string Message, Guid SessionId, List<ParsedTask> PendingTasks, List<OperationResult> Results)
```

### Step 2: Wire Update in `TaskEventService`

Update needs to:
1. Find the matching event(s) using the same hybrid search (vector + text rank + RRF)
2. Apply the changed fields from the `TaskItem`
3. Recalculate the embedding and search vector (the TODO comment in `UpdateAsync`)

```csharp
// TaskEventService.cs
private async Task<OperationResult> UpdateEvent(TaskItem task, string userId)
{
    // 1. Find the best match
    var matches = await QueryEvents(task, userId);
    if (matches.Count == 0)
        return new OperationResult
        {
            Objective = "UpdateEvent",
            Message = "I couldn't find an event matching that description."
        };

    // 2. Take the top match and apply non-null fields from the TaskItem
    var target = matches[0];
    if (!string.IsNullOrWhiteSpace(task.What))   target.Title = task.What;
    if (!string.IsNullOrWhiteSpace(task.Where))   target.Where = task.Where;
    if (task.Who != null && task.Who.Count > 0)   target.Who = task.Who;
    if (task.StartTime.HasValue)                  target.StartTime = DateTime.SpecifyKind(task.StartTime.Value, DateTimeKind.Utc);
    if (task.EndTime.HasValue)                    target.EndTime = DateTime.SpecifyKind(task.EndTime.Value, DateTimeKind.Utc);

    // 3. Recalculate embedding + search vector
    var searchText = BuildSearchText(task);
    target.Embedding = new Pgvector.Vector(await _embeddingEngine.Embed(searchText));
    target.SearchVector = await _taskEventRepository.ComputeSearchVectorAsync(searchText);

    await _taskEventRepository.UpdateAsync(target);

    return new OperationResult
    {
        Objective = "UpdateEvent",
        Message = $"Updated: {target.Title}",
        MatchedEvents = new List<TaskEvent> { target }
    };
}
```

### Step 3: Wire Delete in `TaskEventService` (with confirmation)

Delete is a two-phase operation:

**Phase 1 — Find candidates:** search for matching events and return them for confirmation.
The user sees a confirmation modal before anything is deleted.

**Phase 2 — Confirm:** user confirms, the event is deleted.

```csharp
// TaskEventService.cs
private async Task<OperationResult> FindDeleteCandidates(TaskItem task, string userId)
{
    var matches = await QueryEvents(task, userId);
    if (matches.Count == 0)
        return new OperationResult
        {
            Objective = "DeleteEvent",
            Message = "I couldn't find an event matching that description."
        };

    return new OperationResult
    {
        Objective = "DeleteEvent",
        Message = $"Are you sure you want to delete this event?",
        DeleteCandidates = matches.Take(1).ToList()  // top match
    };
}

// Called after user confirms
public async Task ConfirmDelete(int eventId)
{
    await _taskEventRepository.DeleteAsync(eventId);
}
```

### Step 4: Update the `switch` in `HandleUserInput`

```csharp
var results = new List<OperationResult>();

foreach (var parsed in result.Answer.ParsedTasks)
{
    if (parsed.Questions.Count > 0)
    {
        pendingTasks.Add(parsed);
        continue;
    }

    switch (parsed.Objective)
    {
        case "CreateEvent":
            await CreateEventFromTask(parsed.Task, userId);
            results.Add(new OperationResult
            {
                Objective = "CreateEvent",
                Message = $"Created: {parsed.Task.What}"
            });
            break;

        case "QueryEvent":
            var queryResults = await QueryEvents(parsed.Task, userId);
            results.Add(new OperationResult
            {
                Objective = "QueryEvent",
                Message = $"Found {queryResults.Count} event(s)",
                MatchedEvents = queryResults
            });
            break;

        case "UpdateEvent":
            results.Add(await UpdateEvent(parsed.Task, userId));
            break;

        case "DeleteEvent":
            results.Add(await FindDeleteCandidates(parsed.Task, userId));
            break;

        case "Chat":
            break;
    }
}
```

### Step 5: New Partial — `_DeleteConfirm.cshtml`

A modal/card that shows the event details and asks for confirmation:

```html
@model TaskEvent

<div class="received-chats">
    <div class="received-msg">
        <div class="received-msg-inbox">
            <p>Are you sure you want to delete this event?</p>
            <span class="time">AI Assistant</span>
        </div>
    </div>
</div>

<div class="delete-confirm-card">
    <div class="query-result-card">
        <strong>@Model.Title</strong>
        @if (!string.IsNullOrEmpty(Model.Where))
        {
            <p>@Model.Where</p>
        }
        @if (Model.StartTime.HasValue)
        {
            <p>@Model.StartTime.Value.ToString("MMM dd, yyyy h:mm tt") - @Model.EndTime?.ToString("h:mm tt")</p>
        }
    </div>
    <div class="delete-confirm-actions">
        <button class="btn-confirm-delete" onclick="confirmDelete(@Model.Id)">Yes, delete</button>
        <button class="btn-cancel-delete" onclick="cancelDelete(this)">Cancel</button>
    </div>
</div>
```

### Step 6: New Handler — `OnPostConfirmDelete` in `ChatPageModel`

```csharp
[BindProperty]
public int? DeleteEventId { get; set; }

public async Task<IActionResult> OnPostConfirmDelete()
{
    if (!DeleteEventId.HasValue)
        return BadRequest();

    await _taskEventService.ConfirmDelete(DeleteEventId.Value);
    return Partial("_QuestionComplete", "Event deleted successfully.");
}
```

### Step 7: JavaScript for Delete Confirmation

```javascript
// sidebar.js or csr.js
async function confirmDelete(eventId) {
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const response = await fetch(`/ChatPage?handler=ConfirmDelete`, {
        method: "POST",
        headers: {
            "Content-Type": "application/x-www-form-urlencoded",
            "RequestVerificationToken": token
        },
        body: `DeleteEventId=${eventId}`
    });

    if (response.ok) {
        const html = await response.text();
        // Replace the delete confirmation card with the success message
        document.querySelector(".delete-confirm-card")?.remove();
        document.getElementById("msg-page").insertAdjacentHTML("beforeend", html);
    }
}

function cancelDelete(btn) {
    btn.closest(".delete-confirm-card")?.remove();
}
```

### Step 8: Update `_ChatMessage.cshtml` to Render All Results

Instead of only rendering query results, render all operation results:

```html
@model (string Query, string Result, List<OperationResult> Results)

<div class="received-chats">
    <div class="received-msg">
        <div class="received-msg-inbox">
            <p>@Model.Result</p>
            <span class="time">AI Assistant</span>
        </div>
    </div>
</div>

@foreach (var op in Model.Results)
{
    @if (op.Objective == "QueryEvent" && op.MatchedEvents?.Count > 0)
    {
        <div class="query-results">
            @foreach (var task in op.MatchedEvents)
            {
                <!-- existing query-result-card markup -->
            }
        </div>
    }

    @if (op.Objective == "UpdateEvent" && op.MatchedEvents?.Count > 0)
    {
        <div class="update-results">
            <p class="operation-label">Updated:</p>
            @foreach (var task in op.MatchedEvents)
            {
                <!-- same card markup -->
            }
        </div>
    }

    @if (op.Objective == "DeleteEvent" && op.DeleteCandidates?.Count > 0)
    {
        @foreach (var task in op.DeleteCandidates)
        {
            <!-- render _DeleteConfirm partial -->
        }
    }
}
```

### Step 9: Update `switchSession` in `sidebar.js`

Extend the JSON message parser to handle update and delete result types:

```json
{"type": "operation_results", "results": [
  {"objective": "CreateEvent", "message": "Created: meeting"},
  {"objective": "QueryEvent", "events": [...]},
  {"objective": "UpdateEvent", "events": [...]},
  {"objective": "DeleteEvent", "message": "Deleted: meeting with Ivan"}
]}
```

### Step 10: Update Session Persistence

Change the JSON saved to session from `query_results` to `operation_results`
to capture all operation outcomes:

```csharp
// TaskEventService.cs — inside HandleUserInput, before saving session
if (results.Count > 0)
{
    var payload = new
    {
        type = "operation_results",
        results = results.Select(r => new
        {
            objective = r.Objective,
            message = r.Message,
            events = r.MatchedEvents?.Select(e => new
            {
                title = e.Title,
                where_ = e.Where,
                who = e.Who,
                startTime = e.StartTime?.ToString("MMM dd, yyyy h:mm tt"),
                endTime = e.EndTime?.ToString("h:mm tt")
            })
        })
    };
    session.Messages.Add(new Message { Role = "assistant", Content = JsonSerializer.Serialize(payload) });
}
```

### Step 11: Deferred Results for Question Flow

The `DeferredQueryResults` TempData becomes `DeferredResults` and stores the full
`List<OperationResult>`, so when the question flow finishes, all deferred operations
(queries, deletes awaiting confirmation, updates) are rendered.

---

## Chaining Flow Example

User: "Schedule a meeting at McDonald's at 3pm and show me all my meetings and delete the one with Ivan"

```
1. BamlAPI returns: [CreateEvent, QueryEvent, DeleteEvent]

2. HandleUserInput foreach loop:
   a. CreateEvent (no questions) → creates event, adds to results
   b. QueryEvent → runs hybrid search, adds to results
   c. DeleteEvent → finds matching event, adds to results with DeleteCandidates

3. pendingTasks is empty (no missing fields), so OnPostChat renders _ChatMessage
   with ALL 3 results:
   - AI message bubble
   - Query result cards
   - Delete confirmation card (with Yes/Cancel buttons)

4. User clicks "Yes, delete"
   → OnPostConfirmDelete() → deletes from DB → renders success message
```

If CreateEvent HAD missing fields:

```
1. CreateEvent has questions → goes to pendingTasks
2. QueryEvent runs → goes to results
3. DeleteEvent runs → goes to results

4. OnPostChat sees pendingTasks > 0:
   - Stashes results in TempData["DeferredResults"]
   - Returns _QuestionPrompt

5. User answers all questions → event created

6. OnPostAnswer sees IsComplete:
   - Reads DeferredResults from TempData
   - Renders _ChatMessage with the deferred query + delete confirmation
```

---

## Files Changed

| File | Change |
|------|--------|
| `APPA.Domain/OperationResult.cs` | **New** — result type for all operations |
| `APPA.BLL/TaskEventService.cs` | Add `UpdateEvent()`, `FindDeleteCandidates()`, `ConfirmDelete()`. Change return type. Change switch. Change session persistence |
| `APPA/Pages/ChatPage.cshtml.cs` | Add `OnPostConfirmDelete()`. Update `OnPostChat` and `OnPostAnswer` to use `List<OperationResult>`. Change `DeferredQueryResults` → `DeferredResults` |
| `APPA/Pages/Shared/_ChatMessage.cshtml` | Render all operation results, not just queries |
| `APPA/Pages/Shared/_DeleteConfirm.cshtml` | **New** — confirmation card with Yes/Cancel |
| `APPA/wwwroot/js/csr.js` | Add `confirmDelete()` and `cancelDelete()` |
| `APPA/wwwroot/js/sidebar.js` | Update `switchSession` to parse `operation_results` JSON |
| `APPA.DAL/Repositories/TaskEventRepository.cs` | Fix `UpdateAsync` to accept and save recomputed embedding + search vector |

## Migration Order

1. Add `OperationResult` domain type
2. Update `TaskEventRepository.UpdateAsync` to save embedding + search vector
3. Add `UpdateEvent` + `FindDeleteCandidates` + `ConfirmDelete` to `TaskEventService`
4. Refactor `HandleUserInput` — new switch cases + `List<OperationResult>` return
5. Update `ChatPageModel` — new handler, updated `OnPostChat`/`OnPostAnswer`
6. Create `_DeleteConfirm.cshtml` partial
7. Update `_ChatMessage.cshtml` to render all result types
8. Add JS functions for delete confirmation
9. Update `sidebar.js` for new session JSON format
10. Update session persistence to `operation_results` format
