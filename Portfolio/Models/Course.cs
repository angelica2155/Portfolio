using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace portfolio.Models;

public class Course
{
    public long CourseId { get; set; }

    // The user who owns this course. It is always set on the server
    // from the signed-in account and is never read from a posted form,
    // so nobody can hand a course to someone else (or steal one).
    [BindNever]
    public long UserId { get; set; }

    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Use letters and numbers only (no spaces)")]
    public string Code { get; set; } = string.Empty; 

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Semester { get; set; }

    [StringLength(20)]
    [Display(Name = "Academic Year")]
    public string? AcademicYear { get; set; }

    public string? Description { get; set; }

    // Display only
    [BindNever]
    public int ProjectCount { get; set; }
}
