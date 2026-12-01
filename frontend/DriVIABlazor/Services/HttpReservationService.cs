using System.Net.Http.Json;
using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

public class HttpReservationService : IReservationService
{
    private readonly HttpClient client;

    public HttpReservationService(HttpClient client)
    {
        this.client = client;
    }

    //Customer 

    public async Task<ReservationDto> CreateAsync(CreateReservationDto dto)
    {
        dto.PickupDate = WithoutTimeZone(dto.PickupDate);
        dto.ReturnDate = WithoutTimeZone(dto.ReturnDate);

        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsJsonAsync("api/customer/reservations", dto));
        return (await response.Content.ReadFromJsonAsync<ReservationDto>())!;
    }

    public async Task<List<ReservationDto>> GetForCustomerAsync(int customerId)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync($"api/customer/reservations?customerId={customerId}"));
        return await response.Content.ReadFromJsonAsync<List<ReservationDto>>() ?? new();
    }

    public async Task<ReservationDto> UpdateAsync(int id, UpdateReservationDto dto)
    {
        dto.PickupDate = WithoutTimeZone(dto.PickupDate);
        dto.ReturnDate = WithoutTimeZone(dto.ReturnDate);

        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PutAsJsonAsync($"api/customer/reservations/{id}", dto));
        return (await response.Content.ReadFromJsonAsync<ReservationDto>())!;
    }

    public Task<ReservationDto> CancelAsync(int id)
    {
        return PutAsync($"api/customer/reservations/{id}/cancel");
    }

    //Employee 

    public async Task<List<ReservationDto>> GetAllAsync()
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync("api/employee/reservations"));
        return await response.Content.ReadFromJsonAsync<List<ReservationDto>>() ?? new();
    }

    public Task<ReservationDto> ApproveAsync(int id)
    {
        return PutAsync($"api/employee/reservations/{id}/approve");
    }

    public Task<ReservationDto> PickupAsync(int id)
    {
        return PutAsync($"api/employee/reservations/{id}/pickup");
    }

    public Task<ReservationDto> ReturnAsync(int id)
    {
        return PutAsync($"api/employee/reservations/{id}/return");
    }
    
    private async Task<ReservationDto> PutAsync(string url)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PutAsync(url, null));
        return (await response.Content.ReadFromJsonAsync<ReservationDto>())!;
    }
    
    private static DateTime WithoutTimeZone(DateTime value)
    {
        return DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
    }
}