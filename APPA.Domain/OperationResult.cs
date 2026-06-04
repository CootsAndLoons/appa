namespace APPA.Domain;

public class OperationResult
{
    public string Objective { get; set; }
    public string Message { get; set; }
    public List<TaskEvent>? MatchedEvents { get; set; }
    public List<TaskEvent>? DeleteCandidates { get; set; }
}
