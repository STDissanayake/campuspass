using System.Text.Json;
using Booking.Api.Models;

namespace Booking.Api.Services;

public interface IEventClient
{
    Task<EventDetails?> GetEventAsync(Guid eventId, string bearerToken);
}

public class EventClient : IEventClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public EventClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<EventDetails?> GetEventAsync(Guid eventId, string bearerToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/events/{eventId}");
        request.Headers.TryAddWithoutValidation("Authorization", bearerToken);

        using var response = await _httpClient.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<EventDetails>(stream, JsonOptions)
               ?? throw new InvalidOperationException("Event service returned an empty response.");
    }
}
