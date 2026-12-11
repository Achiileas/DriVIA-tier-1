using System.Net;
using System.Text.Json;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using NUnit.Framework;

namespace DriVIABlazor.Tests;

[TestFixture]
public class HttpReservationServiceTests
{
    private static HttpReservationService CreateService(
        FakeHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        return new HttpReservationService(client);
    }

    private const string ReservationJson = """
                                           {
                                               "id": 1,
                                               "customerId": 10,
                                               "vehicleId": 5,
                                               "vehicleModel": "Toyota Corolla",
                                               "locationId": 1,
                                               "locationName": "Horsens",
                                               "pickupDate": "2026-12-15T10:00:00",
                                               "returnDate": "2026-12-20T10:00:00",
                                               "status": "PENDING",
                                               "totalPrice": 2500
                                           }
                                           """;

    // ==========================================
    // CREATE RESERVATION
    // ==========================================

    [Test]
    public async Task CreateAsync_ReturnsReservation_WhenCreationSucceeds()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new CreateReservationDto
        {
            VehicleId = 5,
            PickupDate = new DateTime(2026, 12, 15, 10, 0, 0),
            ReturnDate = new DateTime(2026, 12, 20, 10, 0, 0)
        };

        var result = await service.CreateAsync(dto);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.VehicleId, Is.EqualTo(5));
        Assert.That(result.Status, Is.EqualTo("PENDING"));
    }

    [Test]
    public async Task CreateAsync_SendsPostRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new CreateReservationDto
        {
            VehicleId = 5,
            PickupDate = new DateTime(2026, 12, 15, 10, 0, 0),
            ReturnDate = new DateTime(2026, 12, 20, 10, 0, 0)
        };

        await service.CreateAsync(dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/customer/reservations"));
    }

    [Test]
    public async Task CreateAsync_SendsCorrectReservationData()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new CreateReservationDto
        {
            VehicleId = 5,
            PickupDate = new DateTime(2026, 12, 15, 10, 0, 0),
            ReturnDate = new DateTime(2026, 12, 20, 10, 0, 0)
        };

        await service.CreateAsync(dto);

        Assert.That(handler.LastBody, Does.Contain("\"vehicleId\":5"));
        Assert.That(handler.LastBody, Does.Contain("2026-12-15"));
        Assert.That(handler.LastBody, Does.Contain("2026-12-20"));
    }

    [Test]
    public async Task CreateAsync_RemovesTimeZoneKindFromDates()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new CreateReservationDto
        {
            VehicleId = 5,
            PickupDate = DateTime.SpecifyKind(
                new DateTime(2026, 12, 15, 10, 0, 0),
                DateTimeKind.Utc),
            ReturnDate = DateTime.SpecifyKind(
                new DateTime(2026, 12, 20, 10, 0, 0),
                DateTimeKind.Local)
        };

        await service.CreateAsync(dto);

        Assert.That(dto.PickupDate.Kind,
            Is.EqualTo(DateTimeKind.Unspecified));

        Assert.That(dto.ReturnDate.Kind,
            Is.EqualTo(DateTimeKind.Unspecified));
    }

    [Test]
    public void CreateAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "");

        var service = CreateService(handler);

        var dto = new CreateReservationDto
        {
            VehicleId = 5,
            PickupDate = DateTime.Now,
            ReturnDate = DateTime.Now.AddDays(5)
        };

        var exception =
            Assert.ThrowsAsync<Exception>(async () =>
                await service.CreateAsync(dto));

        Assert.That(exception!.Message,
            Is.EqualTo("Please check your entered information."));
    }

    // ==========================================
    // GET CUSTOMER RESERVATIONS
    // ==========================================

    [Test]
    public async Task
        GetForCustomerAsync_ReturnsReservations_WhenReservationsExist()
    {
        var json = $$"""
                     [
                         {{ReservationJson}},
                         {
                             "id": 2,
                             "customerId": 10,
                             "vehicleId": 6,
                             "vehicleModel": "Volkswagen Golf",
                             "locationId": 1,
                             "locationName": "Horsens",
                             "pickupDate": "2026-12-20T10:00:00",
                             "returnDate": "2026-12-25T10:00:00",
                             "status": "APPROVED",
                             "totalPrice": 2000
                         }
                     ]
                     """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.GetForCustomerAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Status, Is.EqualTo("PENDING"));
        Assert.That(result[1].Status, Is.EqualTo("APPROVED"));
    }

    [Test]
    public async Task
        GetForCustomerAsync_ReturnsEmptyList_WhenApiReturnsEmptyArray()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        var result = await service.GetForCustomerAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetForCustomerAsync_ReturnsEmptyList_WhenApiReturnsNull()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "null");

        var service = CreateService(handler);

        var result = await service.GetForCustomerAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetForCustomerAsync_SendsGetRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        await service.GetForCustomerAsync();

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/customer/reservations"));
    }

    [Test]
    public void GetForCustomerAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.InternalServerError, "");

        var service = CreateService(handler);

        var exception = Assert.ThrowsAsync<Exception>(async () =>
            await service.GetForCustomerAsync());

        Assert.That(exception!.Message,
            Is.EqualTo("Something went wrong. Please try again later."));
    }

    // ==========================================
    // UPDATE RESERVATION
    // ==========================================

    [Test]
    public async Task UpdateAsync_ReturnsUpdatedReservation_WhenUpdateSucceeds()
    {
        var json = """
                   {
                       "id": 1,
                       "customerId": 10,
                       "vehicleId": 6,
                       "vehicleModel": "Volkswagen Golf",
                       "locationId": 1,
                       "locationName": "Horsens",
                       "pickupDate": "2026-12-20T10:00:00",
                       "returnDate": "2026-12-25T10:00:00",
                       "status": "PENDING",
                       "totalPrice": 2000
                   }
                   """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var dto = new UpdateReservationDto
        {
            VehicleId = 6,
            PickupDate = new DateTime(2026, 12, 20, 10, 0, 0),
            ReturnDate = new DateTime(2026, 12, 25, 10, 0, 0)
        };

        var result = await service.UpdateAsync(1, dto);

        Assert.That(result.Id, Is.EqualTo(1));
        Assert.That(result.VehicleId, Is.EqualTo(6));
        Assert.That(result.VehicleModel,
            Is.EqualTo("Volkswagen Golf"));
    }

    [Test]
    public async Task UpdateAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new UpdateReservationDto
        {
            VehicleId = 6,
            PickupDate = new DateTime(2026, 12, 20),
            ReturnDate = new DateTime(2026, 12, 25)
        };

        await service.UpdateAsync(7, dto);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/customer/reservations/7"));
    }

    [Test]
    public async Task UpdateAsync_SendsCorrectReservationData()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new UpdateReservationDto
        {
            VehicleId = 8,
            PickupDate = new DateTime(2026, 12, 20),
            ReturnDate = new DateTime(2026, 12, 25)
        };

        await service.UpdateAsync(3, dto);

        Assert.That(handler.LastBody,
            Does.Contain("\"vehicleId\":8"));
    }

    [Test]
    public async Task UpdateAsync_RemovesTimeZoneKindFromDates()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        var dto = new UpdateReservationDto
        {
            VehicleId = 5,
            PickupDate = DateTime.SpecifyKind(
                new DateTime(2026, 12, 15),
                DateTimeKind.Utc),
            ReturnDate = DateTime.SpecifyKind(
                new DateTime(2026, 12, 20),
                DateTimeKind.Local)
        };

        await service.UpdateAsync(1, dto);

        Assert.That(dto.PickupDate.Kind,
            Is.EqualTo(DateTimeKind.Unspecified));

        Assert.That(dto.ReturnDate.Kind,
            Is.EqualTo(DateTimeKind.Unspecified));
    }

    [Test]
    public void UpdateAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        var dto = new UpdateReservationDto
        {
            VehicleId = 5,
            PickupDate = DateTime.Now,
            ReturnDate = DateTime.Now.AddDays(5)
        };

        var exception = Assert.ThrowsAsync<Exception>(async () =>
            await service.UpdateAsync(999, dto));

        Assert.That(exception!.Message,
            Is.EqualTo("The requested information could not be found."));
    }

    // ==========================================
    // CANCEL RESERVATION
    // ==========================================

    [Test]
    public async Task CancelAsync_ReturnsReservation_WhenCancellationSucceeds()
    {
        var json = """
                   {
                       "id": 1,
                       "customerId": 10,
                       "vehicleId": 5,
                       "vehicleModel": "Toyota Corolla",
                       "locationId": 1,
                       "locationName": "Horsens",
                       "pickupDate": "2026-12-15T10:00:00",
                       "returnDate": "2026-12-20T10:00:00",
                       "status": "CANCELLED",
                       "totalPrice": 2500
                   }
                   """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.CancelAsync(1);

        Assert.That(result.Status, Is.EqualTo("CANCELLED"));
    }

    [Test]
    public async Task CancelAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        await service.CancelAsync(5);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/customer/reservations/5/cancel"));
    }

    [Test]
    public void CancelAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.Conflict, "");

        var service = CreateService(handler);

        var exception =
            Assert.ThrowsAsync<Exception>(async () =>
                await service.CancelAsync(1));

        Assert.That(exception!.Message,
            Does.Contain("conflicts with existing data"));
    }

    // ==========================================
    // GET ALL EMPLOYEE RESERVATIONS
    // ==========================================

    [Test]
    public async Task GetAllAsync_ReturnsReservations_WhenReservationsExist()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, $"[{ReservationJson}]");

        var service = CreateService(handler);

        var result = await service.GetAllAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(1));
    }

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
    public async Task GetAllAsync_SendsGetRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, "[]");

        var service = CreateService(handler);

        await service.GetAllAsync();

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Get));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/employee/reservations"));
    }

    [Test]
    public void GetAllAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.ServiceUnavailable, "");

        var service = CreateService(handler);

        var exception =
            Assert.ThrowsAsync<Exception>(async () =>
                await service.GetAllAsync());

        Assert.That(exception!.Message,
            Does.Contain("Tier 3"));
    }

    // ==========================================
    // APPROVE RESERVATION
    // ==========================================

    [Test]
    public async Task
        ApproveAsync_ReturnsApprovedReservation_WhenApprovalSucceeds()
    {
        var json = """
                   {
                       "id": 1,
                       "customerId": 10,
                       "vehicleId": 5,
                       "vehicleModel": "Toyota Corolla",
                       "locationId": 1,
                       "locationName": "Horsens",
                       "pickupDate": "2026-12-15T10:00:00",
                       "returnDate": "2026-12-20T10:00:00",
                       "status": "APPROVED",
                       "totalPrice": 2500
                   }
                   """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.ApproveAsync(1);

        Assert.That(result.Status, Is.EqualTo("APPROVED"));
    }

    [Test]
    public async Task ApproveAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        await service.ApproveAsync(5);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/employee/reservations/5/approve"));
    }

    [Test]
    public void ApproveAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.NotFound, "");

        var service = CreateService(handler);

        Assert.ThrowsAsync<Exception>(async () =>
            await service.ApproveAsync(999));
    }

    // ==========================================
    // PICKUP RESERVATION
    // ==========================================

    [Test]
    public async Task PickupAsync_ReturnsActiveReservation_WhenPickupSucceeds()
    {
        var json = """
                   {
                       "id": 1,
                       "customerId": 10,
                       "vehicleId": 5,
                       "vehicleModel": "Toyota Corolla",
                       "locationId": 1,
                       "locationName": "Horsens",
                       "pickupDate": "2026-12-15T10:00:00",
                       "returnDate": "2026-12-20T10:00:00",
                       "status": "ACTIVE",
                       "totalPrice": 2500
                   }
                   """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.PickupAsync(1);

        Assert.That(result.Status, Is.EqualTo("ACTIVE"));
    }

    [Test]
    public async Task PickupAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        await service.PickupAsync(5);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/employee/reservations/5/pickup"));
    }

    [Test]
    public void PickupAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "");

        var service = CreateService(handler);

        Assert.ThrowsAsync<Exception>(async () => await service.PickupAsync(1));
    }

    // ==========================================
    // RETURN RESERVATION
    // ==========================================

    [Test]
    public async Task
        ReturnAsync_ReturnsCompletedReservation_WhenReturnSucceeds()
    {
        var json = """
                   {
                       "id": 1,
                       "customerId": 10,
                       "vehicleId": 5,
                       "vehicleModel": "Toyota Corolla",
                       "locationId": 1,
                       "locationName": "Horsens",
                       "pickupDate": "2026-12-15T10:00:00",
                       "returnDate": "2026-12-20T10:00:00",
                       "status": "COMPLETED",
                       "totalPrice": 2500
                   }
                   """;

        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, json);

        var service = CreateService(handler);

        var result = await service.ReturnAsync(1);

        Assert.That(result.Status, Is.EqualTo("COMPLETED"));
    }

    [Test]
    public async Task ReturnAsync_SendsPutRequestToCorrectEndpoint()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK, ReservationJson);

        var service = CreateService(handler);

        await service.ReturnAsync(5);

        Assert.That(handler.LastMethod, Is.EqualTo(HttpMethod.Put));
        Assert.That(handler.LastPath,
            Is.EqualTo("/api/employee/reservations/5/return"));
    }

    [Test]
    public void ReturnAsync_ThrowsException_WhenApiReturnsError()
    {
        var handler = new FakeHttpMessageHandler(
            HttpStatusCode.BadRequest, "");

        var service = CreateService(handler);

        Assert.ThrowsAsync<Exception>(async () => await service.ReturnAsync(1));
    }
}