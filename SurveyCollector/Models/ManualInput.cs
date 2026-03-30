namespace SurveyCollector.Models;

public class ManualInput
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Section { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
