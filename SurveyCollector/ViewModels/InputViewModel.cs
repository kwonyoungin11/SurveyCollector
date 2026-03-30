using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SurveyCollector.ViewModels;

public partial class InputViewModel : ObservableObject
{
    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private string _projectName = string.Empty;

    [ObservableProperty]
    private string _clientName = string.Empty;

    [ObservableProperty]
    private string _areaSize = string.Empty;

    [ObservableProperty]
    private int _searchRadius = 1000;

    public event Action? CollectionRequested;

    [RelayCommand]
    private void StartCollection()
    {
        if (string.IsNullOrWhiteSpace(Address))
            return;

        CollectionRequested?.Invoke();
    }

    partial void OnAddressChanged(string value)
    {
        StartCollectionCommand.NotifyCanExecuteChanged();
    }
}
