using System.Security.Claims;
using Bunit;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

[TestFixture]
public class EmployeeVehiclesTests
{
    private static ClaimsPrincipal CreatePrincipal(string role, bool authenticated)
    {
        var identity = authenticated
            ? new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.Name, "Test User"),
                    new Claim(ClaimTypes.Role, role)
                },
                authenticationType: "Test")
            : new ClaimsIdentity();

        return new ClaimsPrincipal(identity);
    }

    private static IRenderedComponent<CascadingValue<Task<AuthenticationState>>> RenderPage(
        BunitContext context,
        ClaimsPrincipal principal)
    {
        var state = Task.FromResult(new AuthenticationState(principal));

        return context.Render<CascadingValue<Task<AuthenticationState>>>(parameters => parameters
            .Add(p => p.Value, state)
            .Add(p => p.ChildContent, builder =>
            {
                builder.OpenComponent<EmployeeVehicles>(0);
                builder.CloseComponent();
            }));
    }

    private static VehicleDto CreateVehicle(
        int id = 1,
        string registration = "AB12345",
        string model = "Toyota Yaris",
        string status = "AVAILABLE")
    {
        return new VehicleDto
        {
            Id = id,
            RegistrationNo = registration,
            Model = model,
            ProductionDate = new DateOnly(2022, 1, 1),
            Horsepower = 100,
            Category = "Hatchback",
            Gearbox = "Manual",
            PricePerDay = 300,
            Status = status,
            LocationId = 1,
            LocationName = "Horsens"
        };
    }

    private static LocationDto CreateLocation() =>
        new() { Id = 1, Name = "Horsens", Address = "Horsens, Denmark" };

    [Test]
    public void UnauthenticatedUser_SeesAccessRequiredMessage_AndServicesAreNotCalled()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService();
        var locations = new FakeLocationService();
        RegisterServices(context, vehicles, locations);

        var cut = RenderPage(context, CreatePrincipal("CUSTOMER", false));

        Assert.That(cut.Markup, Does.Contain("Employee Access Required"));
        Assert.That(cut.Markup, Does.Contain("You must log in as an employee"));
        Assert.That(vehicles.GetAllCalls, Is.EqualTo(0));
        Assert.That(locations.GetAllCalls, Is.EqualTo(0));
    }

    [Test]
    public void CustomerUser_SeesAccessRequiredMessage()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("CUSTOMER", true));

        Assert.That(cut.Markup, Does.Contain("Employee Access Required"));
        Assert.That(cut.Markup, Does.Not.Contain("Fleet Overview"));
    }

    [Test]
    public void Employee_LoadsVehiclesAndLocations_AndDisplaysFleetCounts()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService
        {
            Vehicles =
            [
                CreateVehicle(1, "AB12345", "Toyota Yaris", "AVAILABLE"),
                CreateVehicle(2, "CD67890", "VW Golf", "RENTED"),
                CreateVehicle(3, "EF12345", "Skoda Fabia", "AVAILABLE")
            ]
        };
        var locations = new FakeLocationService { Locations = [CreateLocation()] };
        RegisterServices(context, vehicles, locations);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() =>
        {
            Assert.That(cut.Markup, Does.Contain("Fleet Overview"));
            Assert.That(cut.Markup, Does.Contain("Toyota Yaris"));
            Assert.That(cut.Markup, Does.Contain("VW Golf"));
            Assert.That(cut.Markup, Does.Contain("Total Vehicles"));
            Assert.That(cut.Markup, Does.Contain("Available Vehicles"));
            Assert.That(cut.Markup, Does.Contain("Unavailable Vehicles"));
        });

        Assert.That(vehicles.GetAllCalls, Is.EqualTo(1));
        Assert.That(locations.GetAllCalls, Is.EqualTo(1));
        var cards = cut.FindAll(".dashboard-card");
        Assert.That(cards, Has.Count.EqualTo(3));
        Assert.That(cards[0].TextContent, Does.Contain("3"));
        Assert.That(cards[1].TextContent, Does.Contain("2"));
        Assert.That(cards[2].TextContent, Does.Contain("1"));
    }

    [Test]
    public void Employee_WithNoVehicles_DisplaysEmptyMessage()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("No vehicles found.")));
    }

    [Test]
    public void VehicleLoadingFailure_DisplaysErrorMessage()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService
        {
            GetAllException = new InvalidOperationException("Vehicle service unavailable")
        };
        RegisterServices(context, vehicles, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Vehicle service unavailable")));
    }

    [Test]
    public void AddVehicleButton_OpensNewVehicleForm()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));

        cut.Find("button").Click();

        Assert.That(cut.Markup, Does.Contain("Add New Vehicle"));
        Assert.That(cut.Markup, Does.Contain("Registration Number"));
        Assert.That(cut.Markup, Does.Contain("Upload a car picture"));
        Assert.That(cut.Markup, Does.Contain("Save Vehicle"));
    }

    [Test]
    public void AddVehicleForm_ValidationReportsMissingRegistrationNumber()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find("button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Registration number is required."));
    }

    [Test]
    public void DeleteButton_ShowsConfirmationWithVehicleDetails()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));

        cut.Find(".delete-button").Click();

        Assert.That(cut.Markup, Does.Contain("Delete Vehicle #1"));
        Assert.That(cut.Markup, Does.Contain("Are you sure you want to delete this vehicle?"));
        Assert.That(cut.Markup, Does.Contain("Toyota Yaris"));
        Assert.That(cut.Markup, Does.Contain("Confirm Delete"));
    }

    [Test]
    public void ClosingDeleteConfirmation_HidesConfirmationWithoutDeleting()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));
        cut.Find(".delete-button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Go Back")).Click();

        Assert.That(cut.Markup, Does.Not.Contain("Are you sure you want to delete this vehicle?"));
        Assert.That(vehicles.RemoveCalls, Is.EqualTo(0));
    }

    [Test]
    public void ConfirmDelete_CallsRemoveAndReloadsVehicles()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));
        cut.Find(".delete-button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Confirm Delete")).Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Vehicle deleted successfully.")));
        Assert.That(vehicles.RemoveCalls, Is.EqualTo(1));
        Assert.That(vehicles.LastRemovedId, Is.EqualTo(1));
        Assert.That(vehicles.GetAllCalls, Is.EqualTo(2));
    }


    // Additional white-box tests for vehicle validation and CRUD behaviour.

    [TestCase("model", "")]
    [TestCase("category", "")]
    [TestCase("gearbox", "")]
    public void ValidateVehicle_WhenRequiredTextFieldIsMissing_ShowsValidationError(
        string fieldName, string value)
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "registrationNo", "AB12345");
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "model", "Toyota Yaris");
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "category", "Hatchback");
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "pricePerDay", 300);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "locationId", 1);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "gearbox", "Manual");
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "status", "AVAILABLE");
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "horsepower", 100);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "productionDate", new DateOnly(2022, 1, 1));
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, fieldName, value);

        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        var expected = fieldName switch
        {
            "model" => "Vehicle model is required.",
            "category" => "Vehicle category is required.",
            _ => "Please select a gearbox."
        };
        Assert.That(cut.Markup, Does.Contain(expected));
    }

    [Test]
    public void ValidateVehicle_WhenPriceIsZero_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "pricePerDay", 0);
        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Price per day must be greater than zero."));
    }

    [Test]
    public void ValidateVehicle_WhenLocationIsNotSelected_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "locationId", 0);
        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Please select a location."));
    }

    [Test]
    public void ValidateVehicle_WhenHorsepowerIsZero_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "horsepower", 0);
        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Horsepower must be greater than zero."));
    }

    [Test]
    public void ValidateVehicle_WhenProductionDateIsInFuture_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "productionDate", DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Production date cannot be in the future."));
    }

    [Test]
    public void ValidateVehicle_WithValidDetails_ShowsSuccessMessage()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        cut.FindAll("button").Single(b => b.TextContent.Contains("Check Details")).Click();

        Assert.That(cut.Markup, Does.Contain("Vehicle information is valid."));
    }

    [Test]
    public void SaveNewVehicle_WithValidDetails_CreatesVehicleAndShowsSuccess()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService();
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Vehicle added successfully.")));
        Assert.That(vehicles.AddCalls, Is.EqualTo(1));
        Assert.That(vehicles.Vehicles, Has.Count.EqualTo(1));
        Assert.That(vehicles.Vehicles[0].RegistrationNo, Is.EqualTo("AB12345"));
    }

    [Test]
    public void SaveEditedVehicle_WithChangedStatus_UpdatesVehicleAndStatus()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));
        cut.Find(".edit-button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "status", "RENTED");
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Vehicle updated successfully.")));
        Assert.That(vehicles.UpdateCalls, Is.EqualTo(1));
        Assert.That(vehicles.UpdateStatusCalls, Is.EqualTo(1));
        Assert.That(vehicles.LastUpdatedStatus, Is.EqualTo("RENTED"));
    }

    [Test]
    public void SaveEditedVehicle_WhenStatusIsUnchanged_DoesNotCallStatusEndpoint()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));
        cut.Find(".edit-button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        SetPrivateField(cut.FindComponent<EmployeeVehicles>().Instance, "status", "AVAILABLE");
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Vehicle updated successfully.")));
        Assert.That(vehicles.UpdateCalls, Is.EqualTo(1));
        Assert.That(vehicles.UpdateStatusCalls, Is.EqualTo(0));
    }

    [Test]
    public void SaveVehicle_WhenAddServiceFails_ShowsErrorMessage()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService
        {
            AddException = new InvalidOperationException("Could not add vehicle")
        };
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        SetValidFormFields(cut.FindComponent<EmployeeVehicles>().Instance);
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Could not add vehicle")));
    }

    [Test]
    public void DeleteVehicle_WhenServiceFails_ShowsErrorMessage()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService
        {
            Vehicles = [CreateVehicle()],
            RemoveException = new InvalidOperationException("Could not delete vehicle")
        };
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));
        cut.Find(".delete-button").Click();
        cut.FindAll("button").Single(b => b.TextContent.Contains("Confirm Delete")).Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Could not delete vehicle")));
    }

    [Test]
    public void ReloadVehicles_WhenServiceFails_DisplaysReloadError()
    {
        using var context = new BunitContext();
        var vehicles = new FakeVehicleService { Vehicles = [CreateVehicle()] };
        RegisterServices(context, vehicles, new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("AB12345")));

        vehicles.GetAllExceptionOnCall = 2;
        cut.Find(".delete-button").Click();
        cut.FindAll("button").Single(b => b.TextContent.Contains("Confirm Delete")).Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Reload failed")));
    }


    [Test]
    public async Task SelectImage_WithValidJpg_StoresImageAndShowsPreview()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        var component = cut.FindComponent<EmployeeVehicles>().Instance;
        await InvokeSelectImageAsync(component,
            new FakeBrowserFile("car.jpg", "image/jpeg", [1, 2, 3, 4]));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("car.jpg"));
        Assert.That(cut.Markup, Does.Contain("image-preview"));
        Assert.That(cut.Markup, Does.Not.Contain("Please select a JPG or PNG picture."));
    }

    [Test]
    public async Task SelectImage_WithValidPng_StoresImageAndShowsPreview()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        var component = cut.FindComponent<EmployeeVehicles>().Instance;
        await InvokeSelectImageAsync(component,
            new FakeBrowserFile("car.png", "image/png", [1, 2, 3, 4]));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("car.png"));
        Assert.That(cut.Markup, Does.Contain("image-preview"));
    }

    [Test]
    public async Task SelectImage_WithUnsupportedContentType_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        await InvokeSelectImageAsync(cut.FindComponent<EmployeeVehicles>().Instance,
            new FakeBrowserFile("car.gif", "image/gif", [1, 2, 3]));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("Please select a JPG or PNG picture."));
    }

    [Test]
    public async Task SelectImage_WithEmptyFile_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        await InvokeSelectImageAsync(cut.FindComponent<EmployeeVehicles>().Instance,
            new FakeBrowserFile("empty.jpg", "image/jpeg", []));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("Please select a non-empty picture no larger than 1 MB."));
    }

    [Test]
    public async Task SelectImage_WhenFileIsLargerThanOneMb_ShowsValidationError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        await InvokeSelectImageAsync(cut.FindComponent<EmployeeVehicles>().Instance,
            new FakeBrowserFile("large.jpg", "image/jpeg", new byte[1024 * 1024 + 1]));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("Please select a non-empty picture no larger than 1 MB."));
    }

    [Test]
    public async Task SelectImage_WhenReadingFails_ShowsReadError()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        await InvokeSelectImageAsync(cut.FindComponent<EmployeeVehicles>().Instance,
            new FakeBrowserFile("broken.jpg", "image/jpeg", [1, 2, 3], throwOnRead: true));

        cut.FindComponent<EmployeeVehicles>().Render();
        Assert.That(cut.Markup, Does.Contain("Could not read the selected picture."));
    }

    [Test]
    public async Task ClearImage_AfterSelectingImage_RemovesPreviewAndImageName()
    {
        using var context = new BunitContext();
        RegisterServices(context, new FakeVehicleService(), new FakeLocationService());
        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Fleet Vehicles")));
        cut.Find(".fleet-heading button").Click();

        await InvokeSelectImageAsync(cut.FindComponent<EmployeeVehicles>().Instance,
            new FakeBrowserFile("car.jpg", "image/jpeg", [1, 2, 3, 4]));

        cut.FindComponent<EmployeeVehicles>().Render();
        cut.FindAll("button").Single(b => b.TextContent.Contains("Remove Picture")).Click();

        Assert.That(cut.Markup, Does.Not.Contain("car.jpg"));
        Assert.That(cut.Markup, Does.Not.Contain("image-preview"));
    }

    private static async Task InvokeSelectImageAsync(EmployeeVehicles component, IBrowserFile file)
    {
        var method = typeof(EmployeeVehicles).GetMethod(
            "SelectImageAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        Assert.That(method, Is.Not.Null, "Could not find SelectImageAsync.");
        var task = (Task)method!.Invoke(component, [new InputFileChangeEventArgs(new[] { file })])!;
        await task;
    }

    private sealed class FakeBrowserFile : IBrowserFile
    {
        private readonly byte[] _data;
        private readonly bool _throwOnRead;

        public FakeBrowserFile(string name, string contentType, byte[] data, bool throwOnRead = false)
        {
            Name = name;
            ContentType = contentType;
            _data = data;
            _throwOnRead = throwOnRead;
        }

        public string Name { get; }
        public DateTimeOffset LastModified { get; } = DateTimeOffset.UtcNow;
        public long Size => _data.LongLength;
        public string ContentType { get; }

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            if (_throwOnRead)
                throw new IOException("Simulated file read failure.");

            if (Size > maxAllowedSize)
                throw new IOException("File exceeds the allowed size.");

            return new MemoryStream(_data);
        }
    }

    private static void SetValidFormFields(EmployeeVehicles component)
    {
        SetPrivateField(component, "registrationNo", "AB12345");
        SetPrivateField(component, "model", "Toyota Yaris");
        SetPrivateField(component, "category", "Hatchback");
        SetPrivateField(component, "pricePerDay", 300);
        SetPrivateField(component, "locationId", 1);
        SetPrivateField(component, "gearbox", "Manual");
        SetPrivateField(component, "status", "AVAILABLE");
        SetPrivateField(component, "horsepower", 100);
        SetPrivateField(component, "productionDate", new DateOnly(2022, 1, 1));
    }

    private static void SetPrivateField<T>(EmployeeVehicles component, string fieldName, T value)
    {
        var field = typeof(EmployeeVehicles).GetField(
            fieldName,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        Assert.That(field, Is.Not.Null, $"Could not find private field '{fieldName}'.");
        field!.SetValue(component, value);
    }

    private static void RegisterServices(
        BunitContext context,
        FakeVehicleService vehicles,
        FakeLocationService locations)
    {
        context.Services.AddSingleton<IVehicleService>(vehicles);
        context.Services.AddSingleton<ILocationService>(locations);
        context.JSInterop
            .SetupVoid("scrollToElement", _ => true);
    }

    private sealed class FakeVehicleService : IVehicleService
    {
        public List<VehicleDto> Vehicles { get; set; } = [];
        public Exception? GetAllException { get; set; }
        public int? GetAllExceptionOnCall { get; set; }
        public Exception? AddException { get; set; }
        public Exception? RemoveException { get; set; }
        public int GetAllCalls { get; private set; }
        public int AddCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int UpdateStatusCalls { get; private set; }
        public int RemoveCalls { get; private set; }
        public int LastRemovedId { get; private set; }
        public string? LastUpdatedStatus { get; private set; }

        public Task<List<VehicleDto>> GetAllAsync()
        {
            GetAllCalls++;
            if (GetAllExceptionOnCall == GetAllCalls)
                throw new InvalidOperationException("Reload failed");
            if (GetAllException != null) throw GetAllException;
            return Task.FromResult(Vehicles);
        }

        public Task<VehicleDto> GetByIdAsync(int id) =>
            Task.FromResult(Vehicles.Single(vehicle => vehicle.Id == id));

        public Task<List<VehicleDto>> GetAvailableAsync(int locationId, DateTime pickupDate, DateTime returnDate) =>
            Task.FromResult(new List<VehicleDto>());

        public Task<VehicleDto> AddAsync(CreateVehicleDto dto)
        {
            AddCalls++;
            if (AddException != null) throw AddException;

            var created = new VehicleDto
            {
                Id = Vehicles.Count + 1,
                RegistrationNo = dto.RegistrationNo,
                Model = dto.Model,
                ProductionDate = dto.ProductionDate,
                Horsepower = dto.Horsepower,
                Category = dto.Category,
                Gearbox = dto.Gearbox,
                PricePerDay = dto.PricePerDay,
                Status = "AVAILABLE",
                LocationId = dto.LocationId
            };
            Vehicles.Add(created);
            return Task.FromResult(created);
        }

        public Task<VehicleDto> UpdateAsync(int id, UpdateVehicleDto dto)
        {
            UpdateCalls++;
            var updated = Vehicles.Single(vehicle => vehicle.Id == id);
            updated.RegistrationNo = dto.RegistrationNo;
            updated.Model = dto.Model;
            updated.ProductionDate = dto.ProductionDate;
            updated.Horsepower = dto.Horsepower;
            updated.Category = dto.Category;
            updated.Gearbox = dto.Gearbox;
            updated.PricePerDay = dto.PricePerDay;
            updated.LocationId = dto.LocationId;
            return Task.FromResult(updated);
        }

        public Task<VehicleDto> UpdateStatusAsync(int id, string status)
        {
            UpdateStatusCalls++;
            LastUpdatedStatus = status;
            var updated = Vehicles.Single(vehicle => vehicle.Id == id);
            updated.Status = status;
            return Task.FromResult(updated);
        }

        public Task RemoveAsync(int id)
        {
            RemoveCalls++;
            if (RemoveException != null) throw RemoveException;
            LastRemovedId = id;
            Vehicles.RemoveAll(vehicle => vehicle.Id == id);
            return Task.CompletedTask;
        }

        public Task<VehicleImageDto?> GetImageAsync(int id) =>
            Task.FromResult<VehicleImageDto?>(null);

        public Task UploadImageAsync(int id, byte[] data, string contentType) =>
            Task.CompletedTask;
    }

    private sealed class FakeLocationService : ILocationService
    {
        public List<LocationDto> Locations { get; set; } = [];
        public int GetAllCalls { get; private set; }

        public Task<List<LocationDto>> GetAllAsync()
        {
            GetAllCalls++;
            return Task.FromResult(Locations);
        }

        public Task<LocationDto> GetByIdAsync(int id) =>
            Task.FromResult(Locations.Single(location => location.Id == id));

        public Task<LocationDto> AddAsync(LocationRequestDto dto) =>
            throw new NotImplementedException();

        public Task<LocationDto> UpdateAsync(int id, LocationRequestDto dto) =>
            throw new NotImplementedException();

        public Task RemoveAsync(int id) =>
            throw new NotImplementedException();
    }
}