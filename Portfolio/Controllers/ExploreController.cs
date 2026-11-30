using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

// =====================================================
// THE PUBLIC VIEWER
//
// Anybody (signed in or not) can look at a gardener's profile, courses and
// projects here. This controller only READS: it has no Create / Edit / Delete
// actions at all, so a visitor cannot change anything through it.
// The owner's edit buttons live in CoursesController / ProjectsController,
// which require a login and are scoped to the signed-in user.
// =====================================================
[AllowAnonymous] 
public class ExploreController : Controller
{
    private readonly AuthRepository _users;
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public ExploreController(
        AuthRepository users,
        CourseRepository courses,
        ProjectRepository projects)
    {
        _users = users;
        _courses = courses;
        _projects = projects;
    }

    // /Explore  -> every gardener
    [HttpGet("Explore")]
    public async Task<IActionResult> Index(string? q)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (q is { Length: > 60 }) q = q.Substring(0, 60);

        return View(new ExploreViewModel
        {
            Query = q,
            Gardeners = await _users.GetGardenersAsync(q)
        });
    }

    // /u/angelica  -> one gardener's profile, courses and projects
    [HttpGet("u/{username}")]
    public async Task<IActionResult> Portfolio(string username)
    {
        var owner = await _users.GetGardenerByUsernameAsync(username);
        if (owner is null) return NotFound();

        return View(new PortfolioViewModel
        {
            Owner = owner,
            IsOwner = IsOwner(owner),
            Courses = await _courses.GetForUserAsync(owner.UserId),
            Projects = await _projects.GetForUserAsync(owner.UserId)
        });
    }

    // /u/angelica/courses/3  -> one course and its projects
    [HttpGet("u/{username}/courses/{id:long}")]
    public async Task<IActionResult> CourseDetails(string username, long id)
    {
        var owner = await _users.GetGardenerByUsernameAsync(username);
        if (owner is null) return NotFound();

        var course = await _courses.GetByIdAsync(id);
        if (course is null || course.UserId != owner.UserId) return NotFound();

        return View(new CourseDetailsViewModel
        {
            Owner = owner,
            Course = course,
            IsOwner = IsOwner(owner),
            Projects = await _projects.GetForUserAsync(owner.UserId, course.CourseId)
        });
    }

    // /u/angelica/projects/7  -> one project with its photos and links
    [HttpGet("u/{username}/projects/{id:long}")]
    public async Task<IActionResult> ProjectDetails(string username, long id)
    {
        var owner = await _users.GetGardenerByUsernameAsync(username);
        if (owner is null) return NotFound();

        var project = await _projects.GetByIdAsync(id);
        if (project is null || project.UserId != owner.UserId) return NotFound();

        var more = (await _projects.GetForUserAsync(owner.UserId))
            .Where(p => p.ProjectId != project.ProjectId)
            .Take(3)
            .ToList();

        return View(new ProjectDetailsViewModel
        {
            Owner = owner,
            Project = project,
            More = more,
            IsOwner = IsOwner(owner)
        });
    }

    // True only when the person looking at the page IS this gardener.
    private bool IsOwner(Gardener owner) => User.GetUserId() == owner.UserId;
}
