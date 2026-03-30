using System.Net.Http;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 지질정보서비스 (KIGAM) 크롤러
/// OneGeology WMS GetFeatureInfo로 좌표 기반 지질 정보를 수집한다.
/// 인증 불필요.
/// </summary>
public class GeologyCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "지질정보서비스";

    // OneGeology WMS (무인증, 1:1M 기반암 지질도)
    private const string OneGeologyUrl = "http://onegeology.kigam.re.kr/cgi-bin/KIGAM_Bedrock_Geology/wms";
    private const string LayerName = "KOR_KIGAM_1M_BLS";

    public GeologyCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        if (!project.Latitude.HasValue || !project.Longitude.HasValue)
            return CrawlResult.Fail("좌표 정보가 없습니다.");

        try
        {
            var lat = project.Latitude.Value;
            var lng = project.Longitude.Value;

            var content = await GetGeologyByWmsAsync(lat, lng, ct);

            if (!string.IsNullOrEmpty(content))
            {
                _db.GeographicEnvironments.Add(new GeographicEnvironment
                {
                    ProjectId = project.Id,
                    Category = "지질",
                    Content = content,
                    Source = $"{SiteName} (OneGeology WMS)"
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

    /// <summary>
    /// OneGeology WMS GetFeatureInfo로 좌표 기반 지질 정보 조회
    /// </summary>
    private async Task<string> GetGeologyByWmsAsync(double lat, double lng, CancellationToken ct)
    {
        try
        {
            var minX = lng - 0.005;
            var minY = lat - 0.005;
            var maxX = lng + 0.005;
            var maxY = lat + 0.005;

            var url = $"{OneGeologyUrl}?" +
                      $"SERVICE=WMS&VERSION=1.1.1&REQUEST=GetFeatureInfo" +
                      $"&LAYERS={LayerName}&QUERY_LAYERS={LayerName}" +
                      $"&SRS=EPSG:4326" +
                      $"&BBOX={minX},{minY},{maxX},{maxY}" +
                      $"&WIDTH=256&HEIGHT=256" +
                      $"&X=128&Y=128" +
                      $"&INFO_FORMAT=text/html";

            var response = await GetWithRetryAsync(url, ct);
            await DelayAsync(ct);

            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(response);

            var sb = new System.Text.StringBuilder();

            // 테이블에서 지질 정보 추출
            var tables = doc.DocumentNode.SelectNodes("//table");
            if (tables != null)
            {
                foreach (var table in tables)
                {
                    var rows = table.SelectNodes(".//tr");
                    if (rows == null) continue;
                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes("th|td");
                        if (cells == null) continue;
                        var line = string.Join(": ", cells.Select(c => c.InnerText.Trim()));
                        if (!string.IsNullOrWhiteSpace(line))
                            sb.AppendLine(line);
                    }
                }
            }

            // 테이블이 없으면 본문 텍스트 추출
            if (sb.Length == 0)
            {
                var body = doc.DocumentNode.SelectSingleNode("//body");
                if (body != null)
                {
                    var text = body.InnerText.Trim();
                    if (!string.IsNullOrWhiteSpace(text) && text.Length > 10)
                        sb.AppendLine(text);
                }
            }

            var result = sb.ToString();

            // 한글 번역 보충 (영문 지질 용어 → 한글 설명)
            if (!string.IsNullOrEmpty(result))
            {
                result = $"[좌표: 위도 {lat:F6}, 경도 {lng:F6}]\n" + result;
            }

            return result;
        }
        catch
        {
            return string.Empty;
        }
    }
}
