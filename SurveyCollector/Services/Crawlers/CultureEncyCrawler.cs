using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 한국향토문화전자대전 (grandculture.net) 크롤러
/// 정적 HTML. 지역별 서브도메인 + 검색/콘텐츠 페이지 크롤링.
/// [명칭 유래] 섹션에서 지명유래, 역사 관련 콘텐츠에서 역사환경 수집.
/// </summary>
public class CultureEncyCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "한국향토문화전자대전";

    // 지역별 서브도메인 매핑 (활성 사이트만)
    private static readonly Dictionary<string, string> RegionSubdomains = new()
    {
        ["영주"] = "yeongju", ["안동"] = "andong", ["봉화"] = "bonghwa",
        ["예천"] = "yecheon", ["경산"] = "gyeongsan", ["상주"] = "sangju",
        ["문경"] = "mungyeong", ["영천"] = "yeongcheon", ["경주"] = "gyeongju",
        ["포항"] = "pohang", ["김천"] = "gimcheon", ["구미"] = "gumi",
        ["대구"] = "daegu", ["부산"] = "busan", ["울산"] = "ulsan",
        ["창원"] = "changwon", ["진주"] = "jinju", ["청주"] = "cheongju",
        ["전주"] = "jeonju", ["광주"] = "gwangju", ["서울"] = "seoul",
    };

    public CultureEncyCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        try
        {
            int totalItems = 0;

            var (regionKey, subdomain) = ResolveRegion(project.Address);
            if (string.IsNullOrEmpty(subdomain))
                return CrawlResult.Fail($"주소에서 지역을 찾을 수 없습니다: {project.Address}");

            var baseUrl = $"http://{subdomain}.grandculture.net/{subdomain}";

            // 1. 지명유래 수집: "지명" 카테고리 검색
            var dongName = ExtractDong(project.Address);
            var placeNames = await SearchAndCollectAsync(
                baseUrl, $"{dongName} 유래", "명칭 유래", ct);

            foreach (var pn in placeNames)
            {
                _db.PlaceNameOrigins.Add(new PlaceNameOrigin
                {
                    ProjectId = project.Id,
                    PlaceName = pn.title,
                    Origin = pn.content,
                    Source = SiteName
                });
            }
            totalItems += placeNames.Count;

            await DelayAsync(ct);

            // 2. 역사환경 수집: 지역명 + "역사" 검색
            var historicals = await SearchAndCollectAsync(
                baseUrl, $"{regionKey} 역사", null, ct);

            foreach (var h in historicals.Take(3))
            {
                _db.HistoricalEnvironments.Add(new HistoricalEnvironment
                {
                    ProjectId = project.Id,
                    Section = "역사환경",
                    Content = $"[{h.title}]\n{h.content}",
                    Source = SiteName
                });
            }
            totalItems += Math.Min(historicals.Count, 3);

            await _db.SaveChangesAsync(ct);
            return CrawlResult.Ok(totalItems);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    /// <summary>
    /// 검색 후 결과 페이지의 콘텐츠를 수집한다.
    /// </summary>
    private async Task<List<(string title, string content)>> SearchAndCollectAsync(
        string baseUrl, string keyword, string? targetSection, CancellationToken ct)
    {
        var results = new List<(string title, string content)>();

        try
        {
            // 검색 실행
            var searchUrl = $"{baseUrl}/search?collection=text" +
                            $"&keyword={Uri.EscapeDataString(keyword)}&page=1";

            var html = await GetWithRetryAsync(searchUrl, ct);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // 검색 결과에서 링크 추출
            var links = doc.DocumentNode.SelectNodes(
                "//a[contains(@href, '/search/GC') or contains(@href, '/toc/GC')]");

            if (links == null) return results;

            foreach (var link in links.Take(5))
            {
                var href = link.GetAttributeValue("href", "");
                if (string.IsNullOrEmpty(href)) continue;

                // 상대 URL → 절대 URL
                var articleUrl = href.StartsWith("http")
                    ? href
                    : $"{baseUrl.TrimEnd('/')}{href}";

                // toc URL로 변환 (검색 결과 URL → 콘텐츠 URL)
                if (articleUrl.Contains("/search/GC"))
                {
                    var gcId = ExtractGcId(articleUrl);
                    if (!string.IsNullOrEmpty(gcId))
                        articleUrl = $"{baseUrl}/toc/{gcId}";
                }

                await DelayAsync(ct);

                try
                {
                    var articleHtml = await GetWithRetryAsync(articleUrl, ct);
                    var articleDoc = new HtmlDocument();
                    articleDoc.LoadHtml(articleHtml);

                    // 제목 추출
                    var titleNode = articleDoc.DocumentNode.SelectSingleNode("//h2")
                        ?? articleDoc.DocumentNode.SelectSingleNode("//h1");
                    var title = titleNode?.InnerText.Trim() ?? keyword;

                    // 콘텐츠 추출
                    string content;
                    if (!string.IsNullOrEmpty(targetSection))
                    {
                        // 특정 섹션만 추출 (예: [명칭 유래])
                        content = ExtractSection(articleDoc, targetSection);
                    }
                    else
                    {
                        // 전체 본문 추출
                        content = ExtractFullContent(articleDoc);
                    }

                    if (!string.IsNullOrWhiteSpace(content) && content.Length > 20)
                    {
                        results.Add((title, content));
                    }
                }
                catch { /* 개별 기사 실패 무시 */ }
            }
        }
        catch { /* 검색 실패 */ }

        return results;
    }

    /// <summary>
    /// 기사에서 특정 섹션 (예: [명칭 유래])의 텍스트를 추출한다.
    /// </summary>
    private static string ExtractSection(HtmlDocument doc, string sectionName)
    {
        var body = doc.DocumentNode.InnerText;
        var marker = $"[{sectionName}]";
        var idx = body.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0)
        {
            // 공백 없는 버전 시도
            marker = $"[{sectionName.Replace(" ", "")}]";
            idx = body.IndexOf(marker, StringComparison.Ordinal);
        }
        if (idx < 0) return string.Empty;

        var start = idx + marker.Length;
        // 다음 섹션 시작점 찾기
        var nextSection = body.IndexOf('[', start + 1);
        var end = nextSection > 0 ? nextSection : Math.Min(start + 2000, body.Length);

        return body[start..end].Trim();
    }

    /// <summary>
    /// 기사 전체 본문을 추출한다.
    /// </summary>
    private static string ExtractFullContent(HtmlDocument doc)
    {
        // 콘텐츠 영역 선택
        var contentNode = doc.DocumentNode.SelectSingleNode("//div[@id='container']")
            ?? doc.DocumentNode.SelectSingleNode("//div[contains(@class, 'content')]")
            ?? doc.DocumentNode.SelectSingleNode("//article");

        if (contentNode != null)
        {
            var text = contentNode.InnerText.Trim();
            return text.Length > 3000 ? text[..3000] + "..." : text;
        }

        return string.Empty;
    }

    private static string? ExtractGcId(string url)
    {
        // URL에서 GC로 시작하는 ID 추출
        var idx = url.IndexOf("GC", StringComparison.Ordinal);
        if (idx < 0) return null;
        var end = url.IndexOfAny(['?', '&', '/'], idx + 2);
        return end > 0 ? url[idx..end] : url[idx..];
    }

    private static (string regionKey, string? subdomain) ResolveRegion(string address)
    {
        var parts = address.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var cleaned = part.Replace("시", "").Replace("군", "").Replace("구", "");
            if (RegionSubdomains.TryGetValue(cleaned, out var sub))
                return (cleaned, sub);
        }
        return ("", null);
    }

    private static string ExtractDong(string address)
    {
        var parts = address.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // "경상북도 영주시 이산면 신암리" → "이산면 신암리"
        return parts.Length >= 4
            ? string.Join(" ", parts.Skip(2).Take(2))
            : parts.Length >= 3
                ? string.Join(" ", parts.Skip(2))
                : address;
    }
}
