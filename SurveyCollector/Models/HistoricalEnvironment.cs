namespace SurveyCollector.Models;

public class HistoricalEnvironment
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Section { get; set; } = string.Empty; // 역사환경 / 고고환경
    public string Content { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
