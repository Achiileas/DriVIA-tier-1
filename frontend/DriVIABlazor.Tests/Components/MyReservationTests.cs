using System.Security.Claims;
using Bunit;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

[TestFixture]
public class MyReservationTests
{
    private BunitContext _context = null!;
    private FakeReservationService _reservationService = null!;
    private IRenderedComponent<MyReservation> _cut = null!;

    [SetUp]
    public void Setup()
    {
        _context = new BunitContext();

        _reservationService = new FakeReservationService();

        _context.Services.AddSingleton<IReservationService>(
            _reservationService);

        _context.JSInterop
            .SetupVoid("scrollToElement", _ => true);
    }
    [TearDown]
    public void TearDown()
    {
        _cut?.Dispose();
        _context?.Dispose();
    }

    [Test]
    public void OnInitializedAsync_WhenCustomer_LoadsReservations()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        Assert.That(_reservationService.GetForCustomerCalled, Is.True);
        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("PENDING"));
    }

    [Test]
    public void OnInitializedAsync_WhenNotCustomer_ShowsLoginRequired()
    {
        RenderAsAnonymous();

        Assert.That(_cut.Markup, Does.Contain("Customer Login Required"));
        Assert.That(_cut.Markup, Does.Contain("/login"));
        Assert.That(_reservationService.GetForCustomerCalled, Is.False);
    }

    [Test]
    public void OnInitializedAsync_WhenEmployee_ShowsLoginRequired()
    {
        RenderAsEmployee();

        Assert.That(_cut.Markup, Does.Contain("Customer Login Required"));
        Assert.That(_reservationService.GetForCustomerCalled, Is.False);
    }

    [Test]
    public void OnInitializedAsync_WhenNoReservations_ShowsEmptyMessage()
    {
        _reservationService.Reservations = new List<ReservationDto>();

        RenderAsCustomer();

        Assert.That(_cut.Markup, Does.Contain("No reservations yet"));
        Assert.That(_cut.Markup, Does.Contain("Browse Cars"));
    }

    [Test]
    public void OnInitializedAsync_WhenServiceThrows_ShowsError()
    {
        _reservationService.ExceptionToThrow =
            new Exception("Unable to load reservations.");

        RenderAsCustomer();

        Assert.That(_cut.Markup,
            Does.Contain("Unable to load reservations."));
    }

    [Test]
    public void Reservation_WhenPending_ShowsEditAndCancelButtons()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        Assert.That(_cut.FindAll(".edit-button"), Has.Count.EqualTo(1));
        Assert.That(_cut.FindAll(".cancel-button"), Has.Count.EqualTo(1));
    }

    [Test]
    public void Reservation_WhenApproved_ShowsEditAndCancelButtons()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "APPROVED")
        };

        RenderAsCustomer();

        Assert.That(_cut.FindAll(".edit-button"), Has.Count.EqualTo(1));
        Assert.That(_cut.FindAll(".cancel-button"), Has.Count.EqualTo(1));
    }

    [Test]
    public void Reservation_WhenCompleted_DoesNotShowActionButtons()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "COMPLETED")
        };

        RenderAsCustomer();

        Assert.That(_cut.FindAll(".edit-button"), Is.Empty);
        Assert.That(_cut.FindAll(".cancel-button"), Is.Empty);
    }

    [Test]
    public void OpenEditForm_WhenEditClicked_ShowsEditForm()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();

        Assert.That(_cut.Find(".edit-reservation-form"), Is.Not.Null);
        Assert.That(_cut.Markup, Does.Contain("Edit Reservation #1"));
    }

    [Test]
    public void CloseEditForm_WhenCloseClicked_HidesEditForm()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();
        _cut.Find(".edit-reservation-form .back-button").Click();

        Assert.That(_cut.FindAll(".edit-reservation-form"), Is.Empty);
    }

    [Test]
    public void OpenCancelConfirmation_WhenCancelClicked_ShowsConfirmation()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".cancel-button").Click();

        Assert.That(_cut.Find(".cancel-confirmation"), Is.Not.Null);
        Assert.That(_cut.Markup, Does.Contain("Cancel Reservation #1"));
    }

    [Test]
    public void CloseCancelConfirmation_WhenGoBackClicked_HidesConfirmation()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".cancel-button").Click();
        _cut.Find(".cancel-confirmation .back-button").Click();

        Assert.That(_cut.FindAll(".cancel-confirmation"), Is.Empty);
    }

    [Test]
    public void CancelReservation_WhenConfirmed_CallsCancelService()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".cancel-button").Click();
        _cut.Find(".confirm-cancel-button").Click();

        Assert.That(_reservationService.CancelCalled, Is.True);
        Assert.That(_reservationService.LastCancelledId, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Reservation #1 cancelled."));
    }

    [Test]
    public void SaveChanges_WhenPickupIsInPast_ShowsValidationError()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();

        var pastPickup = DateTime.Now.AddDays(-1);
        var returnDate = DateTime.Now.AddDays(2);

        _cut.Find(".edit-reservation-form input[type='datetime-local']")
            .Change(pastPickup.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[1]
            .Change(returnDate.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.Find(".save-button").Click();

        Assert.That(_cut.Markup, Does.Contain("Pickup must be in the future."));
        Assert.That(_reservationService.UpdateCalled, Is.False);
    }

    [Test]
    public void SaveChanges_WhenReturnBeforePickup_ShowsValidationError()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();

        var pickup = DateTime.Now.AddDays(3);
        var returnDate = DateTime.Now.AddDays(2);

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[0]
            .Change(pickup.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[1]
            .Change(returnDate.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.Find(".save-button").Click();

        Assert.That(_cut.Markup,
            Does.Contain("Return date must be after the pickup date."));

        Assert.That(_reservationService.UpdateCalled, Is.False);
    }

    [Test]
    public void SaveChanges_WhenRentalIsLessThan24Hours_ShowsValidationError()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();

        var pickup = DateTime.Now.AddDays(2);
        var returnDate = pickup.AddHours(12);

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[0]
            .Change(pickup.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[1]
            .Change(returnDate.ToString("yyyy-MM-ddTHH:mm:ss"));

        _cut.Find(".save-button").Click();

        Assert.That(_cut.Markup,
            Does.Contain("The minimum rental duration is 24 hours"));

        Assert.That(_reservationService.UpdateCalled, Is.False);
    }

    [Test]
    public void SaveChanges_WithValidDates_CallsUpdateService()
    {
        _reservationService.Reservations = new List<ReservationDto>
        {
            CreateReservation(1, "Toyota Corolla", "PENDING")
        };

        RenderAsCustomer();

        _cut.Find(".edit-button").Click();

        var pickup = DateTime.Now.AddDays(3);
        var returnDate = pickup.AddDays(2);

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[0]
            .Change(pickup.ToString("yyyy-MM-ddTHH:mm"));

        _cut.FindAll(".edit-reservation-form input[type='datetime-local']")[1]
            .Change(returnDate.ToString("yyyy-MM-ddTHH:mm"));

        _cut.Find(".save-button").Click();

        Assert.That(_reservationService.UpdateCalled, Is.True);
        Assert.That(_reservationService.LastUpdatedId, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Reservation #1 updated."));
    }

    private void RenderAsCustomer()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.Name, "Test Customer"),
                    new Claim(ClaimTypes.Role, "CUSTOMER")
                },
                "TestAuthentication"));

        _cut = _context.Render<MyReservation>(parameters =>
            parameters.AddCascadingValue(
                Task.FromResult(new AuthenticationState(principal))));
    }

    private void RenderAsEmployee()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.Name, "Test Employee"),
                    new Claim(ClaimTypes.Role, "EMPLOYEE")
                },
                "TestAuthentication"));

        _cut = _context.Render<MyReservation>(parameters =>
            parameters.AddCascadingValue(
                Task.FromResult(new AuthenticationState(principal))));
    }

    private void RenderAsAnonymous()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        _cut = _context.Render<MyReservation>(parameters =>
            parameters.AddCascadingValue(
                Task.FromResult(new AuthenticationState(principal))));
    }

    private static ReservationDto CreateReservation(
        int id,
        string vehicleModel,
        string status)
    {
        return new ReservationDto
        {
            Id = id,
            CustomerId = 1,
            VehicleId = 10,
            VehicleModel = vehicleModel,
            LocationId = 1,
            LocationName = "Horsens",
            PickupDate = DateTime.Now.AddDays(3),
            ReturnDate = DateTime.Now.AddDays(5),
            Status = status,
            TotalPrice = 600
        };
    }

    private class FakeReservationService : IReservationService
    {
        public List<ReservationDto> Reservations { get; set; } = new();

        public Exception? ExceptionToThrow { get; set; }

        public bool GetForCustomerCalled { get; private set; }
        public bool CancelCalled { get; private set; }
        public bool UpdateCalled { get; private set; }

        public int LastCancelledId { get; private set; }
        public int LastUpdatedId { get; private set; }

        public Task<List<ReservationDto>> GetForCustomerAsync()
        {
            GetForCustomerCalled = true;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(Reservations);
        }

        public Task<ReservationDto> CancelAsync(int id)
        {
            CancelCalled = true;
            LastCancelledId = id;

            return Task.FromResult(new ReservationDto
            {
                Id = id,
                Status = "CANCELLED"
            });
        }

        public Task<ReservationDto> UpdateAsync(
            int id,
            UpdateReservationDto dto)
        {
            UpdateCalled = true;
            LastUpdatedId = id;

            return Task.FromResult(new ReservationDto
            {
                Id = id,
                VehicleId = dto.VehicleId,
                PickupDate = dto.PickupDate,
                ReturnDate = dto.ReturnDate,
                TotalPrice = 600,
                Status = "PENDING"
            });
        }

        public Task<ReservationDto> CreateAsync(CreateReservationDto dto)
            => Task.FromResult(new ReservationDto());

        public Task<List<ReservationDto>> GetAllAsync()
            => Task.FromResult(new List<ReservationDto>());

        public Task<ReservationDto> ApproveAsync(int id)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> PickupAsync(int id)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> ReturnAsync(int id)
            => Task.FromResult(new ReservationDto());
    }
}