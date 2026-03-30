using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SurveyCollector.ViewModels;

public partial class CollectionViewModel : ObservableObject
{
    [ObservableProperty]
    private int _overallProgress;

    [ObservableProperty]
    private bool _isCollecting;

    [ObservableProperty]
    private string _statusMessage = "수집 대기 중...";

    public ObservableCollection<CrawlerStatusItem> CrawlerStatuses { get; } = new()
    {
        new("국가문화유산포털", "대기"),
        new("한국향토문화전자대전", "대기"),
        new("토양정보시스템", "대기"),
        new("지질정보서비스", "대기"),
        new("문화재조사보고서 통합DB", "대기"),
    };

    public void UpdateCrawlerStatus(string siteName, string status, int? itemCount = null)
    {
        var item = CrawlerStatuses.FirstOrDefault(c => c.SiteName == siteName);
        if (item != null)
        {
            item.Status = status;
            item.ItemCount = itemCount ?? item.ItemCount;
        }

        var completed = CrawlerStatuses.Count(c => c.Status is "완료" or "오류");
        OverallProgress = (int)(completed * 100.0 / CrawlerStatuses.Count);
    }

    public void Reset()
    {
        OverallProgress = 0;
        IsCollecting = false;
        StatusMessage = "수집 대기 중...";
        foreach (var item in CrawlerStatuses)
        {
            item.Status = "대기";
            item.ItemCount = 0;
        }
    }
}

public partial class CrawlerStatusItem : ObservableObject
{
    public string SiteName { get; }

    [ObservableProperty]
    private string _status;

    [ObservableProperty]
    private int _itemCount;

    public CrawlerStatusItem(string siteName, string status)
    {
        SiteName = siteName;
        _status = status;
    }
}
