using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using SchoolSafetyManagementSystem.Models;
using SchoolSafetyManagementSystem.Services;
using SchoolSafetyManagementSystem.ViewModels;

namespace SchoolSafetyManagementSystem.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;
    private readonly IRabbitMqOtpPublisher _otpPublisher;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IMemoryCache cache,
        IRabbitMqOtpPublisher otpPublisher,
        IEmailSender emailSender,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _cache = cache;
        _otpPublisher = otpPublisher;
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>
    /// Renders the login page.
    /// </summary>
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    /// <summary>
    /// Validates credentials, generates a one-time code, and redirects to OTP verification.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel viewModel, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var user = await _userManager.FindByEmailAsync(viewModel.Email);
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await _signInManager.CheckPasswordSignInAsync(user, viewModel.Password, lockoutOnFailure: false);

        if (result.Succeeded)
        {
            var challengeId = Guid.NewGuid().ToString("N");
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var challenge = new OtpChallenge(
                user!.Email!,
                code,
                viewModel.RememberMe,
                Url.IsLocalUrl(returnUrl) ? returnUrl : null,
                DateTime.UtcNow.AddMinutes(5));

            _cache.Set($"otp:{challengeId}", challenge, TimeSpan.FromMinutes(5));
            try
            {
                await _otpPublisher.PublishAsync(challenge.Email, code);
                await _emailSender.SendOtpAsync(challenge.Email, code);
            }
            catch (Exception exception)
            {
                _cache.Remove($"otp:{challengeId}");
                _logger.LogError(exception, "Unable to deliver the login verification code to {Email}.", challenge.Email);
                ModelState.AddModelError(string.Empty, "We could not send the verification email. Check the email service configuration and try again.");
                return View(viewModel);
            }

            return RedirectToAction(nameof(VerifyOtp), new { challengeId });
        }

        ModelState.AddModelError(string.Empty, "Invalid email address or password.");
        return View(viewModel);
    }

    /// <summary>
    /// Renders the OTP verification page for the given challenge session.
    /// </summary>
    [AllowAnonymous]
    public IActionResult VerifyOtp(string challengeId)
    {
        if (!_cache.TryGetValue<OtpChallenge>($"otp:{challengeId}", out var challenge) || challenge is null)
        {
            TempData["ErrorMessage"] = "The verification request has expired. Please log in again.";
            return RedirectToAction(nameof(Login));
        }

        return View(new OtpVerificationViewModel
        {
            ChallengeId = challengeId
        });
    }

    /// <summary>
    /// Validates the submitted OTP code and signs the user in on success.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(OtpVerificationViewModel viewModel)
    {
        if (!_cache.TryGetValue<OtpChallenge>($"otp:{viewModel.ChallengeId}", out var challenge) || challenge is null)
        {
            ModelState.AddModelError(string.Empty, "The verification request has expired. Please log in again.");
            return View(viewModel);
        }

        if (!ModelState.IsValid || !string.Equals(viewModel.Code, challenge.Code, StringComparison.Ordinal))
        {
            if (ModelState.IsValid)
            {
                ModelState.AddModelError(nameof(viewModel.Code), "The verification code is incorrect.");
            }

            return View(viewModel);
        }

        var user = await _userManager.FindByEmailAsync(challenge.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "The account could not be found.");
            return View(viewModel);
        }

        _cache.Remove($"otp:{viewModel.ChallengeId}");
        await _signInManager.SignInAsync(user, challenge.RememberMe);

        return !string.IsNullOrWhiteSpace(challenge.ReturnUrl)
            ? Redirect(challenge.ReturnUrl)
            : RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Signs the current user out and redirects to the home page.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Returns the access denied page when a user lacks the required role.
    /// </summary>
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
