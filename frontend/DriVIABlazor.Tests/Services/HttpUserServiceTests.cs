using System.Net;
using System.Text.Json;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class HttpUserServiceTests
{
    private static HttpUserService CreateService(
        FakeHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        return new HttpUserService(client);
    }

    private const string UserJson = """
    {
        "userId": 1,
        "name": "Nabi",
        "email": "nabi@example.com",
        "role": "CUSTOMER",
        "token": "sample-jwt-token"
    }
    """;

    // ==========================================
    // REGISTER USER
    // ==========================================

    [Test]
    public async Task RegisterAsync_ReturnsUser_WhenRegistrationSucceeds()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, UserJson);

        var service = CreateService(handler);

        var request = new RegisterRequest
        {
            Name = "Nabi",
            Email = "nabi@example.com",
            Password = "Password123",
            PhoneNumber = "12345678"
        };

        // Act
        var result = await service.RegisterAsync(request);

        // Assert
        Assert.That(result.UserId, Is.EqualTo(1));
        Assert.That(result.Name, Is.EqualTo("Nabi"));
        Assert.That(result.Email, Is.EqualTo("nabi@example.com"));
        Assert.That(result.Role, Is.EqualTo("CUSTOMER"));
        Assert.That(result.Token, Is.EqualTo("sample-jwt-token"));
    }

    [Test]
    public async Task RegisterAsync_SendsPostRequestToCorrectEndpoint()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, UserJson);

        var service = CreateService(handler);

        var request = new RegisterRequest
        {
            Name = "Nabi",
            Email = "nabi@example.com",
            Password = "Password123",
            PhoneNumber = "12345678"
        };

        // Act
        await service.RegisterAsync(request);

        // Assert
        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath, Is.EqualTo("/api/auth/register"));
    }

    [Test]
    public async Task RegisterAsync_SendsCorrectRegistrationData()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, UserJson);

        var service = CreateService(handler);

        var request = new RegisterRequest
        {
            Name = "Nabi",
            Email = "nabi@example.com",
            Password = "Password123",
            PhoneNumber = "12345678"
        };

        // Act
        await service.RegisterAsync(request);

        // Assert
        using var document = JsonDocument.Parse(handler.LastBody!);

        var body = document.RootElement;

        Assert.That(body.GetProperty("name").GetString(),
            Is.EqualTo("Nabi"));

        Assert.That(body.GetProperty("email").GetString(),
            Is.EqualTo("nabi@example.com"));

        Assert.That(body.GetProperty("password").GetString(),
            Is.EqualTo("Password123"));

        Assert.That(body.GetProperty("phoneNumber").GetString(),
            Is.EqualTo("12345678"));
    }

    [Test]
    public void RegisterAsync_ThrowsException_WhenApiReturnsConflict()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.Conflict, "");

        var service = CreateService(handler);

        var request = new RegisterRequest
        {
            Name = "Nabi",
            Email = "nabi@example.com",
            Password = "Password123",
            PhoneNumber = "12345678"
        };

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.RegisterAsync(request));

        // Assert
        Assert.That(exception!.Message,
            Does.Contain("conflicts with existing data"));
    }

    [Test]
    public void RegisterAsync_ThrowsHelpfulException_WhenServerIsUnavailable()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new HttpRequestException());

        var service = CreateService(handler);

        var request = new RegisterRequest
        {
            Name = "Nabi",
            Email = "nabi@example.com",
            Password = "Password123",
            PhoneNumber = "12345678"
        };

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.RegisterAsync(request));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Unable to connect to the server. Is Tier 2 running?"));
    }
}