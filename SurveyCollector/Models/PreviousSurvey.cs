namespace SurveyCollector.Models;

public class PreviousSurvey
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public string? SurveyYear { get; set; }
    public string? Institution { get; set; }
    public string? Summary { get; set; }
    public string Source { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
