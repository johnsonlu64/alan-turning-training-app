using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TuringTrainer.Models;

namespace TuringTrainer.Services;

public sealed class AthleteProvisioningService
{
    private readonly HttpClient _httpClient = new();

    public async Task<AthleteImportResult> ImportAsync(IEnumerable<AthleteImportRow> rows, CancellationToken cancellationToken = default)
    {
        var session = Database.getClient().Auth.CurrentSession
            ?? throw new InvalidOperationException("Please sign in as a coach before importing athletes.");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Database.Url}/functions/v1/create-athletes");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        request.Content = JsonContent.Create(new { athletes = rows });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        AthleteImportResult? result = null;
        try
        {
            result = JsonSerializer.Deserialize<AthleteImportResult>(responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            // The body may be plain text when the function is unavailable.
        }

        if (!response.IsSuccessStatusCode)
        {
            string detail = result?.Error ?? responseBody.Trim();
            if (string.IsNullOrWhiteSpace(detail)) detail = "No error details were returned.";
            throw new InvalidOperationException($"Supabase import failed ({(int)response.StatusCode} {response.ReasonPhrase}): {detail}");
        }

        return result ?? throw new InvalidOperationException("Supabase returned an invalid import response.");
    }
}

public sealed class AthleteImportResult
{
    public List<AthleteImportOutcome> Results { get; set; } = new();
    public string? Error { get; set; }
}

public sealed class AthleteImportOutcome
{
    public string Email { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Error { get; set; }
}
