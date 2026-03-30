using System.Net.Http;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 토양정보시스템 (soil.rda.go.kr) 크롤러
/// GeoServer WMS GetFeatureInfo로 좌표 기반 토양 정보를 수집한다.
/// </summary>
public class SoilCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "토양정보시스템";

    // 국립농업과학원 GeoServer WMS
    private const string GeoServerUrl = "https://gis.naas.go.kr/geoserver/ows";

    public SoilCrawler(AppDbContext db)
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

            // WMS GetFeatureInfo로 토양 정보 조회
            var content = await GetSoilInfoByWmsAsync(lat, lng, ct);

            if (string.IsNullOrWhiteSpace(content))
            {
                // WMS 실패 시 웹 페이지 크롤링 시도
                content = await GetSoilInfoByWebAsync(project.Address, ct);
            }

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

    /// <summary>
    /// GeoServer WMS GetFeatureInfo로 좌표 기반 토양 정보 조회
    /// </summary>
    private async Task<string> GetSoilInfoByWmsAsync(double lat, double lng, CancellationToken ct)
    {
        try
        {
            // BBOX: 좌표 중심 ±0.001도 (약 100m)
            var minX = lng - 0.001;
            var minY = lat - 0.001;
            var maxX = lng + 0.001;
            var maxY = lat + 0.001;

            var url = $"{GeoServerUrl}?" +
                      $"SERVICE=WMS&VERSION=1.3.0&REQUEST=GetFeatureInfo" +
                      $"&LAYERS=naas:soil_map&QUERY_LAYERS=naas:soil_map" +
                      $"&CRS=EPSG:4326" +
                      $"&BBOX={minY},{minX},{maxY},{maxX}" +
                      $"&WIDTH=256&HEIGHT=256" +
                      $"&I=128&J=128" +
                      $"&INFO_FORMAT=text/html";

            var response = await GetWithRetryAsync(url, ct);
            await DelayAsync(ct);

            // HTML 응답에서 토양 정보 추출
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(response);

            var sb = new System.Text.StringBuilder();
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

            // 테이블이 없으면 텍스트 전체 추출
            if (sb.Length == 0)
            {
                var text = doc.DocumentNode.InnerText.Trim();
                if (!string.IsNullOrWhiteSpace(text) && text.Length > 10)
                    sb.AppendLine(text);
            }

            return sb.ToString();
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// 웹 페이지 크롤링으로 토양 정보 수집 (WMS 실패 시 폴백)
    /// </summary>
    private async Task<string> GetSoilInfoByWebAsync(string address, CancellationToken ct)
    {
        try
        {
            var url = $"https://soil.rda.go.kr/soilmap/characteristic.do";
            var html = await GetWithRetryAsync(url, ct);

            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(html);

            // 토양 특성 페이지에서 기본 정보 추출
            var sb = new System.Text.StringBuilder();
            var infoNodes = doc.DocumentNode.SelectNodes("//div[contains(@class, 'result')]//text()");
            if (infoNodes != null)
            {
                foreach (var node in infoNodes)
                {
                    var text = node.InnerText.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                        sb.AppendLine(text);
                }
            }

            return sb.ToString();
        }
        catch
        {
            return string.Empty;
        }
    }
}
