using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 토양정보시스템 (soil.rda.go.kr) 크롤러
/// 대상지의 토양 특성 정보를 수집한다.
/// </summary>
public class SoilCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "토양정보시스템";

    public SoilCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        try
        {
            // 토양정보시스템은 주소 기반 검색 제공
            var address = project.Address;
            var url = $"https://soil.rda.go.kr/soil/surv/selectSoilSurvey.do?" +
                      $"searchAddr={Uri.EscapeDataString(address)}";

            var html = await GetWithRetryAsync(url, ct);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // 토양 정보 추출
            var content = ExtractSoilInfo(doc);

            if (!string.IsNullOrEmpty(content))
            {
                _db.GeographicEnvironments.Add(new GeographicEnvironment
                {
                    ProjectId = project.Id,
                    Category = "토양",
                    Content = content,
                    Source = SiteName
                });
                await _db.SaveChangesAsync(ct);
                return CrawlResult.Ok(1);
            }

            return CrawlResult.Ok(0);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private static string ExtractSoilInfo(HtmlDocument doc)
    {
        var sb = new System.Text.StringBuilder();

        // 토양 특성 테이블 파싱
        var tables = doc.DocumentNode.SelectNodes("//table");
        if (tables == null) return string.Empty;

        foreach (var table in tables)
        {
            var rows = table.SelectNodes(".//tr");
            if (rows == null) continue;

            foreach (var row in rows)
            {
                var ths = row.SelectNodes("th");
                var tds = row.SelectNodes("td");
                if (ths != null && tds != null)
                {
                    for (int i = 0; i < Math.Min(ths.Count, tds.Count); i++)
                    {
                        var key = ths[i].InnerText.Trim();
                        var val = tds[i].InnerText.Trim();
                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                            sb.AppendLine($"{key}: {val}");
                    }
                }
            }
        }

        return sb.ToString();
    }
}
