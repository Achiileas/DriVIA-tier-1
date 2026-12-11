using System.Net;
using System.Text;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class HttpVehicleServiceTests
{
    private static HttpVehicleService CreateService(
        FakeHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        return new HttpVehicleService(client);
    }

    private const string VehicleJson = """
    {
        "id": 1,
        "registrationNo": "AB12345",
        "model": "Toyota Corolla",
        "productionDate": "2022-01-01",
        "horsepower": 120,
        "category": "Sedan",
        "gearbox": "Automatic",
        "pricePerDay": 500,
        "status": "AVAILABLE",
        "locationId": 1,
        "locationName": "Horsens"
    }
    """;

    // ==========================================
    // GET ALL VEHICLES
    // ==========================================

    [Test]
    public async Task GetAllAsync_ReturnsEmptyList_WhenApiReturnsEmptyArray()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, "[]");
        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAllAsync_ReturnsEmptyList_WhenApiReturnsNull()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, "null");
        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAllAsync_ReturnsOneVehicle_WhenApiReturnsOneVehicle()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, $"[{VehicleJson}]");

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Model, Is.EqualTo("Toyota Corolla"));
        Assert.That(result[0].RegistrationNo, Is.EqualTo("AB12345"));
    }

    [Test]
    public async Task GetAllAsync_ReturnsMultipleVehicles_WhenApiReturnsManyVehicles()
    {
        var json = """
        [
            {"id": 1, "model": "Toyota Corolla"},
            {"id": 2, "model": "Volkswagen Golf"}
        ]
        """;

        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, json);
        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Model, Is.EqualTo("Toyota Corolla"));
        Assert.That(result[1].Model, Is.EqualTo("Volkswagen Golf"));
    }

    [Test]
    public async Task GetAllAsync_SendsGetRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, "[]");
        var service = CreateService(handler);

        await service.GetAllAsync();

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles"));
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

    [Test]
    public void GetAllAsync_ThrowsJsonException_WhenApiReturnsInvalidJson()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "invalid json");

        var service = CreateService(handler);

        Assert.ThrowsAsync<System.Text.Json.JsonException>(
            async () => await service.GetAllAsync());
    }

    [Test]
    public void GetAllAsync_ThrowsHelpfulException_WhenServerIsUnavailable()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new HttpRequestException());

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.GetAllAsync());

        Assert.That(exception!.Message,
            Is.EqualTo("Unable to connect to the server. Is Tier 2 running?"));
    }

    // ==========================================
    // GET VEHICLE BY ID
    // ==========================================

    [Test]
    public async Task GetByIdAsync_ReturnsVehicle_WhenIdExists()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        var result = await service.GetByIdAsync(1);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.Model, Is.EqualTo("Toyota Corolla"));
    }

    [Test]
    public async Task GetByIdAsync_SendsCorrectVehicleId()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        await service.GetByIdAsync(15);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles/15"));
    }

    [Test]
    public void GetByIdAsync_ThrowsException_WhenVehicleDoesNotExist()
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
    // GET AVAILABLE VEHICLES
    // ==========================================

    [Test]
    public async Task GetAvailableAsync_ReturnsVehicles_WhenVehiclesAreAvailable()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, $"[{VehicleJson}]");

        var service = CreateService(handler);

        var result = await service.GetAvailableAsync(
            1,
            new DateTime(2026, 12, 15, 10, 0, 0),
            new DateTime(2026, 12, 20, 10, 0, 0));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Model, Is.EqualTo("Toyota Corolla"));
    }

    [Test]
    public async Task GetAvailableAsync_ReturnsEmptyList_WhenNoVehiclesAreAvailable()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        var result = await service.GetAvailableAsync(
            1,
            new DateTime(2026, 12, 15, 10, 0, 0),
            new DateTime(2026, 12, 20, 10, 0, 0));

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAvailableAsync_SendsCorrectQueryParameters()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        await service.GetAvailableAsync(
            3,
            new DateTime(2026, 12, 15, 10, 30, 0),
            new DateTime(2026, 12, 20, 14, 45, 0));

        Assert.That(handler.LastPath,
            Is.EqualTo("/api/vehicles/available?locationId=3" +
                       "&pickupDate=2026-12-15T10:30" +
                       "&returnDate=2026-12-20T14:45"));
    }

    // ==========================================
    // ADD VEHICLE
    // ==========================================

    [Test]
    public async Task AddAsync_ReturnsCreatedVehicle_WhenApiSucceeds()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        var dto = new CreateVehicleDto
        {
            RegistrationNo = "AB12345",
            Model = "Toyota Corolla",
            ProductionDate = new DateOnly(2022, 1, 1),
            Horsepower = 120,
            Category = "Sedan",
            Gearbox = "Automatic",
            PricePerDay = 500,
            LocationId = 1
        };

        var result = await service.AddAsync(dto);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.Model, Is.EqualTo("Toyota Corolla"));
    }

    [Test]
    public async Task AddAsync_SendsPostRequestWithVehicleData()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        var dto = new CreateVehicleDto
        {
            RegistrationNo = "AB12345",
            Model = "Toyota Corolla",
            ProductionDate = new DateOnly(2022, 1, 1),
            Horsepower = 120,
            Category = "Sedan",
            Gearbox = "Automatic",
            PricePerDay = 500,
            LocationId = 1
        };

        await service.AddAsync(dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles"));
        Assert.That(handler.LastBody, Does.Contain("Toyota Corolla"));
        Assert.That(handler.LastBody, Does.Contain("AB12345"));
    }

    // ==========================================
    // UPDATE VEHICLE
    // ==========================================

    [Test]
    public async Task UpdateAsync_ReturnsUpdatedVehicle_WhenApiSucceeds()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        var dto = new UpdateVehicleDto
        {
            RegistrationNo = "AB12345",
            Model = "Toyota Corolla",
            ProductionDate = new DateOnly(2022, 1, 1),
            Horsepower = 120,
            Category = "Sedan",
            Gearbox = "Automatic",
            PricePerDay = 600,
            LocationId = 1
        };

        var result = await service.UpdateAsync(1, dto);

        Assert.That(result.Id, Is.EqualTo(1));
    }

    [Test]
    public async Task UpdateAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        var dto = new UpdateVehicleDto
        {
            Model = "Toyota Corolla",
            PricePerDay = 600
        };

        await service.UpdateAsync(5, dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles/5"));
        Assert.That(handler.LastBody, Does.Contain("600"));
    }

    // ==========================================
    // UPDATE VEHICLE STATUS
    // ==========================================

    [Test]
    public async Task UpdateStatusAsync_ReturnsUpdatedVehicle_WhenApiSucceeds()
    {
        var json = """
        {
            "id": 1,
            "model": "Toyota Corolla",
            "status": "RENTED"
        }
        """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.UpdateStatusAsync(1, "RENTED");

        Assert.That(result.Status, Is.EqualTo("RENTED"));
    }

    [Test]
    public async Task UpdateStatusAsync_SendsCorrectStatus()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, VehicleJson);

        var service = CreateService(handler);

        await service.UpdateStatusAsync(7, "RENTED");

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles/7/status"));
        Assert.That(handler.LastBody, Does.Contain("RENTED"));
    }

    // ==========================================
    // REMOVE VEHICLE
    // ==========================================

    [Test]
    public async Task RemoveAsync_SendsDeleteRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NoContent, "");

        var service = CreateService(handler);

        await service.RemoveAsync(10);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Delete));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles/10"));
    }

    [Test]
    public void RemoveAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.RemoveAsync(999));

        Assert.That(exception!.Message,
            Is.EqualTo("The requested information could not be found."));
    }

    // ==========================================
    // GET VEHICLE IMAGE
    // ==========================================

    [Test]
    public async Task GetImageAsync_ReturnsImage_WhenImageExists()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "test image data", null, "image/png");

        var service = CreateService(handler);

        var result = await service.GetImageAsync(1);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.ContentType, Is.EqualTo("image/png"));
        Assert.That(
            Encoding.UTF8.GetString(result.Data),
            Is.EqualTo("test image data"));
    }

    [Test]
    public async Task GetImageAsync_ReturnsNull_WhenImageDoesNotExist()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        var result = await service.GetImageAsync(1);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetImageAsync_ReturnsNull_WhenConnectionFails()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new HttpRequestException());

        var service = CreateService(handler);

        var result = await service.GetImageAsync(1);

        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetImageAsync_ThrowsTimeout_WhenRequestTimesOut()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "",
            new TaskCanceledException());

        var service = CreateService(handler);

        Assert.ThrowsAsync<TaskCanceledException>(
            async () => await service.GetImageAsync(1));
    }

    // ==========================================
    // UPLOAD VEHICLE IMAGE
    // ==========================================

    [Test]
    public async Task UploadImageAsync_SendsPostRequestWithImage()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "");

        var service = CreateService(handler);

        byte[] imageData = Encoding.UTF8.GetBytes("test image");

        await service.UploadImageAsync(
            5, imageData, "image/png");

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath, Is.EqualTo("/api/vehicles/5/image"));

        Assert.That(handler.LastBody, Does.Contain("vehicle-image"));
        Assert.That(handler.LastBody, Does.Contain("image/png"));
        Assert.That(handler.LastBody, Does.Contain("test image"));
    }

    [Test]
    public void UploadImageAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.InternalServerError, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(
            async () => await service.UploadImageAsync(
                5, new byte[] { 1, 2, 3 }, "image/png"));

        Assert.That(exception!.Message,
            Is.EqualTo("Something went wrong. Please try again later."));
    }
    
    [Test]
    public async Task GetImageAsync_WhenContentTypeIsMissing_ReturnsDefaultImageJpeg()
    {
        var handler = new FakeHttpMessageHandler.MissingContentTypeHandler();

        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var service = new HttpVehicleService(client);

        var result = await service.GetImageAsync(1);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.ContentType, Is.EqualTo("image/jpeg"));
    }
    
    [Test]
    public async Task GetAvailableAsync_WhenResponseIsNull_ReturnsEmptyList()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            "null");

        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var service = new HttpVehicleService(client);

        var result = await service.GetAvailableAsync(
            1,
            DateTime.Now,
            DateTime.Now.AddDays(2));

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }
}


// ==========================================
// SHARED FAKE HTTP MESSAGE HANDLER
// ==========================================

public class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly HttpStatusCode statusCode;
    private readonly string responseBody;
    private readonly Exception? exception;
    private readonly string contentType;

    public HttpMethod? LastMethod { get; private set; }
    public string? LastPath { get; private set; }
    public string? LastBody { get; private set; }

    public FakeHttpMessageHandler(
        HttpStatusCode statusCode,
        string responseBody,
        Exception? exception = null,
        string contentType = "application/json")
    {
        this.statusCode = statusCode;
        this.responseBody = responseBody;
        this.exception = exception;
        this.contentType = contentType;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastMethod = request.Method;
        LastPath = request.RequestUri?.PathAndQuery;

        if (request.Content != null)
        {
            LastBody = await request.Content.ReadAsStringAsync();
        }

        if (exception != null)
        {
            throw exception;
        }

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(
                responseBody,
                Encoding.UTF8,
                contentType)
        };
    }
    
    public class MissingContentTypeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var content = new ByteArrayContent(new byte[] { 1, 2, 3 });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = content
            });
        }
    }
}