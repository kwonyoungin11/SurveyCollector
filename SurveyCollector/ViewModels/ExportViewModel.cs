using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace SurveyCollector.ViewModels;

public partial class ExportViewModel : ObservableObject
{
    [ObservableProperty]
    private string _outputPath = string.Empty;

    [ObservableProperty]
    private bool _isExporting;

    [ObservableProperty]
    private string _exportStatus = string.Empty;

    public event Action<string>? ExportRequested;

    [RelayCommand]
    private void BrowseOutputPath()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Word 문서 (*.docx)|*.docx",
            DefaultExt = ".docx",
            FileName = $"지표조사보고서_{DateTime.Now:yyyyMMdd}"
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPath = dialog.FileName;
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (string.IsNullOrWhiteSpace(OutputPath))
            return;

        IsExporting = true;
        ExportStatus = "docx 문서 생성 중...";

        try
        {
            ExportRequested?.Invoke(OutputPath);
            await Task.Delay(500);
            ExportStatus = "내보내기 완료!";
        }
        catch (Exception ex)
        {
            ExportStatus = $"오류: {ex.Message}";
        }
        finally
        {
            IsExporting = false;
        }
    }
}
