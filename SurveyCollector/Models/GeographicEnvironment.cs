namespace SurveyCollector.Models;

public class GeographicEnvironment
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Category { get; set; } = string.Empty; // 지형/지질/토양/하천
    public string Content { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
