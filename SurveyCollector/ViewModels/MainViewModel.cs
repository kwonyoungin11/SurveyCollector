using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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

    public MainViewModel()
    {
        InputVm = new InputViewModel();
        CollectionVm = new CollectionViewModel();
        ResultVm = new ResultViewModel();
        ExportVm = new ExportViewModel();
        _currentView = InputVm;

        InputVm.CollectionRequested += OnCollectionRequested;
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

    private void OnCollectionRequested()
    {
        NavigateTo("수집");
    }
}
