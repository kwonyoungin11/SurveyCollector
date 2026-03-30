using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using SurveyCollector.Models;

namespace SurveyCollector.ViewModels;

public partial class ResultViewModel : ObservableObject
{
    [ObservableProperty]
    private int _selectedTabIndex;

    // 문화재 현황 탭
    public ObservableCollection<CulturalHeritage> Heritages { get; } = [];

    // 자연·지리 환경 탭
    [ObservableProperty]
    private string _geographicContent = string.Empty;

    // 역사·고고 환경 탭
    [ObservableProperty]
    private string _historicalContent = string.Empty;

    // 지명유래 탭
    [ObservableProperty]
    private string _placeNameContent = string.Empty;

    // 기존 조사이력 탭
    public ObservableCollection<PreviousSurvey> PreviousSurveys { get; } = [];

    // GIS 수동입력
    [ObservableProperty]
    private string _manualInputText = string.Empty;

    public void LoadFromProject(SurveyProject project)
    {
        Heritages.Clear();
        foreach (var h in project.CulturalHeritages.OrderBy(h => h.DistanceM))
            Heritages.Add(h);

        GeographicContent = string.Join("\n\n",
            project.GeographicEnvironments.Select(g => $"[{g.Category}]\n{g.Content}"));

        HistoricalContent = string.Join("\n\n",
            project.HistoricalEnvironments.Select(h => $"[{h.Section}]\n{h.Content}"));

        PlaceNameContent = string.Join("\n\n",
            project.PlaceNameOrigins.Select(p => $"■ {p.PlaceName}\n{p.Origin}"));

        PreviousSurveys.Clear();
        foreach (var s in project.PreviousSurveys)
            PreviousSurveys.Add(s);
    }
}
