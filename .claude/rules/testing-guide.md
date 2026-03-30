# 테스트 가이드

## 테스트 구조

```
tests/
├── SurveyCollector.Tests/
│   ├── Crawlers/          # 크롤러 단위 테스트
│   ├── Services/          # 서비스 단위 테스트
│   ├── ViewModels/        # ViewModel 테스트
│   └── Integration/       # 통합 테스트 (실제 크롤링)
```

## 크롤러 테스트 전략

### 단위 테스트 (오프라인)
- 저장된 HTML 파일로 파싱 로직 테스트
- `tests/TestData/` 폴더에 샘플 HTML 저장
- HtmlAgilityPack 크롤러: HTML 문자열 → 파싱 결과 검증
- Playwright 크롤러: Mock 또는 저장된 HTML 사용

### 통합 테스트 (온라인)
- 실제 사이트에 접속하여 크롤링 동작 검증
- CI에서는 스킵 (`[Trait("Category", "Integration")]`)
- 로컬에서만 수동 실행

## ViewModel 테스트

- Command 실행 후 상태 변경 검증
- 크롤러 서비스는 Mock 주입 (ICrawler 인터페이스)
- IsCollecting, 진행률 등 Observable 프로퍼티 변경 확인

## docx 출력 테스트

- NPOI로 생성된 docx 파일을 다시 열어서 내용 검증
- 템플릿 플레이스홀더가 모두 치환되었는지 확인
- 테이블 행 수, 셀 내용 검증

## 네이밍 규칙

```csharp
[Fact]
public async Task CollectAsync_WithValidAddress_ReturnsHeritageList()

[Fact]
public void ParseHtml_WithEmptyTable_ReturnsEmptyList()
```

패턴: `메서드명_조건_기대결과`
