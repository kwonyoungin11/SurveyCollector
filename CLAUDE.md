# SurveyCollector — 문화재 지표조사 사전정보 수집기

대상지 주소를 입력하면 5개 사이트를 크롤링하여 문화재 지표조사 보고서용 사전정보를 자동 수집하고, 보고서 양식(docx)으로 출력하는 Windows 데스크톱 앱.

## 기술 스택

| 영역 | 기술 | 버전 |
|------|------|------|
| 런타임 | .NET 8 LTS | 8.0 |
| UI | WPF + CommunityToolkit.Mvvm | MVVM 패턴 |
| 크롤링 (JS) | Playwright | 1.51+ |
| 크롤링 (정적) | HtmlAgilityPack | 1.12.4 |
| docx 생성 | NPOI | 2.7.6 |
| 로컬 DB | SQLite + EF Core | 8.0.x |

## 명령어

```bash
# 빌드
dotnet build SurveyCollector/SurveyCollector.csproj

# 실행
dotnet run --project SurveyCollector

# 테스트
dotnet test tests/

# Playwright 브라우저 설치 (최초 1회)
pwsh SurveyCollector/bin/Debug/net8.0-windows/playwright.ps1 install
```

## 디렉토리 구조

```
SurveyCollector/
├── Models/              # 데이터 모델 (CulturalHeritage, Geology, Soil 등)
├── ViewModels/          # MVVM ViewModel (ObservableProperty, RelayCommand)
├── Views/               # XAML 화면 (주소입력, 수집진행, 결과확인)
├── Services/
│   ├── Crawlers/        # 사이트별 크롤러 (ICrawler 인터페이스 구현)
│   │   ├── HeritageCrawler.cs      # 국가문화유산포털
│   │   ├── CultureEncyCrawler.cs   # 한국향토문화전자대전
│   │   ├── SoilCrawler.cs          # 토양정보시스템
│   │   ├── GeologyCrawler.cs       # 지질정보서비스
│   │   └── ReportDbCrawler.cs      # 문화재조사보고서 통합DB
│   ├── GeocodingService.cs         # 주소→좌표 변환
│   └── DocxExportService.cs        # NPOI docx 보고서 생성
├── Data/                # EF Core DbContext, 마이그레이션
└── Templates/           # docx 보고서 템플릿 파일
```

## 핵심 컨벤션

### 1. MVVM 엄격 분리
- View(.xaml.cs)에 비즈니스 로직 금지 — ViewModel에서 처리
- `[ObservableProperty]`, `[RelayCommand]` 어트리뷰트 사용 (CommunityToolkit)
- View ↔ ViewModel 연결은 DataContext 바인딩으로만

### 2. 크롤러 모듈화
- 모든 크롤러는 `ICrawler` 인터페이스 구현
- 사이트별 1파일 1클래스, 독립적으로 수정 가능
- Playwright 사용 크롤러와 HtmlAgilityPack 사용 크롤러 명확히 구분

### 3. 비동기 필수
- 크롤링, DB 접근, 파일 I/O는 반드시 async/await
- UI 스레드 블로킹 금지

### 4. 한글 도메인 용어
- 문화재 도메인 용어는 한글 그대로 사용 (클래스명/변수명은 영문)
- 주석과 문자열은 한글 허용

### 5. docx 템플릿 패턴
- Templates/ 폴더의 .docx 파일을 열어서 플레이스홀더 치환
- NPOI XWPFDocument로 Paragraph/Run 순회 후 SetText

## 자주 실수하는 패턴

```
❌ View code-behind에서 직접 크롤링 호출
✅ ViewModel의 RelayCommand에서 Service를 통해 호출

❌ 크롤링을 동기 메서드로 실행 (UI 멈춤)
✅ async Task로 실행, ViewModel에서 await

❌ 하나의 크롤러에서 여러 사이트 처리
✅ 사이트별 독립 크롤러 클래스 (ICrawler 구현)

❌ 하드코딩된 CSS 셀렉터/XPath를 크롤러 메서드 안에 직접 작성
✅ 상수 또는 설정으로 분리하여 사이트 구조 변경 시 쉽게 수정

❌ Playwright 브라우저를 매 요청마다 새로 생성
✅ 브라우저 인스턴스 재사용, Page만 새로 생성
```

## 문서 참조
- PRD: `docs/PRD.md`
- 비전: `docs/PROJECT-VISION.md`
- 기술 결정: `docs/TECH-DECISION.md`
- 코딩 규칙: `.claude/rules/coding-standards.md`
- 보안 정책: `.claude/rules/security-policy.md`
- 테스트 가이드: `.claude/rules/testing-guide.md`
