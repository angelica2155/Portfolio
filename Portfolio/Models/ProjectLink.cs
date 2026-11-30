using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectLink
{
    public long LinkId { get; set; }
    public long ProjectId { get; set; }

    [Required]
    [StringLength(500)]
    public string Url { get; set; } = string.Empty;

    // e.g. "YouTube", "Facebook", "Instagram", "Google Drive"
    [StringLength(60)]
    public string? Label { get; set; }
}
 