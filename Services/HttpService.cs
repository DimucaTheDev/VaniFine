using Serilog;

namespace VaniFine.Services;

public class HttpService
{
    private readonly HttpClient _http;

    public HttpService()
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.Add(new("VaniFine", Program.AppVersion.ToString(2)));
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public string? GetString(string url)
    {
        try
        {
            Log.Information("Fetching {Url}...", url);
            return _http.GetStringAsync(url).GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Log.Error(e, "Unable to complete HTTP request for {Url}", url);
        }

        return null;
    }
}