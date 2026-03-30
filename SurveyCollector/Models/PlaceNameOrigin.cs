namespace SurveyCollector.Models;

public class PlaceNameOrigin
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string PlaceName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;

    public SurveyProject Project { get; set; } = null!;
}
