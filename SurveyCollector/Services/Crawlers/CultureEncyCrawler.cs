using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 한국향토문화전자대전 (grandculture.net) 크롤러
/// 지역별 지명유래, 역사환경, 고고환경 텍스트를 수집한다.
/// </summary>
public class CultureEncyCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "한국향토문화전자대전";

    // 지역별 서브도메인 매핑
    private static readonly Dictionary<string, string> RegionMap = new()
    {
        ["서울"] = "seoul", ["부산"] = "busan", ["대구"] = "daegu",
        ["인천"] = "incheon", ["광주"] = "gwangju", ["대전"] = "daejeon",
        ["울산"] = "ulsan", ["경기"] = "gyeonggi", ["강원"] = "gangwon",
        ["충북"] = "chungbuk", ["충남"] = "chungnam",
        ["전북"] = "jeonbuk", ["전남"] = "jeonnam",
        ["경북"] = "gyeongbuk", ["경남"] = "gyeongnam", ["제주"] = "jeju",
        ["안동"] = "andong", ["영주"] = "yeongju", ["봉화"] = "bonghwa",
        ["예천"] = "yecheon", ["경산"] = "gyeongsan",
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

            // 주소에서 지역명 추출
            var regionKey = ExtractRegion(project.Address);
            if (string.IsNullOrEmpty(regionKey))
                return CrawlResult.Fail("주소에서 지역명을 추출할 수 없습니다.");

            // 지명유래 수집
            var placeNames = await CollectPlaceNameOriginsAsync(regionKey, project.Address, ct);
            foreach (var pn in placeNames)
            {
                pn.ProjectId = project.Id;
                pn.Source = SiteName;
                _db.PlaceNameOrigins.Add(pn);
            }
            totalItems += placeNames.Count;

            // 역사환경 수집
            var historical = await CollectHistoricalAsync(regionKey, project.Address, ct);
            foreach (var h in historical)
            {
                h.ProjectId = project.Id;
                h.Source = SiteName;
                _db.HistoricalEnvironments.Add(h);
            }
            totalItems += historical.Count;

            await _db.SaveChangesAsync(ct);
            return CrawlResult.Ok(totalItems);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private async Task<List<PlaceNameOrigin>> CollectPlaceNameOriginsAsync(
        string regionKey, string address, CancellationToken ct)
    {
        var results = new List<PlaceNameOrigin>();

        if (!RegionMap.TryGetValue(regionKey, out var subdomain))
            return results;

        // 향토문화전자대전 지명유래 검색
        var searchUrl = $"http://{subdomain}.grandculture.net/Contents?dataType=01&contents_id=";

        try
        {
            var html = await GetWithRetryAsync(
                $"http://{subdomain}.grandculture.net/Search?keyword={Uri.EscapeDataString(ExtractDong(address) + " 유래")}",
                ct);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var links = doc.DocumentNode.SelectNodes("//a[contains(@href, 'Contents')]");
            if (links == null) return results;

            foreach (var link in links.Take(5)) // 상위 5건만
            {
                var href = link.GetAttributeValue("href", "");
                if (string.IsNullOrEmpty(href)) continue;

                var fullUrl = href.StartsWith("http")
                    ? href
                    : $"http://{subdomain}.grandculture.net{href}";

                await DelayAsync(ct);

                var contentHtml = await GetWithRetryAsync(fullUrl, ct);
                var contentDoc = new HtmlDocument();
                contentDoc.LoadHtml(contentHtml);

                var titleNode = contentDoc.DocumentNode.SelectSingleNode("//h2[@class='title']")
                    ?? contentDoc.DocumentNode.SelectSingleNode("//h1");
                var bodyNode = contentDoc.DocumentNode.SelectSingleNode("//div[@class='content']")
                    ?? contentDoc.DocumentNode.SelectSingleNode("//div[@id='content']");

                if (titleNode != null && bodyNode != null)
                {
                    results.Add(new PlaceNameOrigin
                    {
                        PlaceName = titleNode.InnerText.Trim(),
                        Origin = bodyNode.InnerText.Trim()
                    });
                }
            }
        }
        catch { /* 검색 실패 시 빈 결과 */ }

        return results;
    }

    private async Task<List<HistoricalEnvironment>> CollectHistoricalAsync(
        string regionKey, string address, CancellationToken ct)
    {
        var results = new List<HistoricalEnvironment>();

        if (!RegionMap.TryGetValue(regionKey, out var subdomain))
            return results;

        try
        {
            var html = await GetWithRetryAsync(
                $"http://{subdomain}.grandculture.net/Search?keyword={Uri.EscapeDataString(regionKey + " 역사")}",
                ct);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var links = doc.DocumentNode.SelectNodes("//a[contains(@href, 'Contents')]");
            if (links == null) return results;

            foreach (var link in links.Take(3))
            {
                var href = link.GetAttributeValue("href", "");
                if (string.IsNullOrEmpty(href)) continue;

                var fullUrl = href.StartsWith("http")
                    ? href
                    : $"http://{subdomain}.grandculture.net{href}";

                await DelayAsync(ct);

                var contentHtml = await GetWithRetryAsync(fullUrl, ct);
                var contentDoc = new HtmlDocument();
                contentDoc.LoadHtml(contentHtml);

                var bodyNode = contentDoc.DocumentNode.SelectSingleNode("//div[@class='content']")
                    ?? contentDoc.DocumentNode.SelectSingleNode("//div[@id='content']");

                if (bodyNode != null)
                {
                    results.Add(new HistoricalEnvironment
                    {
                        Section = "역사환경",
                        Content = bodyNode.InnerText.Trim()
                    });
                }
            }
        }
        catch { }

        return results;
    }

    private static string ExtractRegion(string address)
    {
        // "경상북도 영주시 이산면" → "영주"
        var parts = address.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var cleaned = part.Replace("시", "").Replace("군", "").Replace("구", "");
            if (RegionMap.ContainsKey(cleaned))
                return cleaned;
        }
        // 도 단위 매칭
        if (address.Contains("경상북도") || address.Contains("경북")) return "경북";
        if (address.Contains("경상남도") || address.Contains("경남")) return "경남";
        if (address.Contains("전라북도") || address.Contains("전북")) return "전북";
        if (address.Contains("전라남도") || address.Contains("전남")) return "전남";
        if (address.Contains("충청북도") || address.Contains("충북")) return "충북";
        if (address.Contains("충청남도") || address.Contains("충남")) return "충남";
        return parts.Length > 1 ? parts[1].Replace("시", "").Replace("군", "") : "";
    }

    private static string ExtractDong(string address)
    {
        // "경상북도 영주시 이산면 신암리" → "이산면 신암리"
        var parts = address.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3
            ? string.Join(" ", parts.Skip(2))
            : address;
    }
}
