using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 문화재조사보고서 통합DB 크롤러
/// 대상지 인근의 기존 문화재 조사 보고서 이력을 수집한다.
/// </summary>
public class ReportDbCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "문화재조사보고서 통합DB";

    public ReportDbCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        try
        {
            // 지역명으로 기존 조사보고서 검색
            var regionKeyword = ExtractSearchKeyword(project.Address);
            var url = $"https://www.heritage.go.kr/heri/cul/culSelectRegionList.do?" +
                      $"keyword={Uri.EscapeDataString(regionKeyword)}&pageUnit=20";

            var html = await GetWithRetryAsync(url, ct);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var surveys = ParseSurveyResults(doc);

            foreach (var s in surveys)
            {
                s.ProjectId = project.Id;
                s.Source = SiteName;
                _db.PreviousSurveys.Add(s);
            }
            await _db.SaveChangesAsync(ct);

            return CrawlResult.Ok(surveys.Count);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private static List<PreviousSurvey> ParseSurveyResults(HtmlDocument doc)
    {
        var results = new List<PreviousSurvey>();

        var rows = doc.DocumentNode.SelectNodes("//table//tr[position()>1]");
        if (rows == null) return results;

        foreach (var row in rows)
        {
            var cells = row.SelectNodes("td");
            if (cells == null || cells.Count < 3) continue;

            results.Add(new PreviousSurvey
            {
                ReportName = cells[0].InnerText.Trim(),
                SurveyYear = cells.Count > 1 ? cells[1].InnerText.Trim() : null,
                Institution = cells.Count > 2 ? cells[2].InnerText.Trim() : null,
                Summary = cells.Count > 3 ? cells[3].InnerText.Trim() : null,
            });
        }

        return results;
    }

    private static string ExtractSearchKeyword(string address)
    {
        // "경상북도 영주시 이산면 신암리" → "영주 이산면"
        var parts = address.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 3)
            return $"{parts[1].Replace("시", "").Replace("군", "")} {parts[2]}";
        if (parts.Length >= 2)
            return parts[1];
        return address;
    }
}
