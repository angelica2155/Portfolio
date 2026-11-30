
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;
using Portfolio.Models;
using System.Diagnostics;

namespace Portfolio.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly CourseRepository _courses;
    private readonly AuthRepository _users;
     
    public HomeController(
        ProjectRepository projects,
        CourseRepository courses,
        AuthRepository users)
    {
        _projects = projects;
        _courses = courses;
        _users = users;
    }

    // The signed-in owner's own home page
    public async Task<IActionResult> Index()
    {
        var userId = User.RequireUserId();

        var me = await _users.GetGardenerByIdAsync(userId);

        if (me is null)
        {
            // The cookie is still valid but the account is gone
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login", "Auth");
        }

        return View(new HomeViewModel
        {
            Me = me,
            Courses = await _courses.GetForUserAsync(userId),
            Projects = await _projects.GetForUserAsync(userId)
        });
    }

    // Everybody can read the About page
    [AllowAnonymous]
    public IActionResult About()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(
            new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id ??
                    HttpContext.TraceIdentifier
            });
    }

    // Friendly pages for 404, 403, ... (see UseStatusCodePagesWithReExecute in Program.cs)
    [AllowAnonymous]
    public IActionResult Status(int code = 404)
    {
        Response.StatusCode = code;

        return View(code == 404 ? "NotFound" : "Status", code);
    }
}
