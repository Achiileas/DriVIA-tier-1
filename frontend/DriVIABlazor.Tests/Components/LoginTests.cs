using System.Net;
using System.Text;
using Bunit;
using DriVIABlazor.Auth;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

public class LoginTests
{
    private Bunit.BunitContext _context = null!;
    private LoginHttpHandler _handler = null!;
    private HttpClient _httpClient = null!;
    private SimpleAuthProvider _authProvider = null!;
    private IRenderedComponent<Login> _cut = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new Bunit.BunitContext();
        
        _context.JSInterop
            .SetupVoid("sessionStorage.setItem", _ => true)
            .SetVoidResult();
        
        _handler = new LoginHttpHandler();
        _httpClient = new HttpClient(_handler)
        {
            BaseAddress = new Uri("https://localhost/")
        };

        _authProvider = new SimpleAuthProvider(_httpClient, _context.JSInterop.JSRuntime);

        _context.Services.AddSingleton(_httpClient);
        _context.Services.AddSingleton(_authProvider);
        _context.Services.AddSingleton<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(
            _authProvider);

        _cut = _context.Render<Login>();
    }

    [TearDown]
    public void TearDown()
    {
        _cut?.Dispose();
        _context?.Dispose();
        _httpClient?.Dispose();
        _handler?.Dispose();
    }

    private void EnterCredentials(string email = "customer@example.com", string password = "secret123")
    {
        _cut.Find("#email").Change(email);
        _cut.Find("#password").Change(password);
    }

    private static string CreateUserJson(string role)
    {
        UserDto user = new()
        {
            UserId = 7,
            Name = "Alex Johnson",
            Email = "alex@example.com",
            Role = role,
            Token = "test-token"
        };

        return System.Text.Json.JsonSerializer.Serialize(user);
    }

    [Test]
    public void LoginPage_RendersFormAndMainElements()
    {
        Assert.That(_cut.Markup, Does.Contain("Welcome back!"));
        Assert.That(_cut.Find("#email"), Is.Not.Null);
        Assert.That(_cut.Find("#password"), Is.Not.Null);
        Assert.That(_cut.Find(".login-submit").TextContent, Does.Contain("Sign in"));
        Assert.That(_cut.Markup, Does.Contain("Create an account"));
    }

    [Test]
    public async Task Submit_WithEmptyCredentials_DoesNotSendLoginRequest()
    {
        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_handler.RequestCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithValidEmployeeCredentials_AuthenticatesAndNavigatesToEmployeeVehicles()
    {
        _handler.Response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(CreateUserJson("EMPLOYEE"), Encoding.UTF8, "application/json")
        };
        EnterCredentials();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_handler.RequestCount, Is.EqualTo(1));
        Assert.That(_handler.LastRequestUri, Does.EndWith("api/auth/login"));
        Assert.That(_cut.Markup, Does.Contain("Login successful!"));
        Assert.That(_context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri,
            Does.EndWith("/employee/vehicles"));
        Assert.That(_httpClient.DefaultRequestHeaders.Authorization?.Scheme, Is.EqualTo("Bearer"));
        Assert.That(_httpClient.DefaultRequestHeaders.Authorization?.Parameter, Is.EqualTo("test-token"));
    }

    [Test]
    public async Task Submit_WithValidCustomerCredentials_AuthenticatesAndNavigatesToMyReservations()
    {
        _handler.Response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(CreateUserJson("CUSTOMER"), Encoding.UTF8, "application/json")
        };
        EnterCredentials();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_handler.RequestCount, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Login successful!"));
        Assert.That(_context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri,
            Does.EndWith("/my-reservations"));
    }

    [Test]
    public async Task Submit_WhenServerRejectsCredentials_ShowsErrorMessage()
    {
        _handler.Response = new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("Unauthorized")
        };
        EnterCredentials();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_handler.RequestCount, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Wrong email or password."));
        Assert.That(_cut.Markup, Does.Not.Contain("Login successful!"));
    }

    [Test]
    public void PasswordToggle_ClickingShow_RevealsPassword()
    {
        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("password"));

        _cut.Find(".password-toggle").Click();

        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("text"));
        Assert.That(_cut.Find(".password-toggle").TextContent, Does.Contain("Hide"));
    }

    [Test]
    public void PasswordToggle_ClickingHide_HidesPasswordAgain()
    {
        _cut.Find(".password-toggle").Click();
        _cut.Find(".password-toggle").Click();

        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("password"));
        Assert.That(_cut.Find(".password-toggle").TextContent, Does.Contain("Show"));
    }

    [Test]
    public async Task Submit_WhenHttpRequestFails_ShowsErrorAndDoesNotNavigate()
    {
        _handler.ExceptionToThrow = new HttpRequestException("Unable to reach the server.");
        EnterCredentials();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Unable to connect to the server. Is Tier 2 running?"));
        Assert.That(
            _context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri,
            Is.EqualTo("http://localhost/"));
    }

    private sealed class LoginHttpHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public string? LastRequestUri { get; private set; }
        public HttpResponseMessage Response { get; set; } =
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(CreateUserJson("CUSTOMER"), Encoding.UTF8, "application/json")
            };
        public Exception? ExceptionToThrow { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            LastRequestUri = request.RequestUri?.ToString();

            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            return Task.FromResult(Response);
        }
    }
}
