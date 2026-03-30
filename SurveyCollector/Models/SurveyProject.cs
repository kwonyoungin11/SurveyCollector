namespace SurveyCollector.Models;

public class SurveyProject
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int SearchRadius { get; set; } = 1000;
    public string? AreaSize { get; set; }
    public string? ClientName { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Created;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    public List<CulturalHeritage> CulturalHeritages { get; set; } = [];
    public List<HistoricalEnvironment> HistoricalEnvironments { get; set; } = [];
    public List<GeographicEnvironment> GeographicEnvironments { get; set; } = [];
    public List<PlaceNameOrigin> PlaceNameOrigins { get; set; } = [];
    public List<PreviousSurvey> PreviousSurveys { get; set; } = [];
    public List<ManualInput> ManualInputs { get; set; } = [];
    public List<CrawlLog> CrawlLogs { get; set; } = [];
}
