using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;

namespace Portfolio.Controllers;

// The OWNER's own courses. Everything here is scoped to the signed-in user:
// you can only see, add, change and delete your own courses.
// (Visitors look at courses through ExploreController, read-only.)
[Authorize]
public class CoursesController : Controller
{
    private readonly CourseRepository _courses; 
    public CoursesController(CourseRepository courses) => _courses = courses;

    private long UserId => User.RequireUserId();

    public async Task<IActionResult> Index() =>
        View(await _courses.GetForUserAsync(UserId));

    public IActionResult Create() => View(new Course());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!ModelState.IsValid) return View(course);

        course.Code = course.Code.Trim().ToUpperInvariant();

        try
        {
            await _courses.AddAsync(course, UserId);
            TempData["Success"] = $"{course.Code} was planted in your garden.";
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(nameof(Course.Code), "You already have a course with this code.");
            return View(course);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(course);
        }
    }

    public async Task<IActionResult> Edit(long id)
    {
        var course = await _courses.GetOwnedAsync(id, UserId);
        return course is null ? NotFound() : View(course);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, Course course)
    {
        if (id != course.CourseId) return BadRequest();
        if (!ModelState.IsValid) return View(course);

        course.Code = course.Code.Trim().ToUpperInvariant();

        try
        {
            if (!await _courses.UpdateAsync(course, UserId)) return NotFound();

            TempData["Success"] = $"{course.Code} was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(nameof(Course.Code), "You already have a course with this code.");
            return View(course);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(course);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            if (!await _courses.DeleteAsync(id, UserId)) return NotFound();

            TempData["Success"] = "The course was removed from your garden.";
        }
        catch (PostgresException ex) when (ex.SqlState == "23503")
        {
            // foreign-key violation: the course still has projects
            TempData["Error"] = "This course still has projects. Delete or move its projects first.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Cannot delete this course. " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
