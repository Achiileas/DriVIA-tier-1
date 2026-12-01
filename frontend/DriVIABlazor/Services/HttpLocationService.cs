using System.Net.Http.Json;
using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

public class HttpLocationService : ILocationService
{
    private readonly HttpClient client;

    public HttpLocationService(HttpClient client)
    {
        this.client = client;
    }

    public async Task<List<LocationDto>> GetAllAsync()
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync("api/locations"));
        return await response.Content.ReadFromJsonAsync<List<LocationDto>>() ?? new();
    }
}