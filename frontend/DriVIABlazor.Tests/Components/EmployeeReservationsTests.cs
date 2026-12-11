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
public class EmployeeReservationsTests
{
    private static ClaimsPrincipal Principal(string role, bool authenticated = true)
    {
        var identity = authenticated
            ? new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "Test User"), new Claim(ClaimTypes.Role, role)],
                "Test")
            : new ClaimsIdentity();
        return new ClaimsPrincipal(identity);
    }

    private static IRenderedComponent<CascadingValue<Task<AuthenticationState>>> RenderPage(
        BunitContext context, ClaimsPrincipal principal)
    {
        var state = Task.FromResult(new AuthenticationState(principal));
        return context.Render<CascadingValue<Task<AuthenticationState>>>(p => p
            .Add(x => x.Value, state)
            .Add(x => x.ChildContent, builder =>
            {
                builder.OpenComponent<EmployeeReservations>(0);
                builder.CloseComponent();
            }));
    }

    private static ReservationDto Reservation(int id, string status, DateTime? pickup = null) =>
        new()
        {
            Id = id,
            CustomerId = 20 + id,
            VehicleId = 100 + id,
            VehicleModel = $"Vehicle {id}",
            LocationId = 1,
            LocationName = "Horsens",
            PickupDate = pickup ?? DateTime.Now.AddDays(-1),
            ReturnDate = DateTime.Now.AddDays(3),
            Status = status,
            TotalPrice = 500 + id
        };

    [Test]
    public void UnauthenticatedUser_CannotAccessReservations()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService();
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE", false));

        Assert.That(cut.Markup, Does.Contain("You must"));
        Assert.That(service.GetAllCalls, Is.Zero);
    }

    [Test]
    public void Customer_CannotAccessEmployeeReservations()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService();
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("CUSTOMER"));

        Assert.That(cut.Markup, Does.Contain("log in as an employee"));
        Assert.That(service.GetAllCalls, Is.Zero);
    }

    [Test]
    public void Employee_LoadsReservationsAndDisplaysStatusCounts()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService
        {
            Reservations =
            [
                Reservation(1, "PENDING"),
                Reservation(2, "APPROVED"),
                Reservation(3, "ACTIVE"),
                Reservation(4, "COMPLETED")
            ]
        };
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));

        cut.WaitForAssertion(() =>
        {
            Assert.That(cut.Markup, Does.Contain("Reservation Management"));
            Assert.That(cut.Markup, Does.Contain("Vehicle 1"));
            Assert.That(cut.Markup, Does.Contain("Total Reservations"));
            Assert.That(cut.Markup, Does.Contain("Pending Approval"));
            Assert.That(cut.Markup, Does.Contain("Approved"));
            Assert.That(cut.Markup, Does.Contain("Active Rentals"));
        });
        Assert.That(service.GetAllCalls, Is.EqualTo(1));
    }

    [Test]
    public void Employee_WithNoReservations_ShowsEmptyState()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IReservationService>(new FakeReservationService());

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("No reservations yet")));
    }

    [Test]
    public void LoadingFailure_ShowsErrorMessage()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IReservationService>(new FakeReservationService
        {
            GetAllException = new InvalidOperationException("Reservation service unavailable")
        });

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Reservation service unavailable")));
    }

    [Test]
    public void StatusFilter_ShowsOnlyMatchingReservations()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IReservationService>(new FakeReservationService
        {
            Reservations = [Reservation(1, "PENDING"), Reservation(2, "APPROVED")]
        });

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Vehicle 1")));

        cut.Find("#statusFilter").Change("APPROVED");

        Assert.That(cut.Markup, Does.Contain("Vehicle 2"));
        Assert.That(cut.Markup, Does.Not.Contain("Vehicle 1"));
        Assert.That(cut.Markup, Does.Contain("1 reservations found"));
    }

    [Test]
    public void PendingReservation_CanBeApproved()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService { Reservations = [Reservation(8, "PENDING")] };
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Approve")));

        cut.Find(".approve-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Reservation #8 approved.")));
        Assert.That(service.ApprovedIds, Does.Contain(8));
        Assert.That(service.GetAllCalls, Is.EqualTo(2));
    }

    [Test]
    public void ApprovedReservationWithPickupDue_CanBePickedUp()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService
        {
            Reservations = [Reservation(9, "APPROVED", DateTime.Now.AddMinutes(-1))]
        };
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Picked up")));

        cut.Find(".pickup-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Reservation #9: car picked up.")));
        Assert.That(service.PickedUpIds, Does.Contain(9));
    }

    [Test]
    public void ApprovedReservationWithFuturePickup_DoesNotShowPickupButton()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IReservationService>(new FakeReservationService
        {
            Reservations = [Reservation(10, "APPROVED", DateTime.Now.AddDays(1))]
        });

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Waiting for vehicle pickup").Or.Contain("Pickup from")));
        Assert.That(cut.FindAll(".pickup-button"), Is.Empty);
        Assert.That(cut.Markup, Does.Contain("Pickup from"));
    }

    [Test]
    public void ActiveReservation_CanBeReturned()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService { Reservations = [Reservation(11, "ACTIVE")] };
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Returned")));

        cut.Find(".return-button").Click();

        cut.WaitForAssertion(() =>
            Assert.That(cut.Markup, Does.Contain("Reservation #11: car returned.")));
        Assert.That(service.ReturnedIds, Does.Contain(11));
    }

    [Test]
    public void ApproveFailure_ShowsActionError()
    {
        using var ctx = new BunitContext();
        var service = new FakeReservationService
        {
            Reservations = [Reservation(12, "PENDING")],
            ApproveException = new InvalidOperationException("Approval failed")
        };
        ctx.Services.AddSingleton<IReservationService>(service);

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));
        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Approve")));
        cut.Find(".approve-button").Click();

        cut.WaitForAssertion(() => Assert.That(cut.Markup, Does.Contain("Approval failed")));
        Assert.That(cut.Markup, Does.Contain("alert-danger"));
    }

    [Test]
    public void ReservationCard_DisplaysCustomerDatesAndPrice()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IReservationService>(new FakeReservationService
        {
            Reservations = [Reservation(15, "COMPLETED")]
        });

        var cut = RenderPage(ctx, Principal("EMPLOYEE"));

        cut.WaitForAssertion(() =>
        {
            Assert.That(cut.Markup, Does.Contain("Customer ID"));
            Assert.That(cut.Markup, Does.Contain("Pickup"));
            Assert.That(cut.Markup, Does.Contain("Return"));
            Assert.That(cut.Markup, Does.Contain("Total Price"));
            Assert.That(cut.Markup, Does.Contain("515 DKK"));
            Assert.That(cut.Markup, Does.Contain("No further action required"));
        });
    }

    private sealed class FakeReservationService : IReservationService
    {
        public List<ReservationDto> Reservations { get; set; } = [];
        public Exception? GetAllException { get; set; }
        public Exception? ApproveException { get; set; }
        public Exception? PickupException { get; set; }
        public Exception? ReturnException { get; set; }
        public int GetAllCalls { get; private set; }
        public List<int> ApprovedIds { get; } = [];
        public List<int> PickedUpIds { get; } = [];
        public List<int> ReturnedIds { get; } = [];

        public Task<List<ReservationDto>> GetAllAsync()
        {
            GetAllCalls++;
            if (GetAllException != null) throw GetAllException;
            return Task.FromResult(Reservations);
        }

        public Task<List<ReservationDto>> GetForCustomerAsync() =>
            Task.FromResult(Reservations);

        public Task<ReservationDto> CreateAsync(CreateReservationDto dto) =>
            throw new NotImplementedException();

        public Task<ReservationDto> UpdateAsync(int id, UpdateReservationDto dto) =>
            throw new NotImplementedException();

        public Task<ReservationDto> CancelAsync(int id) => Task.FromResult(Reservations.FirstOrDefault(r => r.Id == id) ?? new ReservationDto { Id = id });

        public Task<ReservationDto> ApproveAsync(int id)
        {
            if (ApproveException != null) throw ApproveException;
            ApprovedIds.Add(id);
            return Task.FromResult(Reservations.FirstOrDefault(r => r.Id == id) ?? new ReservationDto { Id = id });
        }

        public Task<ReservationDto> PickupAsync(int id)
        {
            if (PickupException != null) throw PickupException;
            PickedUpIds.Add(id);
            return Task.FromResult(Reservations.FirstOrDefault(r => r.Id == id) ?? new ReservationDto { Id = id });
        }

        public Task<ReservationDto> ReturnAsync(int id)
        {
            if (ReturnException != null) throw ReturnException;
            ReturnedIds.Add(id);
            return Task.FromResult(Reservations.FirstOrDefault(r => r.Id == id) ?? new ReservationDto { Id = id });
        }
    }
}
