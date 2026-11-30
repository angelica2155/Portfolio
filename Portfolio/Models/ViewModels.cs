namespace portfolio.Models;

// =====================================================
// A gardener = the PUBLIC face of a user account.
// It never contains the e-mail address or the password hash,
// so it is safe to show to visitors who are not signed in.
// =====================================================
public class Gardener
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }

    public int CourseCount { get; set; }
    public int ProjectCount { get; set; }

    public string Initial =>
        FullName.Length > 0 ? FullName.Substring(0, 1).ToUpperInvariant() : "?";
     
    public string FirstName
    {
        get
        {
            var name = FullName.Trim();
            var space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }
    }
}

// =====================================================
// Signed-in pages (the owner's own area)
// =====================================================
public class HomeViewModel
{
    public Gardener Me { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();

    public int PhotoCount => Projects.Sum(p => p.Images.Count);
}

public class ProjectsIndexViewModel
{
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public Course? SelectedCourse { get; set; }
}

public class ProfilePageViewModel
{
    public AppUser User { get; set; } = new();
    public Gardener Stats { get; set; } = new();
}

// =====================================================
// Public (read-only) viewer pages
// =====================================================
public class ExploreViewModel
{
    public List<Gardener> Gardeners { get; set; } = new();
    public string? Query { get; set; }
}

public class PortfolioViewModel
{
    public Gardener Owner { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<Project> Projects { get; set; } = new();

    // true only when the signed-in visitor IS this gardener
    public bool IsOwner { get; set; }
}

public class CourseDetailsViewModel
{
    public Gardener Owner { get; set; } = new();
    public Course Course { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public bool IsOwner { get; set; }
}

public class ProjectDetailsViewModel
{
    public Gardener Owner { get; set; } = new();
    public Project Project { get; set; } = new();
    public List<Project> More { get; set; } = new();
    public bool IsOwner { get; set; }
}

// =====================================================
// Parameters of the shared card partials
// =====================================================

// Actions = show the owner's Edit / Delete buttons (never true for visitors)
public record CourseCardVm(Course Course, string Username, bool Actions);

public record ProjectCardVm(Project Project, bool Actions);
