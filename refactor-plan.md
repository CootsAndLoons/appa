# Refactor Plan: HandleUserInput & ChatPage

## Current Problem

```
ChatPage.cshtml.cs                          TaskEventService
+----------------------------------+        +------------------------------------------+
| OnPostChat()                     |        | HandleUserInput()                        |
| OnPostAnswer()                   |        |   - session mgmt                         |
| OnPostNewSession()               |        |   - HTTP call to BamlAPI                 |
| OnGetSessions()                  |        |   - deserialization                      |
| OnGetSession()                   |        |   - question detection                   |
| ApplyAnswer()        <-- logic   |        |   - RRF scoring          <-- algorithm   |
| QuestionPromptModel  <-- here    |        |   - objective dispatch   <-- routing     |
| TempData juggling    <-- here    |        |   - chat history update                  |
+----------------------------------+        +------------------------------------------+
```

- `HandleUserInput` is ~110 lines doing 5+ things
- `ChatPageModel` owns the question-flow state machine (TempData, field mapping)
- Adding UpdateEvent/DeleteEvent will make both worse

---

## Proposed Structure

```
ChatPage.cshtml.cs (thin)
|
v
TaskEventService (orchestrator)
|
+---> RankingService           (RRF fusion logic)
+---> QuestionFlowService      (question state machine + field mapping)
+---> ObjectiveHandler methods  (one per objective, on TaskEventService)
```

### New Files / Classes

| File | Class | Responsibility |
|------|-------|----------------|
| `APPA.BLL/RankingService.cs` | `RankingService` | RRF fusion of vector + tsvector results |
| `APPA.BLL/QuestionFlowService.cs` | `QuestionFlowService` | Question iteration, field application, completion detection |

### Changed Files

| File | What Changes |
|------|-------------|
| `APPA.BLL/TaskEventService.cs` | `HandleUserInput` broken into smaller methods; delegates to new services |
| `APPA/Pages/ChatPage.cshtml.cs` | `OnPostAnswer` delegates to `QuestionFlowService`; `ApplyAnswer` + `QuestionPromptModel` move out |

---

## Detailed Breakdown

### 1. RankingService

Extracts the RRF scoring loop out of `HandleUserInput`.

```csharp
public class RankingService
{
    // k and threshold become configurable or constants here
    public List<TaskEvent> FuseResults(
        List<TaskEvent> vectorResults,
        List<TaskEvent> textResults,
        double k = 0.60,
        double threshold = 0.0325)
}
```

**Called by:** `TaskEventService.HandleQueryEvent()`

### 2. QuestionFlowService

Moves `ApplyAnswer`, `QuestionPromptModel`, and TempData flow logic out of the page model.

```csharp
public class QuestionFlowService
{
    // Applies a user's answer to the correct field on a TaskItem
    public void ApplyAnswer(TaskItem task, string fieldName, string answer)

    // Given pending tasks + current indices, advances to the next question
    // Returns null when all questions are answered
    public QuestionFlowState? AdvanceQuestion(
        List<ParsedTask> pendingTasks,
        int taskIndex,
        int questionIndex)

    // Returns input type and placeholder for a given field
    public QuestionPromptModel BuildPromptModel(Question question)
}

public class QuestionFlowState
{
    public int TaskIndex { get; set; }
    public int QuestionIndex { get; set; }
    public bool IsComplete { get; set; }
    public ParsedTask? CompletedTask { get; set; }  // non-null when a task just finished
    public Question? NextQuestion { get; set; }      // non-null when there's more to ask
}
```

**Called by:** `ChatPageModel.OnPostAnswer()` and `ChatPageModel.OnPostChat()`

### 3. TaskEventService — Refactored Methods

```csharp
public class TaskEventService
{
    private readonly RankingService _rankingService;
    private readonly QuestionFlowService _questionFlowService;
    // ... existing dependencies

    // Orchestrator — still the main entry point, but delegates
    public async Task<ChatResult> HandleUserInput(string input, string userId, Guid? sessionId = null)

    // Extracted from the switch block
    private async Task CreateEventFromTask(TaskItem task, string userId)       // already exists
    private async Task<List<TaskEvent>> QueryEvents(TaskItem task, string userId) // NEW — contains the vector + text calls + RankingService.FuseResults
    // Ready for future:
    // private async Task UpdateEvent(TaskItem task, string userId)
    // private async Task DeleteEvent(TaskItem task, string userId)

    // Session management — exposes ChatSessionRepository through the BLL
    public async Task<ChatSession> CreateSession(string userId)
    public async Task<List<ChatSession>> GetSessionsByUser(string userId)
    public async Task<ChatSession?> GetSession(Guid sessionId)
}
```

### 4. ChatPageModel — After Refactor

```csharp
public class ChatPageModel : PageModel
{
    private readonly TaskEventService _taskEventService;
    private readonly QuestionFlowService _questionFlowService;
    // NOTE: no more ChatSessionRepository here — all access goes through BLL

    // These stay here (they're HTTP/page concerns)
    public async Task<IActionResult> OnPostChat()
    public async Task<IActionResult> OnPostNewSession()  // calls TaskEventService.CreateSession()
    public async Task<IActionResult> OnGetSessions()     // calls TaskEventService.GetSessionsByUser()
    public async Task<IActionResult> OnGetSession(Guid sessionId) // calls TaskEventService.GetSession()

    // Simplified — delegates logic to QuestionFlowService
    public async Task<IActionResult> OnPostAnswer()
    // ApplyAnswer()        --> GONE, moved to QuestionFlowService
    // QuestionPromptModel  --> GONE, moved to QuestionFlowService
}
```

---

## Connection Diagram

```
Browser (HTMX)
    |
    v
ChatPageModel
    |--- OnPostChat() ---------> TaskEventService.HandleUserInput()
    |                                  |
    |                                  +---> BamlAPI (HTTP)
    |                                  +---> CreateEventFromTask()
    |                                  +---> QueryEvents()
    |                                  |        |
    |                                  |        +---> TaskEventRepository.GetTasks()
    |                                  |        +---> TaskEventRepository.GetTasksByTextRank()
    |                                  |        +---> RankingService.FuseResults()
    |                                  |
    |                                  +---> ChatSessionRepository (history)
    |
    |--- OnPostAnswer() -------> QuestionFlowService.AdvanceQuestion()
    |                            QuestionFlowService.ApplyAnswer()
    |                                  |
    |                                  +--(when complete)--> TaskEventService.CreateEventFromTask()
    |
    |--- OnGetSessions() ------> TaskEventService.GetSessionsByUser()
    |                                  |
    |                                  +---> ChatSessionRepository
    |
    |--- OnGetSession() -------> TaskEventService.GetSession()
    |                                  |
    |                                  +---> ChatSessionRepository
    |
    |--- OnPostNewSession() ---> TaskEventService.CreateSession()
    |                                  |
    |                                  +---> ChatSessionRepository
```

---

## Migration Order

These steps are independent and can be done one at a time without breaking anything:

1. **Extract `RankingService`** — pure logic, no dependencies, easy to test
2. **Extract `QueryEvents` method** on `TaskEventService` — uses `RankingService`
3. **Extract `QuestionFlowService`** — move `ApplyAnswer`, `QuestionPromptModel`, flow logic
4. **Slim down `ChatPageModel`** — wire up `QuestionFlowService`
5. **Wire UpdateEvent/DeleteEvent** — add new cases to the now-clean dispatch
