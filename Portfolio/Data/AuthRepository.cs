
using Npgsql;
using portfolio.Models;
using NpgsqlTypes;
namespace portfolio.Data;

public class AuthRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public AuthRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<AppUser?> GetByLoginAsync(string login)
    {
        const string sql = @"
            SELECT user_id, username, password_hash,
                   full_name, email, bio,
                   profile_image_url, created_at
            FROM portfolio.app_user
            WHERE LOWER(username) = LOWER(@login)
               OR LOWER(email) = LOWER(@login)
            LIMIT 1";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("login", login.Trim());

        await using var reader =
            await cmd.ExecuteReaderAsync();

        return await reader.ReadAsync()
            ? ReadUser(reader)
            : null;
    }

    public async Task<AppUser?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT user_id, username, password_hash,
                   full_name, email, bio,
                   profile_image_url, created_at
            FROM portfolio.app_user
            WHERE user_id = @id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("id", id);

        await using var reader =
            await cmd.ExecuteReaderAsync();

        return await reader.ReadAsync()
            ? ReadUser(reader)
            : null;
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        const string sql = @"
            SELECT EXISTS(
                SELECT 1
                FROM portfolio.app_user
                WHERE LOWER(username) = LOWER(@username)
            )";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "username", username.Trim());

        return (bool)(await cmd.ExecuteScalarAsync() ?? false);
    }


    public async Task<bool> EmailExistsAsync(
        string email,
        long? excludeUserId = null)
    {
        const string sql = @"
        SELECT EXISTS (
            SELECT 1
            FROM portfolio.app_user
            WHERE LOWER(email) = LOWER(@email)
            AND (@id IS NULL OR user_id <> @id)
        );
    ";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("email", email.Trim());

        // Explicitly specify the parameter type.
        var idParameter = cmd.Parameters.Add(
            "id",
            NpgsqlDbType.Bigint
        );

        idParameter.Value =
            (object?)excludeUserId ?? DBNull.Value;

        return (bool)(await cmd.ExecuteScalarAsync() ?? false);
    }


    public async Task<long> CreateAsync(AppUser user)
    {
        const string sql = @"
    INSERT INTO portfolio.app_user
        (username, password_hash, full_name, email)
    VALUES
        (@username, @password, @fullname, @email)
    RETURNING user_id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "username", user.Username.Trim());

        cmd.Parameters.AddWithValue(
            "password", user.PasswordHash);

        cmd.Parameters.AddWithValue(
            "fullname", user.FullName.Trim());

        cmd.Parameters.AddWithValue(
            "email", user.Email!.Trim());

        return Convert.ToInt64(
            await cmd.ExecuteScalarAsync());
    }

    public async Task UpdateProfileAsync(AppUser user)
    {
        const string sql = @"
            UPDATE portfolio.app_user
            SET full_name = @fullname,
                email = @email,
                bio = @bio,
                profile_image_url = @image
            WHERE user_id = @id";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd =
            new NpgsqlCommand(sql, conn);

        cmd.Parameters.AddWithValue(
            "fullname", user.FullName.Trim());

        cmd.Parameters.AddWithValue(
            "email", user.Email!.Trim());

        cmd.Parameters.AddWithValue(
            "bio", (object?)user.Bio ?? DBNull.Value);

        cmd.Parameters.AddWithValue(
            "image",
            (object?)user.ProfileImageUrl ?? DBNull.Value);

        cmd.Parameters.AddWithValue("id", user.UserId);

        await cmd.ExecuteNonQueryAsync();
    }

    // =====================================================
    // PUBLIC "GARDENERS"
    // Only the information that is safe to show to anybody
    // (no e-mail address, no password hash).
    // =====================================================

    private const string GardenerSql = @"
        SELECT u.user_id,
               u.username,
               u.full_name,
               u.bio,
               u.profile_image_url,
               u.created_at,
               (SELECT COUNT(*)
                  FROM portfolio.course c
                 WHERE c.user_id = u.user_id) AS course_count,
               (SELECT COUNT(*)
                  FROM portfolio.project p
                  JOIN portfolio.course c2
                    ON c2.course_id = p.course_id
                 WHERE c2.user_id = u.user_id) AS project_count
        FROM portfolio.app_user u";

    private static Gardener ReadGardener(NpgsqlDataReader r) => new()
    {
        UserId = r.GetInt64(0),
        Username = r.GetString(1),
        FullName = r.GetString(2),
        Bio = r.IsDBNull(3) ? null : r.GetString(3),
        ProfileImageUrl = r.IsDBNull(4) ? null : r.GetString(4),
        CreatedAt = r.GetDateTime(5),
        CourseCount = (int)r.GetInt64(6),
        ProjectCount = (int)r.GetInt64(7)
    };

    public async Task<Gardener?> GetGardenerByUsernameAsync(string username)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(
            GardenerSql + " WHERE LOWER(u.username) = LOWER(@username)",
            conn);

        cmd.Parameters.AddWithValue("username", username.Trim());

        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? ReadGardener(r) : null;
    }

    public async Task<Gardener?> GetGardenerByIdAsync(long id)
    {
        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(
            GardenerSql + " WHERE u.user_id = @id", conn);

        cmd.Parameters.AddWithValue("id", id);

        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? ReadGardener(r) : null;
    }

    // Everybody, busiest gardens first. "query" filters by name or username.
    public async Task<List<Gardener>> GetGardenersAsync(string? query = null)
    {
        var hasQuery = !string.IsNullOrWhiteSpace(query);

        var sql = GardenerSql;

        if (hasQuery)
        {
            sql += @"
                WHERE u.full_name ILIKE @q ESCAPE '\'
                   OR u.username  ILIKE @q ESCAPE '\'";
        }

        sql += " ORDER BY project_count DESC, course_count DESC, u.full_name";

        await using var conn =
            await _dataSource.OpenConnectionAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);

        if (hasQuery)
        {
            cmd.Parameters.AddWithValue(
                "q", "%" + EscapeLike(query!.Trim()) + "%");
        }

        await using var r = await cmd.ExecuteReaderAsync();

        var rows = new List<Gardener>();
        while (await r.ReadAsync()) rows.Add(ReadGardener(r));
        return rows;
    }

    // % and _ typed by a visitor must be searched for literally
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

    private static AppUser ReadUser(NpgsqlDataReader reader)
    {
        return new AppUser
        {
            UserId = reader.GetInt64(0),
            Username = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            FullName = reader.GetString(3),

            Email = reader.IsDBNull(4)
                ? null
                : reader.GetString(4),

            Bio = reader.IsDBNull(5)
                ? null
                : reader.GetString(5),

            ProfileImageUrl = reader.IsDBNull(6)
                ? null
                : reader.GetString(6),

            CreatedAt = reader.GetDateTime(7)
        };
    }
}
