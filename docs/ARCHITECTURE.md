# 아키텍처 문서
- 작성일: 2026-03-30
- 기준: PRD + TECH-DECISION

## 전체 구조

```
[사용자] → [WPF UI (Views)]
              ↕ DataBinding
         [ViewModels]
              ↕
         [Services]
         ├── CrawlerOrchestrator ──→ [ICrawler x5] ──→ [외부 웹사이트]
         ├── GeocodingService
         └── DocxExportService
              ↕
         [EF Core / SQLite]
```

## 데이터 모델 (ER)

```
SurveyProject (1) ──→ (N) CulturalHeritage
                  ──→ (N) HistoricalEnvironment
                  ──→ (N) GeographicEnvironment
                  ──→ (N) PlaceNameOrigin
                  ──→ (N) PreviousSurvey
                  ──→ (N) ManualInput
                  ──→ (N) CrawlLog
```

### SurveyProject (조사 프로젝트)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | 자동 증가 |
| ProjectName | string | 사업명 |
| Address | string | 대상지 주소 |
| Latitude | double? | 위도 |
| Longitude | double? | 경도 |
| SearchRadius | int | 검색 반경 (기본 1000m) |
| AreaSize | string? | 조사면적 |
| ClientName | string? | 조사의뢰기관 |
| Status | ProjectStatus | Created/Collecting/Completed/Error |
| CreatedAt | DateTime | 생성일 |

### CulturalHeritage (주변 문화재)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| Seq | int | 순번 |
| Name | string | 유적명 |
| Location | string | 소재지 |
| Era | string | 시대 |
| DistanceM | int | 이격거리(m) |
| Category | string | 지정/비지정 |
| HeritageType | string? | 유적 성격 |
| Description | string? | 위치 및 현황 |
| Source | string | 출처 |

### HistoricalEnvironment (역사·고고 환경)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| Section | string | 역사환경 / 고고환경 |
| Content | string | 내용 (긴 텍스트) |
| Source | string | 출처 |

### GeographicEnvironment (자연·지리 환경)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| Category | string | 지형/지질/토양/하천 |
| Content | string | 내용 |
| Source | string | 출처 |

### PlaceNameOrigin (지명유래)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| PlaceName | string | 지명 |
| Origin | string | 유래 내용 |
| Source | string | 출처 |

### PreviousSurvey (기존 조사 이력)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| ReportName | string | 보고서명 |
| SurveyYear | string? | 조사 연도 |
| Institution | string? | 조사기관 |
| Summary | string? | 결과 요약 |
| Source | string | 출처 |

### ManualInput (GIS 수동입력)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| Section | string | 입력 섹션명 |
| Content | string | 내용 |

### CrawlLog (크롤링 로그)

| 필드 | 타입 | 설명 |
|------|------|------|
| Id | int (PK) | |
| ProjectId | int (FK) | |
| SiteName | string | 사이트명 |
| Status | CrawlStatus | Pending/Running/Completed/Error |
| ErrorMessage | string? | 에러 메시지 |
| StartedAt | DateTime? | 시작 시간 |
| CompletedAt | DateTime? | 완료 시간 |

## 서비스 아키텍처

### CrawlerOrchestrator (크롤링 총괄)

```
StartCollectionAsync(SurveyProject project, IProgress<CrawlProgress> progress)
├── GeocodingService.GetCoordinatesAsync(address) → 좌표 저장
├── HeritageCrawler.CollectAsync()      → CulturalHeritage 저장
├── CultureEncyCrawler.CollectAsync()   → HistoricalEnvironment + PlaceNameOrigin 저장
├── SoilCrawler.CollectAsync()          → GeographicEnvironment(토양) 저장
├── GeologyCrawler.CollectAsync()       → GeographicEnvironment(지질) 저장
└── ReportDbCrawler.CollectAsync()      → PreviousSurvey 저장
```

- 크롤러 간 독립 실행 (병렬 가능, 단 사이트 부하 ���려)
- 각 크롤러 완료 시 progress 이벤트 발생 → UI 갱신
- 개별 크롤러 실패해도 나머지 계속 실행

### ICrawler 인터페이스

```csharp
public interface ICrawler
{
    string SiteName { get; }
    Task<CrawlResult> CollectAsync(
        SurveyProject project,
        CancellationToken ct = default);
}

public class CrawlResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int ItemCount { get; set; }
}
```

### 크롤러별 사용 라이브러리

| 크롤러 | 라이브러리 | 이유 |
|--------|-----------|------|
| HeritageCrawler | Playwright | 문화유산포털 JS 렌더링 |
| CultureEncyCrawler | HtmlAgilityPack | 향토문화전자대전 정적 HTML |
| SoilCrawler | Playwright | 토양정보시스템 동적 페이지 |
| GeologyCrawler | Playwright | 지질정보 동적 페이지 |
| ReportDbCrawler | Playwright | 보고서 통합DB 검색 기능 |

### DocxExportService

```
ExportAsync(SurveyProject project, string outputPath)
��── Templates/survey-report-template.docx 로드
├── I. 조사개요 → 프로젝트 정보 치환
├── II. 주변환경
│   ├── 1. 자연·지리 환경 → GeographicEnvironment 삽입
│   └── 2. 역사·고고 환경 → HistoricalEnvironment 삽입
├── III. 조사내용
│   ├── 1. 문헌조사
│   │   ├── 1) 주변 문화재 현황 → CulturalHeritage 테이블 생성
│   │   └── 2) 지명유래 → PlaceNameOrigin 삽입
│   └── 2. 기존 조사이력 → PreviousSurvey 삽입
└── docx 저장
```

## MVVM 화면 구조

### Views + ViewModels

```
MainWindow
├── NavigationBar (사이드)
├── InputView          ← InputViewModel
│   ├── 주소 입력 TextBox
│   ├── 사업정보 입력 (사업명, 의뢰기관, 면적)
│   └── [수집 시작] 버튼
├── CollectionView     ← CollectionViewModel
│   ├── 전체 진행률 ProgressBar
│   └── 사이트별 상태 리스트
│       ├── 국가문화유산포털: ● 수집중...
│       ├── 향토문화전자대전: ✓ 완료 (12건)
│       └── ...
├── ResultView         ← ResultViewModel
│   ├── TabControl
│   │   ├── [문화재 현황] → DataGrid (순번, 유적명, 소재지, 시대, 거리)
│   │   ├── [자연·지리] → TextBlock
│   │   ├── [역사·고고] → TextBlock
│   │   ├── [지명유래] → TextBlock
│   │   └── [조사이력] → DataGrid
│   └── [GIS 수동입력] 영역 (TextBox)
└── ExportView         ← ExportViewModel
    ├── 출력 경로 선택
    └── [docx 내보내기] 버튼
```

### 데이터 흐름

```
InputView → [수집 시작]
  → InputViewModel.StartCollectionCommand
    → CrawlerOrchestrator.StartCollectionAsync()
      → 각 ICrawler.CollectAsync() → DB 저장
      → IProgress<CrawlProgress> → CollectionViewModel 바인딩 갱신
    → 완료 시 ResultView로 자동 이동
      → ResultViewModel이 DB에서 데이터 로드
        → ExportView에서 docx 내보내기
```

## 최종 디렉토리 구조

```
SurveyCollector/
├── App.xaml / App.xaml.cs
├── Models/
│   ├── SurveyProject.cs
│   ├── CulturalHeritage.cs
│   ├── HistoricalEnvironment.cs
│   ├── GeographicEnvironment.cs
│   ├── PlaceNameOrigin.cs
│   ├── PreviousSurvey.cs
│   ├── ManualInput.cs
│   ├── CrawlLog.cs
│   └── Enums.cs                 (ProjectStatus, CrawlStatus)
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── InputViewModel.cs
│   ├── CollectionViewModel.cs
│   ├── ResultViewModel.cs
│   └── ExportViewModel.cs
├── Views/
│   ├── MainWindow.xaml
│   ├── InputView.xaml
│   ├── CollectionView.xaml
│   ├── ResultView.xaml
│   └── ExportView.xaml
├── Services/
│   ├── Crawlers/
│   │   ├── ICrawler.cs
│   │   ├── CrawlResult.cs
│   │   ├── CrawlerOrchestrator.cs
│   │   ├── HeritageCrawler.cs
│   │   ├── CultureEncyCrawler.cs
│   │   ├── SoilCrawler.cs
│   │   ├── GeologyCrawler.cs
│   │   └── ReportDbCrawler.cs
│   ├── GeocodingService.cs
│   └── DocxExportService.cs
├── Data/
│   └── AppDbContext.cs
└── Templates/
    └── survey-report-template.docx
```
