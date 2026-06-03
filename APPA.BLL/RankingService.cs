using APPA.Domain;

namespace APPA.BLL;

public class RankingService
{
    public List<TaskEvent> FuseResults(
        List<TaskEvent> vectorResults,
        List<TaskEvent> textResults,
        double k = 0.60,
        double threshold = 0.0325)
    {
        var scored = new List<(TaskEvent Event, double Score)>();

        for (int i = 0; i < vectorResults.Count; i++)
        {
            for (int j = 0; j < textResults.Count; j++)
            {
                if (vectorResults[i].Id == textResults[j].Id)
                {
                    double rrfScore = 1.0 / (k + (i + 1)) + 1.0 / (k + (j + 1));
                    if (rrfScore > threshold)
                        scored.Add((vectorResults[i], rrfScore));
                    break;
                }
            }
        }

        scored.Sort((a, b) => b.Score.CompareTo(a.Score));
        return scored.Select(s => s.Event).ToList();
    }
}
