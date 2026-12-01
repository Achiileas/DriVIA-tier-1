using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace DriVIABlazor.Auth;

// here is short overview for on how it works

// 1. Login sends email + password to Tier 2 (/api/auth/login)
// 2. The returned user is saved in the browser's sessionStorage, so a page refresh keeps you logged in
// 3. The user is turned into claims (Name, Role, Id), which AuthorizeView and the pages use
public class SimpleAuthProvider : AuthenticationStateProvider
{
    private const string StorageKey = "currentUser";

    private readonly HttpClient client;
    private readonly IJSRuntime jsRuntime;

    public SimpleAuthProvider(HttpClient client, IJSRuntime jsRuntime)
    {
        this.client = client;
        this.jsRuntime = jsRuntime;
    }

    public async Task<UserDto> LoginAsync(string email, string password)
    {
        LoginRequest request = new() { Email = email, Password = password };
        
        using HttpResponseMessage response = await ApiErrorHelper.SendAsync(
            () => client.PostAsJsonAsync("api/auth/login", request),
            "Wrong email or password.");

        UserDto user = (await response.Content.ReadFromJsonAsync<UserDto>())!;
        SetToken(user.Token);

        string userAsJson = JsonSerializer.Serialize(user);
        await jsRuntime.InvokeVoidAsync("sessionStorage.setItem", StorageKey, userAsJson);

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(CreatePrincipal(user))));
        return user;
    }

    public async Task LogoutAsync()
    {
        SetToken(null);
        await jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(new ClaimsPrincipal())));
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        string? userAsJson;

        try
        {
            userAsJson = await jsRuntime.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
        }
        catch (InvalidOperationException)
        {
            // JavaScript is not available yet, so nobody is logged in
            return new AuthenticationState(new ClaimsPrincipal());
        }

        if (string.IsNullOrEmpty(userAsJson))
        {
            return new AuthenticationState(new ClaimsPrincipal());
        }

        UserDto user = JsonSerializer.Deserialize<UserDto>(userAsJson)!;
        SetToken(user.Token);
        return new AuthenticationState(CreatePrincipal(user));
    }

    private static ClaimsPrincipal CreatePrincipal(UserDto user)
    {
        List<Claim> claims = new()
        {
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Id", user.UserId.ToString())
        };

        ClaimsIdentity identity = new(claims, "apiauth");
        return new ClaimsPrincipal(identity);
    }
    
    // Tier 2 checks this header on protected endpoints: "Authorization: Bearer <token>"
    private void SetToken(string? token)
    {
        client.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }
}

public static class ClaimsPrincipalExtensions
{
    //The id of the logged-in user, from the "Id" claim
    //0 if nobody is logged in.
    public static int GetUserId(this ClaimsPrincipal user)
    {
        string? id = user.FindFirst("Id")?.Value;
        return int.TryParse(id, out int userId) ? userId : 0;
    }
}
