using Bunit;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

[TestFixture]
public class CarsTests
{
    private BunitContext _context = null!;
    private FakeVehicleService _vehicleService = null!;
    private FakeLocationService _locationService = null!;
    private IRenderedComponent<Cars> _cut = null!;

    [SetUp]
    public void Setup()
    {
        _context = new BunitContext();

        _vehicleService = new FakeVehicleService();
        _locationService = new FakeLocationService();

        _context.Services.AddSingleton<IVehicleService>(_vehicleService);
        _context.Services.AddSingleton<ILocationService>(_locationService);
    }

    [TearDown]
    public void TearDown()
    {
        _cut?.Dispose();
        _context?.Dispose();
    }

    [Test]
    public void OnParametersSetAsync_LoadsAllCars()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla"),
            CreateCar(2, "BMW 3 Series")
        };

        _cut = _context.Render<Cars>();

        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("BMW 3 Series"));
        Assert.That(_cut.Markup, Does.Contain("2 cars found"));
        Assert.That(_vehicleService.GetAllCalled, Is.True);
    }

    [Test]
    public void OnParametersSetAsync_LoadsLocations()
    {
        _cut = _context.Render<Cars>();

        Assert.That(_locationService.GetAllCalled, Is.True);
        Assert.That(_cut.Markup, Does.Contain("Horsens"));
    }

    [Test]
    public void OnParametersSetAsync_WhenNoCars_ShowsEmptyMessage()
    {
        _vehicleService.Cars = new List<VehicleDto>();

        _cut = _context.Render<Cars>();

        Assert.That(_cut.Markup, Does.Contain("No cars found"));
        Assert.That(_cut.Markup, Does.Contain("Try changing your search filters."));
    }

    [Test]
    public void OnParametersSetAsync_WhenServiceThrows_ShowsError()
    {
        _vehicleService.ExceptionToThrow =
            new Exception("Unable to load vehicles.");

        _cut = _context.Render<Cars>();

        Assert.That(_cut.Markup, Does.Contain("Unable to load vehicles."));
        Assert.That(_cut.Find(".error-message"), Is.Not.Null);
    }

    [Test]
    public void OnParametersSetAsync_WithDateSearch_LoadsAvailableCars()
    {
        var pickup = DateTime.Now.AddDays(2);
        var returnDate = DateTime.Now.AddDays(5);

        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla")
        };

        var navigationManager =
            _context.Services.GetRequiredService<NavigationManager>();

        var uri = navigationManager.GetUriWithQueryParameters(
            new Dictionary<string, object?>
            {
                ["LocationId"] = 1,
                ["Pickup"] = pickup.ToString("yyyy-MM-ddTHH:mm:ss"),
                ["ReturnDate"] = returnDate.ToString("yyyy-MM-ddTHH:mm:ss")
            });

        navigationManager.NavigateTo(uri);

        _cut = _context.Render<Cars>();

        Assert.That(_vehicleService.GetAvailableCalled, Is.True);
        Assert.That(_vehicleService.LastLocationId, Is.EqualTo(1));
        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("Horsens"));
    }

    [Test]
    public void SearchCars_FiltersByModel()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla"),
            CreateCar(2, "BMW 3 Series")
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#car-model").Change("Toyota");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Not.Contain("BMW 3 Series"));
        Assert.That(_cut.Markup, Does.Contain("1 cars found"));
    }

    [Test]
    public void SearchCars_FiltersByCategory()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", category: "SEDAN"),
            CreateCar(2, "BMW X5", category: "SUV")
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#car-category").Change("SUV");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Contain("BMW X5"));
        Assert.That(_cut.Markup, Does.Not.Contain("Toyota Corolla"));
    }

    [Test]
    public void SearchCars_FiltersByMaximumPrice()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", price: 300),
            CreateCar(2, "BMW X5", price: 600)
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#maximum-price").Change("400");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Not.Contain("BMW X5"));
    }

    [Test]
    public void SearchCars_FiltersByLocation()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", locationId: 1),
            CreateCar(2, "BMW X5", locationId: 2)
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#car-location").Change("2");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Contain("BMW X5"));
        Assert.That(_cut.Markup, Does.Not.Contain("Toyota Corolla"));
    }

    [Test]
    public void SearchCars_FiltersByGearbox()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", gearbox: "AUTOMATIC"),
            CreateCar(2, "BMW X5", gearbox: "MANUAL")
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#car-gearbox").Change("MANUAL");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Contain("BMW X5"));
        Assert.That(_cut.Markup, Does.Not.Contain("Toyota Corolla"));
    }

    [Test]
    public void ClearSearch_ResetsFiltersAndShowsAllCars()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla"),
            CreateCar(2, "BMW X5")
        };

        _cut = _context.Render<Cars>();

        _cut.Find("#car-model").Change("Toyota");
        _cut.Find(".search-button").Click();

        Assert.That(_cut.Markup, Does.Not.Contain("BMW X5"));

        _cut.Find(".clear-button").Click();

        Assert.That(_cut.Markup, Does.Contain("Toyota Corolla"));
        Assert.That(_cut.Markup, Does.Contain("BMW X5"));
        Assert.That(_cut.Markup, Does.Contain("2 cars found"));
    }

    [Test]
    public void Cars_WhenAvailable_ShowsBookButton()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", status: "AVAILABLE")
        };

        _cut = _context.Render<Cars>();

        Assert.That(_cut.Find(".book-button").TextContent, Does.Contain("Book Now"));
        Assert.That(_cut.Markup, Does.Contain("/book-car/1"));
    }

    [Test]
    public void Cars_WhenUnavailable_ShowsUnavailableMessage()
    {
        _vehicleService.Cars = new List<VehicleDto>
        {
            CreateCar(1, "Toyota Corolla", status: "RENTED")
        };

        _cut = _context.Render<Cars>();

        Assert.That(_cut.Find(".unavailable-button").TextContent,
            Does.Contain("Not available"));

        Assert.That(_cut.FindAll(".book-button"), Is.Empty);
    }

    private static VehicleDto CreateCar(
        int id,
        string model,
        string category = "SEDAN",
        int price = 300,
        int locationId = 1,
        string gearbox = "AUTOMATIC",
        string status = "AVAILABLE")
    {
        return new VehicleDto
        {
            Id = id,
            Model = model,
            RegistrationNo = $"REG-{id}",
            ProductionDate = new DateOnly(2023, 1, 1),
            Horsepower = 150,
            Category = category,
            Gearbox = gearbox,
            PricePerDay = price,
            Status = status,
            LocationId = locationId,
            LocationName = locationId == 1 ? "Horsens" : "Aarhus"
        };
    }

    private class FakeVehicleService : IVehicleService
    {
        public List<VehicleDto> Cars { get; set; } = new();

        public Exception? ExceptionToThrow { get; set; }

        public bool GetAllCalled { get; private set; }
        public bool GetAvailableCalled { get; private set; }

        public int LastLocationId { get; private set; }

        public Task<List<VehicleDto>> GetAllAsync()
        {
            GetAllCalled = true;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(Cars);
        }

        public Task<List<VehicleDto>> GetAvailableAsync(
            int locationId,
            DateTime pickupDate,
            DateTime returnDate)
        {
            GetAvailableCalled = true;
            LastLocationId = locationId;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(Cars);
        }

        public Task<VehicleDto> GetByIdAsync(int id)
            => Task.FromResult(new VehicleDto());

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

    private class FakeLocationService : ILocationService
    {
        public bool GetAllCalled { get; private set; }

        public Task<List<LocationDto>> GetAllAsync()
        {
            GetAllCalled = true;

            return Task.FromResult(new List<LocationDto>
            {
                new LocationDto
                {
                    Id = 1,
                    Name = "Horsens",
                    Address = "Horsens, Denmark"
                },
                new LocationDto
                {
                    Id = 2,
                    Name = "Aarhus",
                    Address = "Aarhus, Denmark"
                }
            });
        }

        public Task<LocationDto> GetByIdAsync(int id)
            => Task.FromResult(new LocationDto());

        public Task<LocationDto> AddAsync(LocationRequestDto dto)
            => Task.FromResult(new LocationDto());

        public Task<LocationDto> UpdateAsync(int id, LocationRequestDto dto)
            => Task.FromResult(new LocationDto());

        public Task RemoveAsync(int id)
            => Task.CompletedTask;
    }
}