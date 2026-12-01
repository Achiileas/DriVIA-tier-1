using System.Net.Http.Json;
using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

public class HttpUserService : IUserService
{
    private readonly HttpClient client;

    public HttpUserService(HttpClient client)
    {
        this.client = client;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequest request)
    {
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsJsonAsync("api/auth/register", request));
        return (await response.Content.ReadFromJsonAsync<UserDto>())!;
    }
}