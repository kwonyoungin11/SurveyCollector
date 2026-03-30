using System.Net.Http;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 크롤러 공통 기능: HTTP 클라이언트, 딜레이, 재시도
/// </summary>
public abstract class BaseCrawler
{
    protected static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders =
        {
            { "User-Agent", "SurveyCollector/1.0" },
            { "Accept-Language", "ko-KR,ko;q=0.9" }
        },
        Timeout = TimeSpan.FromSeconds(30)
    };

    /// <summary>요청 간 딜레이 (서버 부하 방지)</summary>
    protected async Task DelayAsync(CancellationToken ct, int ms = 1500)
    {
        await Task.Delay(ms, ct);
    }

    /// <summary>재시도 포함 HTTP GET</summary>
    protected async Task<string> GetWithRetryAsync(string url, CancellationToken ct, int maxRetries = 3)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                var response = await Http.GetAsync(url, ct);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(ct);
            }
            catch (HttpRequestException) when (i < maxRetries - 1)
            {
                await Task.Delay((i + 1) * 2000, ct); // 지수 백오프
            }
        }
        throw new HttpRequestException($"Failed to fetch {url} after {maxRetries} retries");
    }
}
