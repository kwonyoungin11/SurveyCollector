namespace SurveyCollector.Models;

public enum ProjectStatus
{
    Created,
    Collecting,
    Completed,
    Error
}

public enum CrawlStatus
{
    Pending,
    Running,
    Completed,
    Error
}
