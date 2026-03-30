# 기술 스택 결정서
- 결정일: 2026-03-30
- 기준: PRD 요구사항 + Context7 최신 문서 조사

## 최종 선택

| 영역 | 기술 | 버전 | 선정 이유 |
|------|------|------|-----------|
| 런타임 | .NET 8 (LTS) | 8.0 | 2026년 11월까지 장기 지원, 안정성 최우선 |
| UI | WPF | .NET 8 내장 | MVVM 패턴 기본 지원, 데이터 바인딩 강력, Windows 데스크톱 최적 |
| MVVM 도구 | CommunityToolkit.Mvvm | 최신 | ObservableProperty, RelayCommand 등 보일러플레이트 코드 자동 생성 |
| 크롤링 (JS 사이트) | Playwright | 1.51+ | JS 렌더링 필수 사이트용, headless 브라우저, NetworkIdle 대기 지원 |
| 크롤링 (정적 사이트) | HtmlAgilityPack | 1.12.4 | 정적 HTML 파싱, XPath/LINQ 지원, 가볍고 빠름 |
| docx 생성 | NPOI | 2.7.6 | 테이블/문단 생성 API가 직관적, 템플릿 기반 치환 가능, Open XML SDK보다 간결 |
| 로컬 DB | SQLite (EF Core) | Microsoft.EntityFrameworkCore.Sqlite 8.x | 로컬 저장, 설치 불필요, EF Core로 LINQ 쿼리 가능 |
| 지오코딩 | 크롤링 기반 | - | 주소→좌표 변환 (API 미사용 원칙에 따라 크롤링) |

## 비교 분석표

### UI 프레임워크

| 항목 | WPF | WinForms | MAUI |
|------|-----|----------|------|
| MVVM 지원 | 기본 내장 | 수동 구현 필요 | 기본 지원 |
| UI 커스터마이징 | XAML로 자유로움 | 제한적 | XAML 지원 |
| 학습 곡선 | 중간 | 낮음 | 높음 |
| Windows 전용 | O | O | 크로스플랫폼 (오버킬) |
| **추천** | **O** | | |

선정: **WPF** — MVVM 패턴으로 크롤링 로직과 UI를 깔끔하게 분리, 진행률 표시 등 데이터 바인딩에 강점

### 크롤링 라이브러리

| 항목 | Playwright | HtmlAgilityPack | Selenium |
|------|-----------|-----------------|----------|
| JS 렌더링 | O | X | O |
| 속도 | 빠름 (headless) | 가장 빠름 (HTTP만) | 느림 |
| 설치 크기 | 큼 (브라우저 포함) | 작음 | 큼 |
| HTML 파싱 | 기본 제공 | XPath/LINQ 강력 | 제한적 |
| **용도** | **JS 필수 사이트** | **정적 HTML 사이트** | 탈락 |

선정: **하이브리드** — Playwright(JS 렌더링 사이트) + HtmlAgilityPack(정적 사이트)로 사이트 특성에 맞게 사용

### docx 생성

| 항목 | NPOI (2.7.6) | Open XML SDK (3.5.1) |
|------|-------------|---------------------|
| API 수준 | 중간 (직관적) | 저수준 (XML 직접 매핑) |
| 코드 양 | 적음 | 많음 (장황) |
| 테이블 생성 | `CreateTable(rows, cols)` 한 줄 | Table/TableRow/TableCell 수동 조립 |
| 템플릿 치환 | Paragraph/Run 순회로 가능 | 동일하나 더 복잡 |
| 유지보수 | 커뮤니티 | Microsoft 공식 |
| **추천** | **O** | |

선정: **NPOI** — 보고서 양식 템플릿에 데이터를 채워넣는 패턴에 가장 적합, 코드가 간결

### 로컬 DB

| 항목 | SQLite + EF Core | JSON 파일 |
|------|------------------|-----------|
| 검색/필터링 | LINQ 쿼리 강력 | 수동 구현 |
| 수집 이력 관리 | 자연스러움 | 파일 관리 복잡 |
| 설치 | NuGet만으로 완료 | 없음 |
| **추천** | **O** | |

선정: **SQLite + EF Core** — 수집 이력 저장, 문화재 데이터 검색에 적합

## 탈락 후보 및 사유

| 기술 | 사유 |
|------|------|
| WinForms | MVVM 미지원, UI 커스터마이징 제한 |
| MAUI | Windows 전용 앱에 크로스플랫폼은 불필요한 복잡성 |
| Selenium | Playwright 대비 느리고, API가 구식 |
| Open XML SDK | NPOI 대비 코드가 2~3배 장황, 같은 결과에 더 많은 작업량 |
| JSON 파일 저장 | 수집 이력 관리와 검색에 불리 |

## 프로젝트 구조 (예상)

```
SurveyCollector/
├── SurveyCollector.sln
├── SurveyCollector/                    # WPF 앱 프로젝트
│   ├── App.xaml
│   ├── Models/                         # 데이터 모델 (문화재, 지질, 토양 등)
│   ├── ViewModels/                     # MVVM ViewModel
│   ├── Views/                          # XAML 화면
│   ├── Services/
│   │   ├── Crawlers/                   # 사이트별 크롤러 모듈
│   │   │   ├── HeritageCrawler.cs      # 국가문화유산포털
│   │   │   ├── CultureEncyCrawler.cs   # 한국향토문화전자대전
│   │   │   ├── SoilCrawler.cs          # 토양정보시스템
│   │   │   ├── GeologyCrawler.cs       # 지질정보서비스
│   │   │   └── ReportDbCrawler.cs      # 문화재조사보고서 통합DB
│   │   ├── GeocodingService.cs         # 주소→좌표 변환
│   │   └── DocxExportService.cs        # docx 보고서 생성
│   ├── Data/                           # EF Core DbContext, 마이그레이션
│   └── Templates/                      # docx 보고서 템플릿
└── SurveyCollector.Tests/              # 단위 테스트
```

## 향후 고려 사항

- 크롤링 대상 사이트 구조 변경 시 해당 Crawler 모듈만 수정하면 됨 (모듈화 설계)
- Playwright 브라우저 바이너리 크기(~150MB)가 크므로, 정적 사이트는 HtmlAgilityPack으로 처리하여 최소화
- docx 템플릿 파일을 외부에서 교체 가능하도록 설계 (Templates/ 폴더)
- .NET 8 LTS 지원 종료(2026.11) 전에 .NET 10 LTS로 마이그레이션 계획 필요
