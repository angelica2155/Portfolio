
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using System.Security.Claims;

namespace Portfolio.Controllers;

public class AuthController : Controller
{
    private readonly AuthRepository _users;
    private readonly PasswordHasher<AppUser> _hasher;

    public AuthController(
        AuthRepository users,
        PasswordHasher<AppUser> hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    // =====================================
    // LOGIN
    // =====================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.ReturnUrl = returnUrl;

        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.GetByLoginAsync(model.Username);

        if (user == null)
        {
            ModelState.AddModelError(
                "",
                "Invalid username or password.");

            return View(model);
        }

        var result = _hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            model.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(
                "",
                "Invalid username or password.");

            return View(model);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash =
                _hasher.HashPassword(user, model.Password);
        }

        await SignInUser(user, model.RememberMe);

        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // =====================================
    // REGISTER
    // =====================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (await _users.UsernameExistsAsync(model.Username))
        {
            ModelState.AddModelError(
                nameof(model.Username),
                "Username is already taken.");

            return View(model);
        }

        if (await _users.EmailExistsAsync(model.Email))
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "Email is already registered.");

            return View(model);
        }

        var user = new AppUser
        {
            Username = model.Username.Trim(),
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim()
        };

        user.PasswordHash = _hasher.HashPassword(
            user,
            model.Password);

        try
        {
            user.UserId = await _users.CreateAsync(user);
        }
        catch (PostgresException ex)
            when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(
                "",
                "Username or email is already registered.");

            return View(model);
        }

        await SignInUser(user, false);

        return RedirectToAction("Index", "Home");
    }

    // =====================================
    // PROFILE
    // =====================================

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetByIdAsync(GetUserId());

        if (user == null)
            return NotFound();

        return View(new ProfilePageViewModel
        {
            User = user,
            Stats = await _users.GetGardenerByIdAsync(user.UserId) ?? new Gardener
            {
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName
            }
        });
    }

    // =====================================
    // EDIT PROFILE
    // =====================================

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var user = await _users.GetByIdAsync(GetUserId());

        if (user == null)
            return NotFound();

        var model = new EditProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? "",
            Bio = user.Bio,
            ProfileImageUrl = user.ProfileImageUrl
        };

        return View("Edit", model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(
        EditProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Edit", model);

        var id = GetUserId();

        if (await _users.EmailExistsAsync(model.Email, id))
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "Email is already being used.");

            return View("Edit", model);
        }

        if (!string.IsNullOrWhiteSpace(model.ProfileImageUrl))
        {
            if (!Uri.TryCreate(
                    model.ProfileImageUrl,
                    UriKind.Absolute,
                    out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                ModelState.AddModelError(
                    nameof(model.ProfileImageUrl),
                    "Enter a valid image URL.");

                return View("Edit", model);
            }
        }

        var user = await _users.GetByIdAsync(id);

        if (user == null)
            return NotFound();

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.Bio = model.Bio;
        user.ProfileImageUrl = model.ProfileImageUrl;

        try
        {
            await _users.UpdateProfileAsync(user);
        }
        catch (PostgresException ex)
            when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "Email is already being used.");

            return View("Edit", model);
        }

        await SignInUser(user, true);

        TempData["Success"] =
            "Your profile was successfully updated.";

        return RedirectToAction(nameof(Profile));
    }

    // =====================================
    // LOGOUT
    // =====================================

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction(nameof(Login));
    }

    // =====================================
    // AUTHENTICATION HELPER
    // =====================================

    private async Task SignInUser(
        AppUser user,
        bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(
                ClaimTypes.NameIdentifier,
                user.UserId.ToString()),

            new(
                ClaimTypes.Name,
                user.Username),

            new(
                ClaimTypes.GivenName,
                user.FullName)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = rememberMe,

                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(
                    rememberMe ? 14 : 1),
                 
                AllowRefresh = true
            });
    }

    private long GetUserId()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!long.TryParse(userId, out var id))
            throw new UnauthorizedAccessException();

        return id;
    }
}
  