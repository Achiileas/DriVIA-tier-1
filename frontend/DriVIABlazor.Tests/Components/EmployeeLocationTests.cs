using System.Security.Claims;
using Bunit;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

[TestFixture]
public class EmployeeLocationsTests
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
                builder.OpenComponent<EmployeeLocations>(0);
                builder.CloseComponent();
            }));
    }

    private static LocationDto CreateLocation(
        int id = 1,
        string name = "Horsens",
        string address = "Horsens, Denmark") =>
        new() { Id = id, Name = name, Address = address };

    private static void RegisterService(BunitContext context, FakeLocationService service)
    {
        context.Services.AddSingleton<ILocationService>(service);

        context.JSInterop
            .SetupVoid("scrollToElement", _ => true);
    }

    [Test]
    public void UnauthenticatedUser_SeesAccessRequired_AndLocationsAreNotLoaded()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("CUSTOMER", false));

        Assert.That(cut.Markup, Does.Contain("Employee Access Required"));
        Assert.That(cut.Markup, Does.Contain("You must log in as an employee"));
        Assert.That(service.GetAllCalls, Is.EqualTo(0));
    }

    [Test]
    public void CustomerUser_SeesAccessRequired_AndCannotSeeManagementPage()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("CUSTOMER", true));

        Assert.That(cut.Markup, Does.Contain("Employee Access Required"));
        Assert.That(cut.Markup, Does.Not.Contain("Rental Locations"));
        Assert.That(service.GetAllCalls, Is.EqualTo(0));
    }

    [Test]
    public void Employee_LoadsLocations_AndDisplaysLocationCountAndDetails()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            Locations =
            [
                CreateLocation(1, "Horsens", "Horsens, Denmark"),
                CreateLocation(2, "Aarhus", "Aarhus, Denmark")
            ]
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() =>
        {
            Assert.That(cut.Markup, Does.Contain("Horsens"));
            Assert.That(cut.Markup, Does.Contain("Aarhus"));
            Assert.That(cut.Markup, Does.Contain("Total Locations"));
        });

        Assert.That(service.GetAllCalls, Is.EqualTo(1));
        Assert.That(cut.Find(".dashboard-card").TextContent, Does.Contain("2"));
    }

    [Test]
    public void Employee_WithNoLocations_DisplaysEmptyMessage()
    {
        using var context = new BunitContext();
        RegisterService(context, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("No locations found.")));
    }

    [Test]
    public void LoadingFailure_DisplaysErrorMessage()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            GetAllException = new InvalidOperationException("Location service unavailable")
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Location service unavailable")));
    }

    [Test]
    public void AddLocationButton_OpensEmptyAddForm()
    {
        using var context = new BunitContext();
        RegisterService(context, new FakeLocationService());

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));

        cut.Find(".locations-heading button").Click();

        Assert.That(cut.Markup, Does.Contain("Add New Location"));
        Assert.That(cut.Find("#location-name").GetAttribute("value") ?? "", Is.Empty);
        Assert.That(cut.Find("#location-address").GetAttribute("value") ?? "", Is.Empty);
        Assert.That(cut.Markup, Does.Contain("Save Location"));
    }

    [Test]
    public void SaveLocation_WithEmptyName_ShowsValidationMessage()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));
        cut.Find(".locations-heading button").Click();

        cut.Find("#location-address").Change("Horsens, Denmark");
        cut.Find(".save-button").Click();

        Assert.That(cut.Markup, Does.Contain("Location name is required."));
        Assert.That(service.AddCalls, Is.EqualTo(0));
    }

    [Test]
    public void SaveLocation_WithEmptyAddress_ShowsValidationMessage()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));
        cut.Find(".locations-heading button").Click();

        cut.Find("#location-name").Change("Horsens");
        cut.Find(".save-button").Click();

        Assert.That(cut.Markup, Does.Contain("Location address is required."));
        Assert.That(service.AddCalls, Is.EqualTo(0));
    }

    [Test]
    public void SaveNewLocation_TrimsValues_AddsLocation_AndReloadsList()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));
        cut.Find(".locations-heading button").Click();

        cut.Find("#location-name").Change("  Horsens  ");
        cut.Find("#location-address").Change("  Horsens, Denmark  ");
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Location added successfully.")));

        Assert.That(service.AddCalls, Is.EqualTo(1));
        Assert.That(service.LastRequest?.Name, Is.EqualTo("Horsens"));
        Assert.That(service.LastRequest?.Address, Is.EqualTo("Horsens, Denmark"));
        Assert.That(service.GetAllCalls, Is.EqualTo(2));
    }

    [Test]
    public void EditLocation_LoadsExistingValues_AndUpdatesSelectedLocation()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            Locations = [CreateLocation(7, "Aarhus", "Aarhus, Denmark")]
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Aarhus")));

        cut.Find(".edit-button").Click();

        Assert.That(cut.Markup, Does.Contain("Edit Location #7"));
        Assert.That(cut.Find("#location-name").GetAttribute("value"), Is.EqualTo("Aarhus"));
        Assert.That(cut.Find("#location-address").GetAttribute("value"), Is.EqualTo("Aarhus, Denmark"));

        cut.Find("#location-name").Change("Odense");
        cut.Find("#location-address").Change("Odense, Denmark");
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Location updated successfully.")));

        Assert.That(service.UpdateCalls, Is.EqualTo(1));
        Assert.That(service.LastUpdatedId, Is.EqualTo(7));
        Assert.That(service.LastRequest?.Name, Is.EqualTo("Odense"));
        Assert.That(service.LastRequest?.Address, Is.EqualTo("Odense, Denmark"));
    }

    [Test]
    public void CloseForm_HidesFormWithoutSaving()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService();
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));
        cut.Find(".locations-heading button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Close")).Click();

        Assert.That(cut.Markup, Does.Not.Contain("Add New Location"));
        Assert.That(service.AddCalls, Is.EqualTo(0));
    }

    [Test]
    public void DeleteButton_ShowsConfirmationWithLocationDetails()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            Locations = [CreateLocation(4, "Aarhus", "Aarhus, Denmark")]
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Aarhus")));

        cut.Find(".delete-button").Click();

        Assert.That(cut.Markup, Does.Contain("Delete Location #4"));
        Assert.That(cut.Markup, Does.Contain("Are you sure you want to delete this location?"));
        Assert.That(cut.Markup, Does.Contain("Aarhus, Denmark"));
        Assert.That(cut.Markup, Does.Contain("Confirm Delete"));
    }

    [Test]
    public void GoBackFromDeleteConfirmation_DoesNotDeleteLocation()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService { Locations = [CreateLocation()] };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Horsens")));
        cut.Find(".delete-button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Go Back")).Click();

        Assert.That(cut.Markup, Does.Not.Contain("Are you sure you want to delete this location?"));
        Assert.That(service.RemoveCalls, Is.EqualTo(0));
    }

    [Test]
    public void ConfirmDelete_RemovesLocation_AndReloadsList()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService { Locations = [CreateLocation(5)] };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Horsens")));
        cut.Find(".delete-button").Click();

        cut.FindAll("button").Single(button => button.TextContent.Contains("Confirm Delete")).Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Location deleted successfully.")));

        Assert.That(service.RemoveCalls, Is.EqualTo(1));
        Assert.That(service.LastRemovedId, Is.EqualTo(5));
        Assert.That(service.GetAllCalls, Is.EqualTo(2));
    }

    [Test]
    public void AddFailure_DisplaysServiceError()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            AddException = new InvalidOperationException("Unable to add location")
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Rental Locations")));
        cut.Find(".locations-heading button").Click();
        cut.Find("#location-name").Change("Horsens");
        cut.Find("#location-address").Change("Horsens, Denmark");
        cut.Find(".save-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Unable to add location")));
    }

    [Test]
    public void DeleteFailure_DisplaysServiceError()
    {
        using var context = new BunitContext();
        var service = new FakeLocationService
        {
            Locations = [CreateLocation()],
            RemoveException = new InvalidOperationException("Location is in use")
        };
        RegisterService(context, service);

        var cut = RenderPage(context, CreatePrincipal("EMPLOYEE", true));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Horsens")));
        cut.Find(".delete-button").Click();
        cut.FindAll("button").Single(button => button.TextContent.Contains("Confirm Delete")).Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Location is in use")));
    }

    private sealed class FakeLocationService : ILocationService
    {
        public List<LocationDto> Locations { get; set; } = [];
        public Exception? GetAllException { get; set; }
        public Exception? AddException { get; set; }
        public Exception? UpdateException { get; set; }
        public Exception? RemoveException { get; set; }

        public int GetAllCalls { get; private set; }
        public int AddCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int RemoveCalls { get; private set; }
        public int LastUpdatedId { get; private set; }
        public int LastRemovedId { get; private set; }
        public LocationRequestDto? LastRequest { get; private set; }

        public Task<List<LocationDto>> GetAllAsync()
        {
            GetAllCalls++;
            if (GetAllException != null) throw GetAllException;
            return Task.FromResult(Locations);
        }

        public Task<LocationDto> GetByIdAsync(int id) =>
            Task.FromResult(Locations.Single(location => location.Id == id));

        public Task<LocationDto> AddAsync(LocationRequestDto dto)
        {
            AddCalls++;
            if (AddException != null) throw AddException;

            LastRequest = dto;
            var created = new LocationDto
            {
                Id = Locations.Count + 1,
                Name = dto.Name,
                Address = dto.Address
            };
            Locations.Add(created);
            return Task.FromResult(created);
        }

        public Task<LocationDto> UpdateAsync(int id, LocationRequestDto dto)
        {
            UpdateCalls++;
            if (UpdateException != null) throw UpdateException;

            LastUpdatedId = id;
            LastRequest = dto;
            var location = Locations.Single(item => item.Id == id);
            location.Name = dto.Name;
            location.Address = dto.Address;
            return Task.FromResult(location);
        }

        public Task RemoveAsync(int id)
        {
            RemoveCalls++;
            if (RemoveException != null) throw RemoveException;

            LastRemovedId = id;
            Locations.RemoveAll(location => location.Id == id);
            return Task.CompletedTask;
        }
    }
}

