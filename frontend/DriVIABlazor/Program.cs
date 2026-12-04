using Microsoft.AspNetCore.Components.Authorization;
using DriVIABlazor.Components;
using DriVIABlazor.Services;
using DriVIABlazor.Auth;
using DriVIABlazor.Dtos;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// One HttpClient pointing at Tier 2 (the Java REST API). The address is in appsettings.json.
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.Configuration["JavaApi:BaseUrl"]
                          ?? throw new InvalidOperationException("Java API URL is missing."))
});

builder.Services.AddScoped<IVehicleService, HttpVehicleService>();
builder.Services.AddScoped<ILocationService, HttpLocationService>();
builder.Services.AddScoped<IReservationService, HttpReservationService>();
builder.Services.AddScoped<IUserService, HttpUserService>();

// Login state: SimpleAuthProvider keeps the user in sessionStorage
builder.Services.AddScoped<AuthenticationStateProvider, SimpleAuthProvider>();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapGet("/vehicle-images/{id:int}", async (int id, IVehicleService vehicleService) =>
{
    VehicleImageDto? image = await vehicleService.GetImageAsync(id);

    return image == null
        ? Results.NotFound()
        : Results.File(image.Data, image.ContentType);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
