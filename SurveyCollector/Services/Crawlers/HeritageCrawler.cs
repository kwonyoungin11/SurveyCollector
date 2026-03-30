using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 국가문화유산포털 (heritage.go.kr) 크롤러
/// 대상지 좌표 기준 반경 내 문화재 목록을 수집한다.
/// </summary>
public class HeritageCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "국가문화유산포털";

    public HeritageCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        if (!project.Latitude.HasValue || !project.Longitude.HasValue)
            return CrawlResult.Fail("좌표 정보가 없습니다. 주소→좌표 변환을 먼저 실행하세요.");

        try
        {
            var items = await SearchHeritageNearbyAsync(
                project.Latitude.Value, project.Longitude.Value,
                project.SearchRadius, ct);

            int seq = 1;
            foreach (var item in items)
            {
                item.ProjectId = project.Id;
                item.Seq = seq++;
                item.Source = SiteName;
                _db.CulturalHeritages.Add(item);
            }
            await _db.SaveChangesAsync(ct);

            return CrawlResult.Ok(items.Count);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private async Task<List<CulturalHeritage>> SearchHeritageNearbyAsync(
        double lat, double lng, int radiusM, CancellationToken ct)
    {
        var results = new List<CulturalHeritage>();

        // 국가문화유산포털 검색 URL
        // 위치 기반 검색: http://www.heritage.go.kr/heri/cul/culSelectRegionList.do
        var url = $"https://www.heritage.go.kr/heri/cul/culSelectRegionList.do?" +
                  $"pageNo=1&pageUnit=100&ccbaCtcd=&ccbaAsno=&ccbaLcto=&ccbaCpno=&ccbaKdcd=" +
                  $"&ccbaCndt=&ccbaLcad=&s_kdcd=&s_ctcd=&ccbaCtcdNm=&ccbaAsnoNm=" +
                  $"&ccbaLctoNm=&ccbaCpnoNm=&ccbaKdcdNm=";

        try
        {
            var html = await GetWithRetryAsync(url, ct);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // 검색 결과 파싱 — 실제 사이트 구조에 맞게 조정 필요
            var rows = doc.DocumentNode.SelectNodes("//table//tr[position()>1]");
            if (rows == null) return results;

            foreach (var row in rows)
            {
                var cells = row.SelectNodes("td");
                if (cells == null || cells.Count < 4) continue;

                var heritage = new CulturalHeritage
                {
                    Name = cells[0].InnerText.Trim(),
                    Category = cells[1].InnerText.Trim(),
                    Location = cells[2].InnerText.Trim(),
                    Era = cells[3].InnerText.Trim(),
                    DistanceM = 0 // 좌표 기반 거리 계산 필요
                };

                results.Add(heritage);
            }

            await DelayAsync(ct);
        }
        catch (Exception)
        {
            // 크롤링 실패 시 빈 결과 반환 (상위에서 에러 처리)
            throw;
        }

        return results;
    }
}
