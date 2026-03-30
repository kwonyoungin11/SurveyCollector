# C# 코딩 표준

## 네이밍

| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스/인터페이스 | PascalCase | `HeritageCrawler`, `ICrawler` |
| 메서드 | PascalCase | `CollectDataAsync` |
| 프로퍼티 | PascalCase | `SiteName`, `IsLoading` |
| private 필드 | _camelCase | `_browserInstance` |
| 지역 변수 | camelCase | `heritageList` |
| 상수 | PascalCase | `DefaultSearchRadius` |
| async 메서드 | Async 접미사 | `FetchHeritageAsync` |

## MVVM 패턴

### ViewModel
```csharp
// CommunityToolkit.Mvvm 어트리뷰트 사용
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private bool _isCollecting;

    [RelayCommand]
    private async Task StartCollectionAsync() { ... }
}
```

### View (XAML)
- DataContext는 XAML 또는 App.xaml에서 설정
- code-behind(.xaml.cs)는 UI 초기화만 허용
- 이벤트 핸들러 대신 Command 바인딩 사용

## 크롤러 인터페이스

```csharp
public interface ICrawler
{
    string SiteName { get; }
    Task<CrawlResult> CollectAsync(string address, CancellationToken ct);
}
```

- 모든 크롤러는 CancellationToken 지원 필수
- 실패 시 예외 대신 CrawlResult.Error 상태 반환
- 크롤링 간 요청 간격(delay) 준수

## 비동기 규칙

- I/O 작업은 반드시 async/await
- `Task.Run`은 CPU-bound 작업에만 사용
- `.Result`나 `.Wait()` 호출 금지 (데드락 위험)
- ViewModel에서 `ConfigureAwait(false)` 사용하지 않음 (UI 스레드 컨텍스트 유지)

## 에러 처리

- 크롤러: try-catch로 감싸고 CrawlResult에 에러 상태 기록
- 사용자에게 보여줄 에러는 한글 메시지
- 디버그용 로그는 영문 + 예외 스택 포함
