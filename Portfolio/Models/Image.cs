using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class Image
{
    public long ImageId { get; set; }
    public long ProjectId { get; set; }

    [Required]
    [StringLength(500)]
    [RegularExpression(@"^(https?://|/uploads/).+", ErrorMessage = "Must be an http(s) link or an uploaded file")]
    public string PublicUrl { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Caption { get; set; }
}
 