using System.Net.Http;
using System.Xml.Linq;
using SurveyCollector.Data;
using SurveyCollector.Models;
using SurveyCollector.Services;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 국가문화유산포털 크롤러
/// KHS Open API (khs.go.kr)로 좌표 포함 문화재 목록을 가져온 후,
/// 대상지 좌표 기준 반경 내 항목을 필터링한다. API 키 불필요.
/// </summary>
public class HeritageCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "국가문화유산포털";

    // KHS Open API (무인증)
    private const string ListApiUrl = "http://www.khs.go.kr/cha/SearchKindOpenapiList.do";
    private const string DetailApiUrl = "http://www.khs.go.kr/cha/SearchKindOpenapiDt.do";

    // 경상북도 코드
    private static readonly Dictionary<string, string> RegionCodes = new()
    {
        ["서울"] = "11", ["부산"] = "21", ["대구"] = "22", ["인천"] = "23",
        ["광주"] = "24", ["대전"] = "25", ["울산"] = "26", ["세종"] = "29",
        ["경기"] = "31", ["강원"] = "32", ["충북"] = "33", ["충남"] = "34",
        ["전북"] = "35", ["전남"] = "36", ["경북"] = "37", ["경남"] = "38",
        ["제주"] = "39",
    };

    public HeritageCrawler(AppDbContext db)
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
            var radiusM = project.SearchRadius;

            // 1. 지역 코드 추출
            var regionCode = GetRegionCode(project.Address);

            // 2. 해당 지역 전체 문화재 목록 가져오기 (좌표 포함)
            var allItems = await FetchHeritageListAsync(regionCode, ct);

            // 3. 반경 내 항목 필터링
            var nearbyItems = allItems
                .Where(item => item.lat != 0 && item.lng != 0)
                .Select(item => new
                {
                    Item = item,
                    Distance = GeocodingService.CalculateDistanceM(lat, lng, item.lat, item.lng)
                })
                .Where(x => x.Distance <= radiusM)
                .OrderBy(x => x.Distance)
                .ToList();

            // 4. DB에 저장
            int seq = 1;
            foreach (var entry in nearbyItems)
            {
                var detail = await FetchHeritageDetailAsync(
                    entry.Item.kdcd, entry.Item.asno, entry.Item.ctcd, ct);

                _db.CulturalHeritages.Add(new CulturalHeritage
                {
                    ProjectId = project.Id,
                    Seq = seq++,
                    Name = entry.Item.name,
                    Location = detail?.address ?? entry.Item.district,
                    Era = detail?.era ?? "",
                    DistanceM = entry.Distance,
                    Category = entry.Item.designation,
                    HeritageType = entry.Item.kdcd,
                    Description = detail?.content ?? "",
                    Source = SiteName
                });

                await DelayAsync(ct, 500);
            }

            await _db.SaveChangesAsync(ct);
            return CrawlResult.Ok(nearbyItems.Count);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private async Task<List<HeritageItem>> FetchHeritageListAsync(
        string? regionCode, CancellationToken ct)
    {
        var items = new List<HeritageItem>();
        int pageIndex = 1;
        bool hasMore = true;

        while (hasMore)
        {
            var url = $"{ListApiUrl}?pageUnit=100&pageIndex={pageIndex}";
            if (!string.IsNullOrEmpty(regionCode))
                url += $"&ccbaCtcd={regionCode}";

            var xml = await GetWithRetryAsync(url, ct);
            var doc = XDocument.Parse(xml);
            var itemElements = doc.Descendants("item").ToList();

            if (itemElements.Count == 0)
            {
                hasMore = false;
                break;
            }

            foreach (var el in itemElements)
            {
                var cancelled = el.Element("ccbaCncl")?.Value;
                if (cancelled == "Y") continue; // 해제된 문화재 제외

                double.TryParse(el.Element("latitude")?.Value, out var lat);
                double.TryParse(el.Element("longitude")?.Value, out var lng);

                items.Add(new HeritageItem
                {
                    name = el.Element("ccbaMnm1")?.Value ?? "",
                    designation = el.Element("ccmaName")?.Value ?? "",
                    district = $"{el.Element("ccbaCtcdNm")?.Value} {el.Element("ccsiName")?.Value}".Trim(),
                    lat = lat,
                    lng = lng,
                    kdcd = el.Element("ccbaKdcd")?.Value ?? "",
                    asno = el.Element("ccbaAsno")?.Value ?? "",
                    ctcd = el.Element("ccbaCtcd")?.Value ?? "",
                });
            }

            pageIndex++;
            await DelayAsync(ct, 500);

            // 안전장치: 최대 50페이지
            if (pageIndex > 50) break;
        }

        return items;
    }

    private async Task<HeritageDetail?> FetchHeritageDetailAsync(
        string kdcd, string asno, string ctcd, CancellationToken ct)
    {
        try
        {
            var url = $"{DetailApiUrl}?ccbaKdcd={kdcd}&ccbaAsno={asno}&ccbaCtcd={ctcd}";
            var xml = await GetWithRetryAsync(url, ct);
            var doc = XDocument.Parse(xml);
            var item = doc.Descendants("item").FirstOrDefault();
            if (item == null) return null;

            return new HeritageDetail
            {
                address = item.Element("ccbaLcad")?.Value ?? "",
                content = item.Element("content")?.Value ?? "",
                era = item.Element("ccceName")?.Value ?? "",
            };
        }
        catch
        {
            return null;
        }
    }

    private static string? GetRegionCode(string address)
    {
        foreach (var kv in RegionCodes)
        {
            if (address.Contains(kv.Key))
                return kv.Value;
        }
        // 도 단위 매칭
        if (address.Contains("경상북도")) return "37";
        if (address.Contains("경상남도")) return "38";
        if (address.Contains("전라북도")) return "35";
        if (address.Contains("전라남도")) return "36";
        if (address.Contains("충청북도")) return "33";
        if (address.Contains("충청남도")) return "34";
        return null;
    }

    private record HeritageItem
    {
        public string name { get; init; } = "";
        public string designation { get; init; } = "";
        public string district { get; init; } = "";
        public double lat { get; init; }
        public double lng { get; init; }
        public string kdcd { get; init; } = "";
        public string asno { get; init; } = "";
        public string ctcd { get; init; } = "";
    }

    private record HeritageDetail
    {
        public string address { get; init; } = "";
        public string content { get; init; } = "";
        public string era { get; init; } = "";
    }
}
