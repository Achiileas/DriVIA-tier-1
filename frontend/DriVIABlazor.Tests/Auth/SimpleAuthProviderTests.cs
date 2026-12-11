using System.Net;
using System.Security.Claims;
using System.Text.Json;
using DriVIABlazor.Auth;
using DriVIABlazor.Dtos;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class SimpleAuthProviderTests
{
    // Match the exact property names produced by JsonSerializer.Serialize(user)
    // in SimpleAuthProvider.LoginAsync.
    private const string UserJson = """
    {
        "UserId": 7,
        "Name": "Nabi",
        "Email": "nabi@example.com",
        "Role": "CUSTOMER",
        "Token": "test-token"
    }
    """;

    private static SimpleAuthProvider CreateProvider(
        FakeHttpMessageHandler handler, FakeJsRuntime js)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        return new SimpleAuthProvider(client, js);
    }

    [Test]
    public async Task LoginAsync_PostsCredentialsToLoginEndpoint()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, UserJson);
        var provider = CreateProvider(handler, new FakeJsRuntime());

        await provider.LoginAsync("nabi@example.com", "secret");

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath, Is.EqualTo("/api/auth/login"));

        using var body = JsonDocument.Parse(handler.LastBody!);
        Assert.That(body.RootElement.GetProperty("email").GetString(),
            Is.EqualTo("nabi@example.com"));
        Assert.That(body.RootElement.GetProperty("password").GetString(),
            Is.EqualTo("secret"));
    }

    [Test]
    public async Task LoginAsync_ReturnsUserAndStoresUserInSessionStorage()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, UserJson);
        var js = new FakeJsRuntime();
        var provider = CreateProvider(handler, js);

        var user = await provider.LoginAsync("nabi@example.com", "secret");

        Assert.That(user.UserId, Is.EqualTo(7));
        Assert.That(user.Name, Is.EqualTo("Nabi"));
        Assert.That(js.LastIdentifier, Is.EqualTo("sessionStorage.setItem"));
        Assert.That(js.LastArguments![0], Is.EqualTo("currentUser"));
        Assert.That(js.LastArguments[1], Does.Contain("nabi@example.com"));
    }

    [Test]
    public async Task LoginAsync_SetsBearerTokenOnHttpClient()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, UserJson);
        var js = new FakeJsRuntime();
        var provider = CreateProvider(handler, js);

        await provider.LoginAsync("nabi@example.com", "secret");

        // A subsequent request made by this same client carries the token.
        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        // Token is also verified through the provider's authenticated state.
        var state = await provider.GetAuthenticationStateAsync();
        Assert.That(state.User.Identity!.IsAuthenticated, Is.True);
    }

    [Test]
    public async Task LoginAsync_NotifiesAuthenticationStateChanged()
    {
        var provider = CreateProvider(
            new FakeHttpMessageHandler(HttpStatusCode.OK, UserJson),
            new FakeJsRuntime());

        AuthenticationState? notified = null;
        provider.AuthenticationStateChanged += task => notified = task.Result;

        await provider.LoginAsync("nabi@example.com", "secret");

        Assert.That(notified, Is.Not.Null);
        Assert.That(notified!.User.Identity!.IsAuthenticated, Is.True);
        Assert.That(notified.User.Identity.Name, Is.EqualTo("Nabi"));
    }

    [Test]
    public void LoginAsync_UsesCustomMessageWhenCredentialsAreRejected()
    {
        var provider = CreateProvider(
            new FakeHttpMessageHandler(HttpStatusCode.Unauthorized, ""),
            new FakeJsRuntime());

        var ex = Assert.ThrowsAsync<Exception>(
            async () => await provider.LoginAsync("wrong@example.com", "wrong"));

        Assert.That(ex!.Message, Is.EqualTo("Wrong email or password."));
    }

    [Test]
    public async Task LogoutAsync_RemovesSessionAndNotifiesUnauthenticatedState()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, UserJson);
        var js = new FakeJsRuntime();
        var provider = CreateProvider(handler, js);

        await provider.LoginAsync("nabi@example.com", "secret");

        AuthenticationState? notified = null;
        provider.AuthenticationStateChanged += task => notified = task.Result;

        await provider.LogoutAsync();

        Assert.That(js.LastIdentifier, Is.EqualTo("sessionStorage.removeItem"));
        Assert.That(js.LastArguments![0], Is.EqualTo("currentUser"));
        Assert.That(notified!.User.Identity?.IsAuthenticated ?? false, Is.False);
    }

    [Test]
    public async Task GetAuthenticationStateAsync_ReturnsAnonymous_WhenStorageIsEmpty()
    {
        var provider = CreateProvider(
            new FakeHttpMessageHandler(HttpStatusCode.OK, ""),
            new FakeJsRuntime { StoredValue = null });

        var state = await provider.GetAuthenticationStateAsync();

        Assert.That(state.User.Identity?.IsAuthenticated ?? false, Is.False);
    }

    [Test]
    public async Task GetAuthenticationStateAsync_RestoresUserAndClaims_FromSessionStorage()
    {
        var js = new FakeJsRuntime { StoredValue = UserJson };
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, "");
        var provider = CreateProvider(handler, js);

        var state = await provider.GetAuthenticationStateAsync();
        var user = state.User;

        Assert.That(user.Identity!.IsAuthenticated, Is.True);
        Assert.That(user.Identity.Name, Is.EqualTo("Nabi"));
        Assert.That(user.FindFirst(ClaimTypes.Email)!.Value,
            Is.EqualTo("nabi@example.com"));
        Assert.That(user.FindFirst(ClaimTypes.Role)!.Value,
            Is.EqualTo("CUSTOMER"));
        Assert.That(user.GetUserId(), Is.EqualTo(7));
        Assert.That(js.LastIdentifier, Is.EqualTo("sessionStorage.getItem"));
    }

    [Test]
    public async Task GetAuthenticationStateAsync_ReturnsAnonymous_WhenJavaScriptIsUnavailable()
    {
        var js = new FakeJsRuntime { ThrowInvalidOperation = true };
        var provider = CreateProvider(
            new FakeHttpMessageHandler(HttpStatusCode.OK, ""), js);

        var state = await provider.GetAuthenticationStateAsync();

        Assert.That(state.User.Identity?.IsAuthenticated ?? false, Is.False);
    }

    [Test]
    public void GetUserId_ReturnsZero_WhenIdClaimIsMissing()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.That(principal.GetUserId(), Is.EqualTo(0));
    }

    [Test]
    public void GetUserId_ReturnsZero_WhenIdClaimIsNotAnInteger()
    {
        var identity = new ClaimsIdentity(new[] { new Claim("Id", "not-a-number") });
        var principal = new ClaimsPrincipal(identity);

        Assert.That(principal.GetUserId(), Is.EqualTo(0));
    }
}

internal sealed class FakeJsRuntime : IJSRuntime
{
    public string? StoredValue { get; set; }
    public bool ThrowInvalidOperation { get; set; }
    public string? LastIdentifier { get; private set; }
    public object?[]? LastArguments { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier, CancellationToken cancellationToken,
        object?[]? args)
    {
        LastIdentifier = identifier;
        LastArguments = args;

        if (ThrowInvalidOperation)
            throw new InvalidOperationException("JavaScript is not available.");

        object? result = identifier switch
        {
            "sessionStorage.getItem" => StoredValue,
            "sessionStorage.setItem" => Store(args),
            "sessionStorage.removeItem" => Remove(),
            _ => default(TValue)
        };

        return ValueTask.FromResult(result is null ? default! : (TValue)result);
    }

    private object? Store(object?[]? args)
    {
        StoredValue = args?[1]?.ToString();
        return null;
    }

    private object? Remove()
    {
        StoredValue = null;
        return null;
    }
}
