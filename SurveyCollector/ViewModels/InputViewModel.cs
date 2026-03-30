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

    [ObservableProperty]
    private string _validationMessage = string.Empty;

    [ObservableProperty]
    private bool _isValid;

    public event Action? CollectionRequested;

    [RelayCommand]
    private void StartCollection()
    {
        if (!Validate())
            return;

        CollectionRequested?.Invoke();
    }

    private bool Validate()
    {
        if (string.IsNullOrWhiteSpace(Address))
        {
            ValidationMessage = "대상지 주소를 입력해주세요.";
            IsValid = false;
            return false;
        }

        if (Address.Trim().Length < 5)
        {
            ValidationMessage = "주소가 너무 짧습니다. 시/군/구 이상으로 입력해주세요.";
            IsValid = false;
            return false;
        }

        ValidationMessage = string.Empty;
        IsValid = true;
        return true;
    }

    partial void OnAddressChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            ValidationMessage = string.Empty;
        StartCollectionCommand.NotifyCanExecuteChanged();
    }
}
