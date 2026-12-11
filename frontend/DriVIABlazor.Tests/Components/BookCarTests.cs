using Bunit;
using Bunit.TestDoubles;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;
using System.Globalization;

namespace Test.Components;

[TestFixture]
public class BookCarTests
{
    private BunitContext _context = null!;
    private BunitAuthorizationContext _authorization = null!;
    private FakeVehicleService _vehicleService = null!;
    private FakeReservationService _reservationService = null!;
    private IRenderedComponent<BookCar> _cut = null!;

    [SetUp]
    public void Setup()
    {
        _context = new BunitContext();
        _authorization = _context.AddAuthorization();

        _vehicleService = new FakeVehicleService();
        _reservationService = new FakeReservationService();

        _context.Services.AddSingleton<IVehicleService>(_vehicleService);
        _context.Services.AddSingleton<IReservationService>(_reservationService);
    }

    [TearDown]
    public void TearDown()
    {
        _cut?.Dispose();
        _context?.Dispose();
    }

    [Test]
    public void OnParametersSetAsync_LoadsVehicleDetails()
    {
        RenderAsCustomer();

        Assert.That(_vehicleService.GetByIdCalled, Is.True);
        Assert.That(_vehicleService.LastRequestedId, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("300 DKK"));
        Assert.That(_cut.Markup, Does.Contain("Horsens"));
    }

    [Test]
    public void OnParametersSetAsync_WhenVehicleServiceThrows_ShowsError()
    {
        _vehicleService.ExceptionToThrow =
            new Exception("Unable to load vehicle.");

        RenderAsCustomer();

        Assert.That(_cut.Markup, Does.Contain("Unable to load vehicle."));
        Assert.That(_cut.FindAll(".booking-panel"), Is.Empty);
    }

    [Test]
    public void OnParametersSetAsync_UsesDefaultPickupAndReturnDates()
    {
        RenderAsCustomer();

        Assert.That(_cut.Find("#pickup").GetAttribute("value"), Is.Not.Empty);
        Assert.That(_cut.Find("#return").GetAttribute("value"), Is.Not.Empty);
    }

    [Test]
    public void RentalDays_CalculatesOneDayForExactly24Hours()
    {
        var pickup = DateTime.Now.AddDays(3);
        RenderAsCustomer(pickup, pickup.AddHours(24));

        Assert.That(_cut.Markup, Does.Contain(">1<"));
        Assert.That(_cut.Markup, Does.Contain("300 DKK"));
    }

    [Test]
    public void RentalDays_RoundsUpForStartedAdditionalDay()
    {
        var pickup = DateTime.Now.AddDays(3);
        RenderAsCustomer(pickup, pickup.AddHours(25));

        Assert.That(_cut.Markup, Does.Contain(">2<"));
        Assert.That(_cut.Markup, Does.Contain("600 DKK"));
    }

    [Test]
    public async Task HandleBooking_WhenPickupDateIsMissing_ShowsValidationMessage()
    {
        RenderAsCustomer(DateTime.MinValue, DateTime.Now.AddDays(2));

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_cut.Markup,
            Does.Contain("Please select a pickup date and time."));
        Assert.That(_reservationService.CreateCalled, Is.False);
    }

    [Test]
    public async Task HandleBooking_WhenReturnDateIsMissing_ShowsValidationMessage()
    {
        RenderAsCustomer(DateTime.Now.AddDays(3), DateTime.MinValue);

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_cut.Markup,
            Does.Contain("Please select a return date and time."));
        Assert.That(_reservationService.CreateCalled, Is.False);
    }

    [Test]
    public async Task HandleBooking_WhenPickupIsInPast_ShowsValidationMessage()
    {
        var pickup = DateTime.Now.AddDays(-1);
        RenderAsCustomer(pickup, pickup.AddDays(2));

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_cut.Markup,
            Does.Contain("Pickup date and time must be in the future."));
        Assert.That(_reservationService.CreateCalled, Is.False);
    }

    [Test]
    public async Task HandleBooking_WhenReturnIsBeforePickup_ShowsValidationMessage()
    {
        var pickup = DateTime.Now.AddDays(4);
        RenderAsCustomer(pickup, pickup.AddHours(-1));

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_cut.Markup,
            Does.Contain("Return date and time must be after the pickup date and time."));
        Assert.That(_reservationService.CreateCalled, Is.False);
    }

    [Test]
    public async Task HandleBooking_WhenRentalIsLessThan24Hours_ShowsValidationMessage()
    {
        var pickup = DateTime.Now.AddDays(4);
        RenderAsCustomer(pickup, pickup.AddHours(23));

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_cut.Markup,
            Does.Contain("The minimum rental duration is 24 hours (1 day)."));
        Assert.That(_reservationService.CreateCalled, Is.False);
    }

    [Test]
    public async Task HandleBooking_WhenValid_CreatesReservationAndShowsConfirmation()
    {
        var pickup = DateTime.Now.AddDays(4);
        var returnDate = pickup.AddDays(2);
        RenderAsCustomer(pickup, returnDate);

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_reservationService.CreateCalled, Is.True);
        Assert.That(_reservationService.LastCreatedVehicleId, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Reservation #42 created"));
        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("600 DKK"));
        Assert.That(_cut.Markup, Does.Contain("/my-reservations"));
    }

    [Test]
    public async Task HandleBooking_WhenReservationServiceThrows_ShowsError()
    {
        _reservationService.ExceptionToThrow =
            new Exception("Unable to create reservation.");

        var pickup = DateTime.Now.AddDays(4);
        RenderAsCustomer(pickup, pickup.AddDays(1));

        await _cut.Find("button.primary-button").ClickAsync();

        Assert.That(_reservationService.CreateCalled, Is.True);
        Assert.That(_cut.Markup, Does.Contain("Unable to create reservation."));
        Assert.That(_cut.Markup, Does.Contain("Confirm booking"));
    }

    [Test]
    public void HandleBooking_WhenNotAuthenticated_ShowsLoginRequired()
    {
        RenderAsAnonymous();

        Assert.That(_cut.Markup, Does.Contain("Customer login required"));
        Assert.That(_cut.Markup, Does.Contain("/login"));
    }

    private void RenderAsCustomer(DateTime? pickup = null, DateTime? returnDate = null)
    {
        _authorization.SetAuthorized("Test Customer");
        _authorization.SetRoles("CUSTOMER");

        // SupplyParameterFromQuery values must come from NavigationManager,
        // not from bUnit's component parameter builder.
        var queryParameters = new List<string>();

        if (pickup.HasValue)
        {
            queryParameters.Add(
                $"pickup={Uri.EscapeDataString(pickup.Value.ToString("O", CultureInfo.InvariantCulture))}");
        }

        if (returnDate.HasValue)
        {
            queryParameters.Add(
                $"returnDate={Uri.EscapeDataString(returnDate.Value.ToString("O", CultureInfo.InvariantCulture))}");
        }

        var query = queryParameters.Count > 0
            ? "?" + string.Join("&", queryParameters)
            : string.Empty;

        var navigationManager = _context.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo($"/book-car/1{query}");

        _cut = _context.Render<BookCar>(parameters =>
        {
            parameters.Add(p => p.VehicleId, 1);
        });
    }

    private void RenderAsAnonymous()
    {
        // AddAuthorization() starts with an unauthenticated user by default.
        _cut = _context.Render<BookCar>(parameters =>
        {
            parameters.Add(p => p.VehicleId, 1);
        });
    }

    private class FakeVehicleService : IVehicleService
    {
        public Exception? ExceptionToThrow { get; set; }
        public bool GetByIdCalled { get; private set; }
        public int LastRequestedId { get; private set; }

        public Task<VehicleDto> GetByIdAsync(int id)
        {
            GetByIdCalled = true;
            LastRequestedId = id;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(new VehicleDto
            {
                Id = id,
                Model = "Toyota Corolla",
                RegistrationNo = "ABC-123",
                ProductionDate = new DateOnly(2023, 1, 1),
                Horsepower = 150,
                Category = "SEDAN",
                Gearbox = "AUTOMATIC",
                PricePerDay = 300,
                Status = "AVAILABLE",
                LocationId = 1,
                LocationName = "Horsens"
            });
        }

        public Task<List<VehicleDto>> GetAllAsync()
            => Task.FromResult(new List<VehicleDto>());

        public Task<List<VehicleDto>> GetAvailableAsync(
            int locationId, DateTime pickupDate, DateTime returnDate)
            => Task.FromResult(new List<VehicleDto>());

        public Task<VehicleDto> AddAsync(CreateVehicleDto dto)
            => Task.FromResult(new VehicleDto());

        public Task<VehicleDto> UpdateAsync(int id, UpdateVehicleDto dto)
            => Task.FromResult(new VehicleDto());

        public Task<VehicleDto> UpdateStatusAsync(int id, string status)
            => Task.FromResult(new VehicleDto());

        public Task RemoveAsync(int id)
            => Task.CompletedTask;

        public Task<VehicleImageDto?> GetImageAsync(int id)
            => Task.FromResult<VehicleImageDto?>(null);

        public Task UploadImageAsync(int id, byte[] data, string contentType)
            => Task.CompletedTask;
    }

    private class FakeReservationService : IReservationService
    {
        public Exception? ExceptionToThrow { get; set; }
        public bool CreateCalled { get; private set; }
        public int LastCreatedVehicleId { get; private set; }

        public Task<ReservationDto> CreateAsync(CreateReservationDto dto)
        {
            CreateCalled = true;
            LastCreatedVehicleId = dto.VehicleId;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(new ReservationDto
            {
                Id = 42,
                CustomerId = 7,
                VehicleId = dto.VehicleId,
                VehicleModel = "Toyota Corolla",
                LocationId = 1,
                LocationName = "Horsens",
                PickupDate = dto.PickupDate,
                ReturnDate = dto.ReturnDate,
                Status = "PENDING",
                TotalPrice = 600
            });
        }

        public Task<List<ReservationDto>> GetForCustomerAsync()
            => Task.FromResult(new List<ReservationDto>());

        public Task<List<ReservationDto>> GetAllAsync()
            => Task.FromResult(new List<ReservationDto>());

        public Task<ReservationDto> CancelAsync(int id)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> UpdateAsync(int id, UpdateReservationDto dto)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> ApproveAsync(int id)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> PickupAsync(int id)
            => Task.FromResult(new ReservationDto());

        public Task<ReservationDto> ReturnAsync(int id)
            => Task.FromResult(new ReservationDto());
    }
}