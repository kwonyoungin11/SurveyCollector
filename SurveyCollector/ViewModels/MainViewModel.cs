using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SurveyCollector.Data;
using SurveyCollector.Models;
using SurveyCollector.Services;
using SurveyCollector.Services.Crawlers;

namespace SurveyCollector.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableObject _currentView;

    [ObservableProperty]
    private string _currentViewName = "입력";

    public InputViewModel InputVm { get; }
    public CollectionViewModel CollectionVm { get; }
    public ResultViewModel ResultVm { get; }
    public ExportViewModel ExportVm { get; }

    private readonly AppDbContext _db;
    private SurveyProject? _currentProject;

    public MainViewModel()
    {
        _db = new AppDbContext();
        _db.Database.Migrate();

        InputVm = new InputViewModel();
        CollectionVm = new CollectionViewModel();
        ResultVm = new ResultViewModel();
        ExportVm = new ExportViewModel();
        _currentView = InputVm;

        InputVm.CollectionRequested += OnCollectionRequested;
        ExportVm.ExportRequested += OnExportRequested;
    }

    [RelayCommand]
    private void NavigateTo(string viewName)
    {
        CurrentViewName = viewName;
        CurrentView = viewName switch
        {
            "입력" => InputVm,
            "수집" => CollectionVm,
            "결과" => ResultVm,
            "내보내기" => ExportVm,
            _ => InputVm
        };
    }

    private async void OnCollectionRequested()
    {
        NavigateTo("수집");
        CollectionVm.Reset();
        CollectionVm.IsCollecting = true;
        CollectionVm.StatusMessage = "수집 준비 중...";

        try
        {
            // 프로젝트 생성
            _currentProject = new SurveyProject
            {
                ProjectName = string.IsNullOrWhiteSpace(InputVm.ProjectName)
                    ? $"조사_{DateTime.Now:yyyyMMdd_HHmm}"
                    : InputVm.ProjectName,
                Address = InputVm.Address,
                ClientName = InputVm.ClientName,
                AreaSize = InputVm.AreaSize,
                SearchRadius = InputVm.SearchRadius
            };
            _db.Projects.Add(_currentProject);
            await _db.SaveChangesAsync();

            // 좌표 변환
            CollectionVm.StatusMessage = "주소 → 좌표 변환 중...";
            var geo = new GeocodingService();
            var coords = await geo.GetCoordinatesAsync(_currentProject.Address);
            if (coords.HasValue)
            {
                _currentProject.Latitude = coords.Value.lat;
                _currentProject.Longitude = coords.Value.lng;
                await _db.SaveChangesAsync();
                CollectionVm.StatusMessage = $"좌표 확인: {coords.Value.lat:F4}, {coords.Value.lng:F4}";
            }
            else
            {
                CollectionVm.StatusMessage = "좌표 변환 실패 — 주소 기반으로만 수집합니다.";
            }

            // 크롤러 실행
            await Task.Delay(500);
            CollectionVm.StatusMessage = "사이트 크롤링 중...";
            var crawlers = new ICrawler[]
            {
                new HeritageCrawler(_db),
                new CultureEncyCrawler(_db),
                new SoilCrawler(_db),
                new GeologyCrawler(_db),
                new ReportDbCrawler(_db),
            };

            var orchestrator = new CrawlerOrchestrator(_db, crawlers);
            var progress = new Progress<CrawlProgress>(p =>
            {
                CollectionVm.UpdateCrawlerStatus(p.SiteName, p.Status, p.ItemCount);
            });

            await orchestrator.StartCollectionAsync(_currentProject, progress);

            CollectionVm.IsCollecting = false;
            CollectionVm.StatusMessage = "수집 완료!";
        }
        catch (Exception ex)
        {
            CollectionVm.IsCollecting = false;
            CollectionVm.StatusMessage = $"오류 발생: {ex.Message}";
            return;
        }

        // 결과 로드
        var project = await _db.Projects
            .Include(p => p.CulturalHeritages)
            .Include(p => p.HistoricalEnvironments)
            .Include(p => p.GeographicEnvironments)
            .Include(p => p.PlaceNameOrigins)
            .Include(p => p.PreviousSurveys)
            .Include(p => p.ManualInputs)
            .FirstOrDefaultAsync(p => p.Id == _currentProject.Id);

        if (project != null)
            ResultVm.LoadFromProject(project);

        NavigateTo("결과");
    }

    private async void OnExportRequested(string outputPath)
    {
        if (_currentProject == null) return;

        var project = await _db.Projects
            .Include(p => p.CulturalHeritages)
            .Include(p => p.HistoricalEnvironments)
            .Include(p => p.GeographicEnvironments)
            .Include(p => p.PlaceNameOrigins)
            .Include(p => p.PreviousSurveys)
            .Include(p => p.ManualInputs)
            .FirstOrDefaultAsync(p => p.Id == _currentProject.Id);

        if (project == null) return;

        var exporter = new DocxExportService();
        await exporter.ExportAsync(project, outputPath);
    }
}
