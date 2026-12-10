using System.Net.Http.Json;
using System.Net.Http.Headers;
using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

public class HttpVehicleService : IVehicleService
{
    private readonly HttpClient client;

    public HttpVehicleService(HttpClient client)
    {
        this.client = client;
    }

    public async Task<List<VehicleDto>> GetAllAsync()
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync("api/vehicles"));
        return await response.Content.ReadFromJsonAsync<List<VehicleDto>>() ?? new();
    }

    public async Task<VehicleDto> GetByIdAsync(int id)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync($"api/vehicles/{id}"));
        return (await response.Content.ReadFromJsonAsync<VehicleDto>())!;
    }

    public async Task<List<VehicleDto>> GetAvailableAsync(int locationId, DateTime pickupDate, DateTime returnDate)
    {
        string url = $"api/vehicles/available?locationId={locationId}" +
                     $"&pickupDate={pickupDate.ToStandardDateTime()}" +
                     $"&returnDate={returnDate.ToStandardDateTime()}";

        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync(url));
        return await response.Content.ReadFromJsonAsync<List<VehicleDto>>() ?? new();
    }

    public async Task<VehicleDto> AddAsync(CreateVehicleDto dto)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsJsonAsync("api/vehicles", dto));
        return (await response.Content.ReadFromJsonAsync<VehicleDto>())!;
    }

    public async Task<VehicleDto> UpdateAsync(int id, UpdateVehicleDto dto)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PutAsJsonAsync($"api/vehicles/{id}", dto));
        return (await response.Content.ReadFromJsonAsync<VehicleDto>())!;
    }

    public async Task<VehicleDto> UpdateStatusAsync(int id, string status)
    {
        UpdateVehicleStatusDto dto = new() { Status = status };

        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PutAsJsonAsync($"api/vehicles/{id}/status", dto));
        return (await response.Content.ReadFromJsonAsync<VehicleDto>())!;
    }

    public async Task RemoveAsync(int id)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.DeleteAsync($"api/vehicles/{id}"));
    }

    public async Task<VehicleImageDto?> GetImageAsync(int id)
    {
        try
        {
            using HttpResponseMessage response = await client.GetAsync($"api/vehicles/{id}/image");

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return new VehicleImageDto
            {
                Data = await response.Content.ReadAsByteArrayAsync(),
                ContentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg"
            };
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    // Upload a vehicle picture to Tier 2
    public async Task UploadImageAsync(int id, byte[] data, string contentType)
    {
        using MultipartFormDataContent form = new();

        using ByteArrayContent imageContent = new(data);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        form.Add(imageContent, "file", "vehicle-image");

        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsync($"api/vehicles/{id}/image", form));
    }
}