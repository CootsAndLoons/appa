using APPA.Domain;

namespace APPA.BLL;

public class QuestionPromptModel
{
    public string QuestionText { get; set; }
    public string FieldName { get; set; }
    public string InputType { get; set; }
    public string Placeholder { get; set; }

    public static string GetInputType(string fieldName)
    {
        return fieldName switch
        {
            "start_time" or "end_time" => "datetime-local",
            _ => "text"
        };
    }

    public static string GetPlaceholder(string fieldName)
    {
        return fieldName switch
        {
            "start_time" => "Select start date and time",
            "end_time" => "Select end date and time",
            "what" => "Describe the event",
            "where" => "Enter location",
            "who" => "Enter participants (comma-separated)",
            _ => "Enter your answer"
        };
    }
}

public class QuestionFlowState
{
    public int TaskIndex { get; set; }
    public int QuestionIndex { get; set; }
    public bool IsComplete { get; set; }
    public ParsedTask? CompletedTask { get; set; }
    public Question? NextQuestion { get; set; }
}

public class QuestionFlowService
{
    public void ApplyAnswer(TaskItem task, string fieldName, string answer)
    {
        switch (fieldName)
        {
            case "what":
                task.What = answer;
                break;
            case "where":
                task.Where = answer;
                break;
            case "who":
                task.Who = answer.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
                break;
            case "start_time":
                if (DateTime.TryParse(answer, out var start))
                    task.StartTime = start;
                break;
            case "end_time":
                if (DateTime.TryParse(answer, out var end))
                    task.EndTime = end;
                break;
        }
    }

    public QuestionFlowState AdvanceQuestion(
        List<ParsedTask> pendingTasks,
        int taskIndex,
        int questionIndex)
    {
        questionIndex++;

        if (questionIndex < pendingTasks[taskIndex].Questions.Count)
        {
            return new QuestionFlowState
            {
                TaskIndex = taskIndex,
                QuestionIndex = questionIndex,
                NextQuestion = pendingTasks[taskIndex].Questions[questionIndex]
            };
        }

        var completedTask = pendingTasks[taskIndex];
        taskIndex++;

        if (taskIndex < pendingTasks.Count)
        {
            return new QuestionFlowState
            {
                TaskIndex = taskIndex,
                QuestionIndex = 0,
                CompletedTask = completedTask,
                NextQuestion = pendingTasks[taskIndex].Questions[0]
            };
        }

        return new QuestionFlowState
        {
            IsComplete = true,
            CompletedTask = completedTask
        };
    }

    public QuestionPromptModel BuildPromptModel(Question question)
    {
        return new QuestionPromptModel
        {
            QuestionText = question.Message,
            FieldName = question.Field,
            InputType = QuestionPromptModel.GetInputType(question.Field),
            Placeholder = QuestionPromptModel.GetPlaceholder(question.Field)
        };
    }
}
