using portfolio.Models;
using Npgsql;

namespace portfolio.Data;

public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;
    public CourseRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    // Every query returns the same columns, in this order.
    private const string SelectSql = @"
        SELECT c.course_id,
               c.code,
               c.name,
               c.semester,
               c.academic_year,
               c.description,
               c.user_id,
               (SELECT COUNT(*)
                  FROM portfolio.project p
                 WHERE p.course_id = c.course_id) AS project_count
        FROM portfolio.course c";

    private static Course Read(NpgsqlDataReader r) => new()
    {
        CourseId = r.GetInt64(0),
        Code = r.GetString(1),
        Name = r.GetString(2),
        Semester = r.IsDBNull(3) ? null : r.GetString(3),
        AcademicYear = r.IsDBNull(4) ? null : r.GetString(4),
        Description = r.IsDBNull(5) ? null : r.GetString(5),
        UserId = r.GetInt64(6),
        ProjectCount = (int)r.GetInt64(7)
    };

    // All the courses of ONE user (used by the owner's pages and by the public viewer)
    public async Task<List<Course>> GetForUserAsync(long userId)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            SelectSql + " WHERE c.user_id = @uid ORDER BY c.code", conn);
        cmd.Parameters.AddWithValue("uid", userId);

        await using var r = await cmd.ExecuteReaderAsync();
        var rows = new List<Course>();
        while (await r.ReadAsync()) rows.Add(Read(r));
        return rows;
    }

    // Any course (the caller decides who may see / change it)
    public async Task<Course?> GetByIdAsync(long id)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(SelectSql + " WHERE c.course_id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Read(r) : null;
    }

    // A course, but only when it belongs to this user
    public async Task<Course?> GetOwnedAsync(long id, long userId)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            SelectSql + " WHERE c.course_id = @id AND c.user_id = @uid", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", userId);

        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Read(r) : null;
    }

    public async Task AddAsync(Course c, long userId)
    {
        const string sql = @"
            INSERT INTO portfolio.course
                (user_id, code, name, semester, academic_year, description)
            VALUES
                (@uid, @code, @name, @sem, @ay, @desc)";

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        AddParameters(cmd, c);
        cmd.Parameters.AddWithValue("uid", userId);
        await cmd.ExecuteNonQueryAsync(); 
    }

    // false = this course does not exist or is not yours
    public async Task<bool> UpdateAsync(Course c, long userId)
    {
        const string sql = @"
            UPDATE portfolio.course
               SET code = @code,
                   name = @name,
                   semester = @sem,
                   academic_year = @ay,
                   description = @desc
             WHERE course_id = @id
               AND user_id = @uid";

        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        AddParameters(cmd, c);
        cmd.Parameters.AddWithValue("id", c.CourseId);
        cmd.Parameters.AddWithValue("uid", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // false = this course does not exist or is not yours
    public async Task<bool> DeleteAsync(long id, long userId)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM portfolio.course WHERE course_id = @id AND user_id = @uid", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static void AddParameters(NpgsqlCommand cmd, Course c)
    {
        cmd.Parameters.AddWithValue("code", c.Code.Trim());
        cmd.Parameters.AddWithValue("name", c.Name.Trim());
        cmd.Parameters.AddWithValue("sem", (object?)c.Semester ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ay", (object?)c.AcademicYear ?? DBNull.Value);
        cmd.Parameters.AddWithValue("desc", (object?)c.Description ?? DBNull.Value);
    }
}
