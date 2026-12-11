using System.Net;
using System.Text;
using DriVIABlazor.Services;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class ApiErrorHelperTests
{
    // ==========================================
    // HTTP STATUS CODE MESSAGES
    // ==========================================

    [TestCase(HttpStatusCode.BadRequest,
        "Please check your entered information.")]
    [TestCase(HttpStatusCode.Unauthorized,
        "You are not logged in, or your session has expired. Please log in again.")]
    [TestCase(HttpStatusCode.Forbidden,
        "You do not have permission to perform this action.")]
    [TestCase(HttpStatusCode.NotFound,
        "The requested information could not be found.")]
    [TestCase(HttpStatusCode.Conflict,
        "This conflicts with existing data (for example the car is already booked, or the email is taken).")]
    [TestCase(HttpStatusCode.ServiceUnavailable,
        "The database server (Tier 3) is not available. Please try again later.")]
    [TestCase(HttpStatusCode.InternalServerError,
        "Something went wrong. Please try again later.")]
    public void GetErrorMessage_ReturnsCorrectMessage(
        HttpStatusCode statusCode, string expectedMessage)
    {
        // Act
        var result = ApiErrorHelper.GetErrorMessage(statusCode);

        // Assert
        Assert.That(result, Is.EqualTo(expectedMessage));
    }

    // ==========================================
    // SUCCESSFUL REQUEST
    // ==========================================

    [Test]
    public async Task SendAsync_ReturnsResponse_WhenRequestSucceeds()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "{}");

        using var client = new HttpClient(handler);

        // Act
        var response = await ApiErrorHelper.SendAsync(
            () => client.GetAsync("http://localhost/api/vehicles"));

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        response.Dispose();
    }

    // ==========================================
    // ERROR MESSAGE FROM RESPONSE BODY
    // ==========================================

    [Test]
    public void SendAsync_UsesErrorMessageFromResponseBody()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest,
            """{"message":"Invalid vehicle information."}""");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Invalid vehicle information."));
    }

    [Test]
    public void SendAsync_UsesDefaultMessage_WhenResponseBodyIsEmpty()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }

    [Test]
    public void SendAsync_UsesDefaultMessage_WhenResponseBodyIsInvalidJson()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "invalid json");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }

    [Test]
    public void SendAsync_UsesDefaultMessage_WhenErrorMessageIsEmpty()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest,
            """{"message":"   "}""");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }

    // ==========================================
    // UNAUTHORIZED REQUEST
    // ==========================================

    [Test]
    public void SendAsync_UsesCustomMessage_WhenUnauthorizedMessageIsProvided()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.Unauthorized, "");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/login"),
                "Wrong email or password."));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Wrong email or password."));
    }

    [Test]
    public void SendAsync_UsesDefaultUnauthorizedMessage_WhenNoCustomMessageIsProvided()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.Unauthorized, "");

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/login")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("You are not logged in, or your session has expired. Please log in again."));
    }

    // ==========================================
    // CONNECTION FAILURE
    // ==========================================

    [Test]
    public void SendAsync_ThrowsHelpfulException_WhenConnectionFails()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new HttpRequestException());

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("Unable to connect to the server. Is Tier 2 running?"));
    }

    // ==========================================
    // REQUEST TIMEOUT
    // ==========================================

    [Test]
    public void SendAsync_ThrowsHelpfulException_WhenRequestTimesOut()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new TaskCanceledException());

        using var client = new HttpClient(handler);

        // Act
        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        // Assert
        Assert.That(exception!.Message,
            Is.EqualTo("The request timed out. Please try again."));
    }
    
    [Test]
    public async Task SendAsync_WhenErrorMessageIsWhitespace_UsesDefaultErrorMessage()
    {
        var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"message":"   "}""",
                Encoding.UTF8,
                "application/json")
        };

        var exception = Assert.ThrowsAsync<Exception>(async () =>
            await ApiErrorHelper.SendAsync(
                () => Task.FromResult(response)));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }
    [Test]
    public async Task SendAsync_WhenErrorMessageIsPresent_UsesServerErrorMessage()
    {
        var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"message":"Vehicle registration already exists."}""",
                Encoding.UTF8,
                "application/json")
        };

        var exception = Assert.ThrowsAsync<Exception>(async () =>
            await ApiErrorHelper.SendAsync(
                () => Task.FromResult(response)));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Vehicle registration already exists."));
    }
    
    [Test]
    public void SendAsync_UsesDefaultMessage_WhenErrorDtoIsNull()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest,
            "null");

        using var client = new HttpClient(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await ApiErrorHelper.SendAsync(
                () => client.GetAsync("http://localhost/api/vehicles")));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }
}