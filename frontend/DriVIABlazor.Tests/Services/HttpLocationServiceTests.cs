using System.Net;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class HttpLocationServiceTests
{
    private static HttpLocationService CreateService(
        FakeHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        return new HttpLocationService(client);
    }

    private const string LocationJson = """
    {
        "id": 1,
        "name": "Horsens",
        "address": "Banegårdsgade 1"
    }
    """;

    // ==========================================
    // GET ALL LOCATIONS
    // ==========================================

    [Test]
    public async Task GetAllAsync_ReturnsEmptyList_WhenApiReturnsEmptyArray()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAllAsync_ReturnsEmptyList_WhenApiReturnsNull()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "null");

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAllAsync_ReturnsOneLocation_WhenApiReturnsOneLocation()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, $"[{LocationJson}]");

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Name, Is.EqualTo("Horsens"));
        Assert.That(result[0].Address,
            Is.EqualTo("Banegårdsgade 1"));
    }

    [Test]
    public async Task GetAllAsync_ReturnsMultipleLocations_WhenApiReturnsManyLocations()
    {
        var json = """
        [
            {
                "id": 1,
                "name": "Horsens",
                "address": "Banegårdsgade 1"
            },
            {
                "id": 2,
                "name": "Aarhus",
                "address": "Rådhuspladsen 2"
            }
        ]
        """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Name, Is.EqualTo("Horsens"));
        Assert.That(result[1].Name, Is.EqualTo("Aarhus"));
    }

    [Test]
    public async Task GetAllAsync_SendsGetRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        await service.GetAllAsync();

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath, Is.EqualTo("/api/locations"));
    }

    [Test]
    public void GetAllAsync_ThrowsException_WhenApiReturnsServerError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.InternalServerError, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.GetAllAsync());

        Assert.That(exception!.Message,
            Is.EqualTo("Something went wrong. Please try again later."));
    }

    // ==========================================
    // GET LOCATION BY ID
    // ==========================================

    [Test]
    public async Task GetByIdAsync_ReturnsLocation_WhenIdExists()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        var result = await service.GetByIdAsync(1);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.Name, Is.EqualTo("Horsens"));
        Assert.That(result.Address,
            Is.EqualTo("Banegårdsgade 1"));
    }

    [Test]
    public async Task GetByIdAsync_SendsCorrectLocationId()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        await service.GetByIdAsync(15);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath, Is.EqualTo("/api/locations/15"));
    }

    [Test]
    public void GetByIdAsync_ThrowsException_WhenLocationDoesNotExist()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.GetByIdAsync(999));

        Assert.That(exception!.Message,
            Is.EqualTo("The requested information could not be found."));
    }

    // ==========================================
    // ADD LOCATION
    // ==========================================

    [Test]
    public async Task AddAsync_ReturnsLocation_WhenCreationSucceeds()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Horsens",
            Address = "Banegårdsgade 1"
        };

        var result = await service.AddAsync(dto);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.Name, Is.EqualTo("Horsens"));
        Assert.That(result.Address,
            Is.EqualTo("Banegårdsgade 1"));
    }

    [Test]
    public async Task AddAsync_SendsPostRequestWithLocationData()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Horsens",
            Address = "Banegårdsgade 1"
        };

        await service.AddAsync(dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath, Is.EqualTo("/api/locations"));
        Assert.That(handler.LastBody, Does.Contain("Horsens"));
        
        var requestBody = System.Text.Json.JsonDocument.Parse(handler.LastBody!);

        Assert.That(
            requestBody.RootElement.GetProperty("address").GetString(),
            Is.EqualTo("Banegårdsgade 1"));
    }

    [Test]
    public void AddAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "");

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Horsens",
            Address = "Banegårdsgade 1"
        };

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.AddAsync(dto));

        Assert.That(exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }

    // ==========================================
    // UPDATE LOCATION
    // ==========================================

    [Test]
    public async Task UpdateAsync_ReturnsUpdatedLocation_WhenUpdateSucceeds()
    {
        var json = """
        {
            "id": 1,
            "name": "Updated Horsens",
            "address": "New Street 10"
        }
        """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Updated Horsens",
            Address = "New Street 10"
        };

        var result = await service.UpdateAsync(1, dto);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.Name, Is.EqualTo("Updated Horsens"));
        Assert.That(result.Address, Is.EqualTo("New Street 10"));
    }

    [Test]
    public async Task UpdateAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Updated Horsens",
            Address = "New Street 10"
        };

        await service.UpdateAsync(5, dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath, Is.EqualTo("/api/locations/5"));
    }

    [Test]
    public async Task UpdateAsync_SendsCorrectLocationData()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, LocationJson);

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Updated Horsens",
            Address = "New Street 10"
        };

        await service.UpdateAsync(1, dto);

        Assert.That(handler.LastBody,
            Does.Contain("Updated Horsens"));

        Assert.That(handler.LastBody,
            Does.Contain("New Street 10"));
    }

    [Test]
    public void UpdateAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        var dto = new LocationRequestDto
        {
            Name = "Updated Horsens",
            Address = "New Street 10"
        };

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.UpdateAsync(999, dto));

        Assert.That(exception!.Message,
            Is.EqualTo("The requested information could not be found."));
    }

    // ==========================================
    // REMOVE LOCATION
    // ==========================================

    [Test]
    public async Task RemoveAsync_SendsDeleteRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NoContent, "");

        var service = CreateService(handler);

        await service.RemoveAsync(10);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Delete));
        Assert.That(handler.LastPath, Is.EqualTo("/api/locations/10"));
    }

    [Test]
    public void RemoveAsync_ThrowsException_WhenLocationIsInUse()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.Conflict, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.RemoveAsync(1));

        Assert.That(exception!.Message,
            Does.Contain("conflicts with existing data"));
    }
}