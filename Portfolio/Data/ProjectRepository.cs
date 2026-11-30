using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
        => _dataSource = dataSource;

    // =====================================================
    // READING
    // =====================================================

    // A project belongs to the user who owns its course.
    private const string SelectSql = @"
        SELECT
            p.project_id, 
            p.course_id,
            p.title,
            p.description,
            p.completed_date,
            p.video_url,
            c.code,
            c.name,
            c.user_id,
            u.username,
            u.full_name
        FROM portfolio.project p
        JOIN portfolio.course c
            ON c.course_id = p.course_id
        JOIN portfolio.app_user u
            ON u.user_id = c.user_id";

    private const string OrderSql =
        " ORDER BY p.completed_date DESC NULLS LAST, p.project_id DESC";

    private static Project ReadProject(NpgsqlDataReader r) => new()
    {
        ProjectId = r.GetInt64(0),
        CourseId = r.GetInt64(1),
        Title = r.GetString(2),
        Description = r.IsDBNull(3) ? null : r.GetString(3),
        CompletedDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
        VideoUrl = r.IsDBNull(5) ? null : r.GetString(5),
        CourseCode = r.GetString(6),
        CourseName = r.GetString(7),
        UserId = r.GetInt64(8),
        OwnerUsername = r.GetString(9),
        OwnerFullName = r.GetString(10)
    };

    // All the projects of ONE user, newest first
    // (optionally only the ones of one course).
    public async Task<List<Project>> GetForUserAsync(long userId, long? courseId = null)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();

        var sql = SelectSql + " WHERE c.user_id = @uid";
        if (courseId.HasValue) sql += " AND p.course_id = @cid";
        sql += OrderSql;

        var items = new List<Project>();

        await using (var cmd = new NpgsqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("uid", userId);
            if (courseId.HasValue) cmd.Parameters.AddWithValue("cid", courseId.Value);

            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) items.Add(ReadProject(r));
        }

        await LoadChildrenAsync(conn, items);
        return items;
    }

    // One project (any owner). The caller decides who may see / change it.
    public async Task<Project?> GetByIdAsync(long id)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();

        Project? project;

        await using (var cmd = new NpgsqlCommand(SelectSql + " WHERE p.project_id = @id", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            await using var r = await cmd.ExecuteReaderAsync();
            project = await r.ReadAsync() ? ReadProject(r) : null;
        }

        if (project is not null)
            await LoadChildrenAsync(conn, new List<Project> { project });

        return project;
    }

    // Loads the photos and links of many projects with just two queries.
    private static async Task LoadChildrenAsync(NpgsqlConnection conn, List<Project> items)
    {
        if (items.Count == 0) return;

        var byId = items.ToDictionary(p => p.ProjectId);
        var ids = byId.Keys.ToArray();

        await using (var cmd = new NpgsqlCommand(@"
            SELECT image_id, project_id, public_url, caption
            FROM portfolio.image
            WHERE project_id = ANY(@ids)
            ORDER BY image_id", conn))
        {
            cmd.Parameters.AddWithValue("ids", ids);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var projectId = r.GetInt64(1);
                if (!byId.TryGetValue(projectId, out var owner)) continue;

                owner.Images.Add(new Image
                {
                    ImageId = r.GetInt64(0),
                    ProjectId = projectId,
                    PublicUrl = r.GetString(2),
                    Caption = r.IsDBNull(3) ? null : r.GetString(3)
                });
            }
        }

        await using (var cmd = new NpgsqlCommand(@"
            SELECT link_id, project_id, url, label
            FROM portfolio.project_link
            WHERE project_id = ANY(@ids)
            ORDER BY link_id", conn))
        {
            cmd.Parameters.AddWithValue("ids", ids);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var projectId = r.GetInt64(1);
                if (!byId.TryGetValue(projectId, out var owner)) continue;

                owner.Links.Add(new ProjectLink
                {
                    LinkId = r.GetInt64(0),
                    ProjectId = projectId,
                    Url = r.GetString(2),
                    Label = r.IsDBNull(3) ? null : r.GetString(3)
                });
            }
        }
    }

    // =====================================================
    // WRITING (always on behalf of the signed-in owner)
    // =====================================================

    // ADD NEW PROJECT
    public Task AddAsync(
        Project p,
        List<string> newImageUrls,
        List<string> linkUrls,
        long userId)
        => SaveAsync(p, newImageUrls, new List<long>(), linkUrls, userId, false);

    // UPDATE EXISTING PROJECT
    // Returns the URLs of images that were removed (so their files can be deleted)
    public Task<List<string>> UpdateAsync(
        Project p,
        List<string> newImageUrls,
        List<long> removeImageIds,
        List<string> linkUrls,
        long userId)
        => SaveAsync(p, newImageUrls, removeImageIds, linkUrls, userId, true);

    private static bool IsValidImageUrl(string x)
    {
        // Files uploaded through the site
        if (x.StartsWith("/uploads/", StringComparison.Ordinal) &&
            x.Length > "/uploads/".Length &&
            !x.Contains("..") && !x.Contains('\\'))
        {
            return true;
        }

        return Uri.TryCreate(x, UriKind.Absolute, out var u) &&
               (u.Scheme == Uri.UriSchemeHttp ||
                u.Scheme == Uri.UriSchemeHttps);
    }

    // SAVE PROJECT, IMAGES AND LINKS
    private async Task<List<string>> SaveAsync(
        Project p,
        List<string> newImageUrls,
        List<long> removeImageIds,
        List<string> linkUrls,
        long userId,
        bool update)
    {
        var cleanUrls = newImageUrls
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();

        // Validate image URLs
        if (cleanUrls.Any(x => !IsValidImageUrl(x)))
        {
            throw new ArgumentException(
                "Every image URL must start with http:// or https://.");
        }

        // Prevent duplicate image URLs
        if (cleanUrls.Distinct(
            StringComparer.OrdinalIgnoreCase).Count()
            != cleanUrls.Count)
        {
            throw new ArgumentException(
                "Duplicate image URLs are not allowed.");
        }

        var removedUrls = new List<string>();

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var tx =
            await conn.BeginTransactionAsync();

        try
        {
            // The chosen course must be one of the user's own courses.
            await using (var check = new NpgsqlCommand(@"
                SELECT 1
                FROM portfolio.course
                WHERE course_id = @cid
                  AND user_id = @uid", conn, tx))
            {
                check.Parameters.AddWithValue("cid", p.CourseId);
                check.Parameters.AddWithValue("uid", userId);

                if (await check.ExecuteScalarAsync() is null)
                {
                    throw new ArgumentException(
                        "Please choose one of your own courses.");
                }
            }

            long id = p.ProjectId;

            string sql = update
                ? @"
                    UPDATE portfolio.project
                    SET
                        course_id = @cid,
                        title = @title,
                        description = @desc,
                        completed_date = @completed,
                        video_url = @video
                    WHERE project_id = @id
                      AND course_id IN (
                          SELECT course_id
                          FROM portfolio.course
                          WHERE user_id = @uid)"
                : @"
                    INSERT INTO portfolio.project
                    (
                        course_id,
                        title,
                        description,
                        completed_date,
                        video_url
                    )
                    VALUES
                    (
                        @cid,
                        @title,
                        @desc,
                        @completed,
                        @video
                    )
                    RETURNING project_id";

            await using (var cmd =
                new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue(
                    "cid", p.CourseId);

                cmd.Parameters.AddWithValue(
                    "title", p.Title.Trim());

                cmd.Parameters.AddWithValue(
                    "desc",
                    (object?)p.Description ?? DBNull.Value);

                cmd.Parameters.AddWithValue(
                    "completed",
                    (object?)p.CompletedDate ?? DBNull.Value);

                cmd.Parameters.AddWithValue(
                    "video",
                    (object?)p.VideoUrl ?? DBNull.Value);

                if (update)
                {
                    cmd.Parameters.AddWithValue(
                        "id", p.ProjectId);

                    cmd.Parameters.AddWithValue(
                        "uid", userId);

                    if (await cmd.ExecuteNonQueryAsync() == 0)
                    {
                        throw new InvalidOperationException(
                            "Project not found.");
                    }
                }
                else
                {
                    id = Convert.ToInt64(
                        await cmd.ExecuteScalarAsync());
                }
            }

            // Remove only the images the user ticked "Remove" on
            if (update && removeImageIds.Count > 0)
            {
                await using var delete =
                    new NpgsqlCommand(@"
                        DELETE FROM portfolio.image
                        WHERE project_id = @id
                          AND image_id = ANY(@ids)
                        RETURNING public_url", conn, tx);

                delete.Parameters.AddWithValue("id", id);
                delete.Parameters.AddWithValue("ids", removeImageIds.ToArray());

                await using var rd = await delete.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    removedUrls.Add(rd.GetString(0));
                }
            }

            // Insert new project images
            foreach (var url in cleanUrls)
            {
                await using var image =
                    new NpgsqlCommand(@"
                        INSERT INTO portfolio.image
                        (project_id, public_url)
                        VALUES (@id, @url)", conn, tx);

                image.Parameters.AddWithValue("id", id);
                image.Parameters.AddWithValue("url", url);

                await image.ExecuteNonQueryAsync();
            }

            // Replace the project's links with the submitted list
            if (update)
            {
                await using var clear =
                    new NpgsqlCommand(@"
                        DELETE FROM portfolio.project_link
                        WHERE project_id = @id", conn, tx);

                clear.Parameters.AddWithValue("id", id);
                await clear.ExecuteNonQueryAsync();
            }

            foreach (var url in linkUrls)
            {
                await using var link =
                    new NpgsqlCommand(@"
                        INSERT INTO portfolio.project_link
                        (project_id, url, label)
                        VALUES (@id, @url, @label)", conn, tx);

                link.Parameters.AddWithValue("id", id);
                link.Parameters.AddWithValue("url", url);
                link.Parameters.AddWithValue(
                    "label", LinkHelper.Platform(url));

                await link.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            await tx.RollbackAsync();
            throw new ArgumentException(
                "One of those images is already used by a project.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }

        return removedUrls;
    }

    // DELETE PROJECT (false = it does not exist or is not yours)
    public async Task<bool> DeleteAsync(long id, long userId)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(@"
            DELETE FROM portfolio.project
            WHERE project_id = @id
              AND course_id IN (
                  SELECT course_id
                  FROM portfolio.course
                  WHERE user_id = @uid)", conn);

        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", userId);

        return await cmd.ExecuteNonQueryAsync() > 0;
    }
}
