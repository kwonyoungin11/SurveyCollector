using System.Net.Http;
using System.Text.Json;
using HtmlAgilityPack;

namespace SurveyCollector.Services;

public class GeocodingService
{
    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders =
        {
            { "User-Agent", "SurveyCollector/1.0" }
        }
    };

    /// <summary>
    /// 주소를 좌표(위도, 경도)로 변환한다.
    /// Nominatim(OpenStreetMap) 크롤링 방식 사용.
    /// </summary>
    public async Task<(double lat, double lng)?> GetCoordinatesAsync(
        string address, CancellationToken ct = default)
    {
        try
        {
            var encoded = Uri.EscapeDataString(address);
            var url = $"https://nominatim.openstreetmap.org/search?q={encoded}&format=json&limit=1&countrycodes=kr";

            var response = await Http.GetStringAsync(url, ct);
            using var doc = JsonDocument.Parse(response);
            var results = doc.RootElement;

            if (results.GetArrayLength() == 0)
                return null;

            var first = results[0];
            var lat = double.Parse(first.GetProperty("lat").GetString()!);
            var lng = double.Parse(first.GetProperty("lon").GetString()!);

            return (lat, lng);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 두 좌표 간 거리(m)를 계산한다. (Haversine)
    /// </summary>
    public static int CalculateDistanceM(double lat1, double lng1, double lat2, double lng2)
    {
        const double R = 6371000;
        var dLat = ToRad(lat2 - lat1);
        var dLng = ToRad(lng2 - lng1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return (int)(R * c);
    }

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
}
