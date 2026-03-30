namespace SurveyCollector.Models;

public class CulturalHeritage
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int Seq { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Era { get; set; } = string.Empty;
    public int DistanceM { get; set; }
    public string Category { get; set; } = string.Empty; // 지정/비지정
    public string? HeritageType { get; set; }
    public string? Description { get; set; }
    public string Source { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
