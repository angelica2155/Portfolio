using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace portfolio.Models;

public class Project
{
    public long ProjectId { get; set; }

    [Required]
    [Display(Name = "Course")]
    public long CourseId { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Completed On")]
    public DateTime? CompletedDate { get; set; } 

    [StringLength(500)]
    [RegularExpression(@"^(https?:\/\/)?((www|m)\.)?(youtube\.com\/(watch\?v=|shorts\/)|youtu\.be\/)[A-Za-z0-9_-]{11}",
        ErrorMessage = "Enter a valid YouTube link")]
    [Display(Name = "YouTube Video URL")]
    public string? VideoUrl { get; set; }

    // ---- Display only (filled from the database, never posted by a form) ----

    [BindNever] public string CourseCode { get; set; } = string.Empty;
    [BindNever] public string CourseName { get; set; } = string.Empty;

    // The user who owns the project (= the owner of its course)
    [BindNever] public long UserId { get; set; }
    [BindNever] public string OwnerUsername { get; set; } = string.Empty;
    [BindNever] public string OwnerFullName { get; set; } = string.Empty;

    [BindNever] public List<Image> Images { get; set; } = new();
    [BindNever] public List<ProjectLink> Links { get; set; } = new();

    // ---- Form input ----

    [Display(Name = "Or paste image URLs (one per line)")]
    public string? ImageUrls { get; set; }

    [Display(Name = "Links (one per line)")]
    public string? LinksText { get; set; }

    // Ids of existing images the user ticked "Remove" on (Edit page)
    public List<long>? RemoveImageIds { get; set; }
}
