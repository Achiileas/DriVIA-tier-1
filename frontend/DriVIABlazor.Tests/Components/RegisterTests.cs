using Bunit;
using DriVIABlazor.Components.Pages;
using DriVIABlazor.Dtos;
using DriVIABlazor.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Test.Components;

public class RegisterTests
{
    private Bunit.BunitContext _context = null!;
    private FakeUserService _userService = null!;
    private IRenderedComponent<Register> _cut = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new Bunit.BunitContext();
        _userService = new FakeUserService();
        _context.Services.AddSingleton<IUserService>(_userService);
        _cut = _context.Render<Register>();
    }

    [TearDown]
    public void TearDown()
    {
        _cut?.Dispose();
        _context.Dispose();
    }

    private void EnterValidDetails()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("alex@example.com");
        _cut.Find("#phone").Change("+4512345678");
        _cut.Find("#password").Change("secret123");
        _cut.Find("#confirm-password").Change("secret123");
    }

    [Test]
    public void RegisterPage_RendersRegistrationForm()
    {
        Assert.That(_cut.Markup, Does.Contain("Create account"));
        Assert.That(_cut.Find("#name"), Is.Not.Null);
        Assert.That(_cut.Find("#email"), Is.Not.Null);
        Assert.That(_cut.Find("#phone"), Is.Not.Null);
        Assert.That(_cut.Find("#password"), Is.Not.Null);
        Assert.That(_cut.Find("#confirm-password"), Is.Not.Null);
    }

    [Test]
    public async Task Submit_WithEmptyName_ShowsValidationMessage()
    {
        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Please enter your name."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithInvalidEmail_ShowsValidationMessage()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("not-an-email");
        _cut.Find("#phone").Change("+4512345678");
        _cut.Find("#password").Change("secret123");
        _cut.Find("#confirm-password").Change("secret123");

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Please enter a valid email."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithEmptyPhone_ShowsValidationMessage()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("alex@example.com");
        _cut.Find("#password").Change("secret123");
        _cut.Find("#confirm-password").Change("secret123");

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Please enter your phone number."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithEmptyPassword_ShowsValidationMessage()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("alex@example.com");
        _cut.Find("#phone").Change("+4512345678");

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Please enter a password."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithPasswordShorterThanSixCharacters_ShowsValidationMessage()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("alex@example.com");
        _cut.Find("#phone").Change("+4512345678");
        _cut.Find("#password").Change("12345");
        _cut.Find("#confirm-password").Change("12345");

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Password must contain at least 6 characters."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WhenPasswordsDoNotMatch_ShowsValidationMessage()
    {
        _cut.Find("#name").Change("Alex Johnson");
        _cut.Find("#email").Change("alex@example.com");
        _cut.Find("#phone").Change("+4512345678");
        _cut.Find("#password").Change("secret123");
        _cut.Find("#confirm-password").Change("different123");

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Passwords do not match."));
        Assert.That(_userService.CallCount, Is.EqualTo(0));
    }

    [Test]
    public async Task Submit_WithValidDetails_CallsServiceAndShowsSuccess()
    {
        EnterValidDetails();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_userService.CallCount, Is.EqualTo(1));
        Assert.That(_userService.LastRequest, Is.Not.Null);
        Assert.That(_userService.LastRequest!.Name, Is.EqualTo("Alex Johnson"));
        Assert.That(_userService.LastRequest.Email, Is.EqualTo("alex@example.com"));
        Assert.That(_userService.LastRequest.PhoneNumber, Is.EqualTo("+4512345678"));
        Assert.That(_userService.LastRequest.Password, Is.EqualTo("secret123"));
        Assert.That(_cut.Markup, Does.Contain("Account created successfully!"));
        Assert.That(_cut.Markup, Does.Contain("Log in now"));
    }

    [Test]
    public async Task Submit_AfterSuccessfulRegistration_ClearsFormFields()
    {
        EnterValidDetails();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Find("#name").GetAttribute("value"), Is.Empty);
        Assert.That(_cut.Find("#email").GetAttribute("value"), Is.Empty);
        Assert.That(_cut.Find("#phone").GetAttribute("value"), Is.Empty);
        Assert.That(_cut.Find("#password").GetAttribute("value"), Is.Empty);
        Assert.That(_cut.Find("#confirm-password").GetAttribute("value"), Is.Empty);
    }

    [Test]
    public async Task Submit_WhenServiceThrows_ShowsServiceError()
    {
        _userService.ExceptionToThrow = new InvalidOperationException("Email is already registered.");
        EnterValidDetails();

        await _cut.Find(".login-submit").ClickAsync();

        Assert.That(_cut.Markup, Does.Contain("Email is already registered."));
        Assert.That(_cut.Markup, Does.Not.Contain("Account created successfully!"));
        Assert.That(_userService.CallCount, Is.EqualTo(1));
    }

    [Test]
    public void PasswordToggle_ClickingShow_RevealsBothPasswordFields()
    {
        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("password"));
        Assert.That(_cut.Find("#confirm-password").GetAttribute("type"), Is.EqualTo("password"));

        _cut.Find(".password-toggle").Click();

        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("text"));
        Assert.That(_cut.Find("#confirm-password").GetAttribute("type"), Is.EqualTo("text"));
        Assert.That(_cut.Find(".password-toggle").TextContent, Does.Contain("Hide"));
    }

    [Test]
    public void PasswordToggle_ClickingHide_HidesBothPasswordFields()
    {
        _cut.Find(".password-toggle").Click();
        _cut.Find(".password-toggle").Click();

        Assert.That(_cut.Find("#password").GetAttribute("type"), Is.EqualTo("password"));
        Assert.That(_cut.Find("#confirm-password").GetAttribute("type"), Is.EqualTo("password"));
        Assert.That(_cut.Find(".password-toggle").TextContent, Does.Contain("Show"));
    }

    private sealed class FakeUserService : IUserService
    {
        public int CallCount { get; private set; }
        public RegisterRequest? LastRequest { get; private set; }
        public Exception? ExceptionToThrow { get; set; }

        public Task<UserDto> RegisterAsync(RegisterRequest request)
        {
            CallCount++;
            LastRequest = request;

            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            // The component does not use the returned UserDto.
            return Task.FromResult<UserDto>(null!);
        }
    }
}
