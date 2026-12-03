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
// Get a specific location by its id.
    public async Task<LocationDto> GetByIdAsync(int id)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync($"api/locations/{id}"));
        return (await response.Content.ReadFromJsonAsync<LocationDto>())!;
    }

    // Send the new location details to Tier 2.
    public async Task<LocationDto> AddAsync(LocationRequestDto dto)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsJsonAsync("api/locations", dto));
        return (await response.Content.ReadFromJsonAsync<LocationDto>())!;
    }

    // Update the location using its existing id.
    public async Task<LocationDto> UpdateAsync(int id, LocationRequestDto dto)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PutAsJsonAsync($"api/locations/{id}", dto));
        return (await response.Content.ReadFromJsonAsync<LocationDto>())!;
    }

    // Tier 3 checks if the location can be deleted.
    public async Task RemoveAsync(int id)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.DeleteAsync($"api/locations/{id}"));
    }
}
