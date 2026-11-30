using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

// The OWNER's own projects. Everything here is scoped to the signed-in user:
// you can only add projects to your own courses, and only change or delete
// your own projects. (Visitors look at projects through ExploreController, read-only.)
[Authorize]
public class ProjectsController : Controller
{
    // 10 photos x 10 MB + form fields
    private const long MaxRequestBytes = 110L * 1024 * 1024;

    private readonly ProjectRepository _projects; 
    private readonly CourseRepository _courses;
    private readonly ImageStorage _images;
    private readonly ILogger<ProjectsController> _log;
    private readonly IWebHostEnvironment _env;

    public ProjectsController(
        ProjectRepository projects,
        CourseRepository courses,
        ImageStorage images,
        ILogger<ProjectsController> log,
        IWebHostEnvironment env)
    {
        _log = log;
        _env = env;
        _projects = projects;
        _courses = courses;
        _images = images;
    }

    private long UserId => User.RequireUserId();

    public async Task<IActionResult> Index(long? courseId)
    {
        var courses = await _courses.GetForUserAsync(UserId);

        Course? selected = null;
        if (courseId.HasValue)
        {
            selected = courses.FirstOrDefault(c => c.CourseId == courseId.Value);
            if (selected is null) return NotFound();
        }

        return View(new ProjectsIndexViewModel
        {
            Courses = courses,
            SelectedCourse = selected,
            Projects = await _projects.GetForUserAsync(UserId, courseId)
        });
    }

    public async Task<IActionResult> Create(long? courseId)
    {
        if (!await LoadCourses(courseId))
        {
            TempData["Error"] = "Add a course first: every project grows inside a course.";
            return RedirectToAction("Create", "Courses");
        }

        return View(new Project { CourseId = courseId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create(Project project, List<IFormFile>? imageFiles)
    {
        if (!ModelState.IsValid) { await LoadCourses(project.CourseId); return View(project); }

        var uploaded = new List<string>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            await _projects.AddAsync(project, imageUrls, links, UserId);

            TempData["Success"] = $"\"{project.Title.Trim()}\" is now part of your garden.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            ModelState.AddModelError("", FriendlyMessage(ex));
            await LoadCourses(project.CourseId);
            return View(project);
        }
    }

    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project is null || project.UserId != UserId) return NotFound();

        project.LinksText = string.Join(Environment.NewLine, project.Links.Select(l => l.Url));
        await LoadCourses(project.CourseId);
        return View(project);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Edit(long id, Project project, List<IFormFile>? imageFiles)
    {
        if (id != project.ProjectId) return BadRequest();

        // Somebody else's project (or one that does not exist): behave as if it is not there.
        var existing = await _projects.GetByIdAsync(id);
        if (existing is null || existing.UserId != UserId) return NotFound();

        if (!ModelState.IsValid) { await ReloadForEdit(project); return View(project); }

        var uploaded = new List<string>();
        try
        {
            project.VideoUrl = NormalizeVideoUrl(project.VideoUrl);
            var links = ParseLinks(project.LinksText);

            uploaded = await _images.SaveAsync(imageFiles);

            var imageUrls = SplitLines(project.ImageUrls);
            imageUrls.InsertRange(0, uploaded);

            var removed = await _projects.UpdateAsync(
                project, imageUrls, project.RemoveImageIds ?? new List<long>(), links, UserId);

            // Database is updated, now it is safe to delete the old files
            _images.Delete(removed);

            TempData["Success"] = $"\"{project.Title.Trim()}\" was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _images.Delete(uploaded);
            ModelState.AddModelError("", FriendlyMessage(ex));
            await ReloadForEdit(project);
            return View(project);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project is null || project.UserId != UserId) return NotFound();

        if (await _projects.DeleteAsync(id, UserId))
        {
            _images.Delete(project.Images.Select(i => i.PublicUrl));
            TempData["Success"] = $"\"{project.Title}\" was removed.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Old links to /Projects/Details/5 still work (for visitors too): they land on the public project page.
    [AllowAnonymous]
    public async Task<IActionResult> Details(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project is null) return NotFound();

        return RedirectToAction("ProjectDetails", "Explore",
            new { username = project.OwnerUsername, id = project.ProjectId });
    }

    // Fills the "Course" drop-down with the user's OWN courses.
    // Returns false when the user has no course yet.
    private async Task<bool> LoadCourses(long? selected = null)
    {
        var courses = await _courses.GetForUserAsync(UserId);

        ViewBag.Courses = courses
            .Select(c => new SelectListItem(
                $"{c.Code} · {c.Name}",
                c.CourseId.ToString(),
                c.CourseId == selected))
            .ToList();

        return courses.Count > 0;
    }

    // Re-show the Edit form after an error: the existing photos are not posted back.
    private async Task ReloadForEdit(Project project)
    {
        project.Images = (await _projects.GetByIdAsync(project.ProjectId))?.Images ?? new();
        await LoadCourses(project.CourseId);
    }

    private string FriendlyMessage(Exception ex)
    {
        if (ex is ArgumentException || ex is InvalidOperationException)
            return ex.Message;

        _log.LogError(ex, "Saving project failed");

        var msg = "Something went wrong while saving the project. Please try again.";
        // While developing, show the real reason on the page
        if (_env.IsDevelopment())
            msg += " (" + ex.GetType().Name + ": " + ex.Message + ")";
        return msg;
    }

    // "youtube.com/watch?v=..." -> "https://youtube.com/watch?v=..."
    private static string? NormalizeVideoUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!LinkHelper.TryNormalize(raw, out var url))
            throw new ArgumentException("The YouTube link is not a valid web address.");
        return url;
    }

    private static List<string> ParseLinks(string? text)
    {
        var result = new List<string>();
        foreach (var line in SplitLines(text))
        {
            if (!LinkHelper.TryNormalize(line, out var url))
                throw new ArgumentException($"\"{line}\" is not a valid link. Use a full address such as https://www.facebook.com/yourpage");

            if (!result.Contains(url, StringComparer.OrdinalIgnoreCase))
                result.Add(url);
        }
        return result;
    }

    private static List<string> SplitLines(string? text) =>
        (text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
}
