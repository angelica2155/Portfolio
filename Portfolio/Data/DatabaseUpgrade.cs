using Npgsql;

namespace portfolio.Data;

// Brings an EXISTING database up to date when the app starts, so nobody has to
// remember to run a SQL file by hand. It does nothing on a database that is already
// current (and on a fresh schema.sql install).
//
// The same steps are in sql/migration_add_course_owner.sql if you prefer to run them yourself.
public static class DatabaseUpgrade
{
    public static async Task RunAsync(NpgsqlDataSource dataSource, ILogger logger)
    {
        await using var conn = await dataSource.OpenConnectionAsync();

        // A brand-new, empty database has nothing to upgrade yet: sql/schema.sql has to be run once.
        await using (var tables = new NpgsqlCommand("SELECT to_regclass('portfolio.course') IS NOT NULL", conn))
        {
            var present = (bool)(await tables.ExecuteScalarAsync() ?? false);
            if (!present)
            {
                logger.LogWarning( 
                    "The database has no portfolio tables yet. Run sql/schema.sql once (see README.md), then restart the app.");
                return;
            }
        }

        // Does "course.user_id" exist, and may it still be empty?
        // null = no column yet, "YES" = column exists but is not locked down yet, "NO" = fully upgraded
        string? nullable;
        await using (var check = new NpgsqlCommand(@"
            SELECT is_nullable
            FROM information_schema.columns
            WHERE table_schema = 'portfolio'
              AND table_name = 'course'
              AND column_name = 'user_id'", conn))
        {
            nullable = await check.ExecuteScalarAsync() as string;
        }

        if (nullable == "NO") return; // already up to date

        if (nullable is null)
        {
            logger.LogInformation(
                "Upgrading the database: courses now belong to a user (course.user_id).");

            string[] steps =
            {
                @"ALTER TABLE portfolio.course
                      ADD COLUMN user_id BIGINT REFERENCES portfolio.app_user(user_id)",

                @"ALTER TABLE portfolio.course DROP CONSTRAINT IF EXISTS uq_course_code",

                @"CREATE UNIQUE INDEX IF NOT EXISTS uq_course_user_code
                      ON portfolio.course (user_id, code)",

                @"CREATE INDEX IF NOT EXISTS ix_course_user
                      ON portfolio.course (user_id)"
            };

            foreach (var sql in steps)
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        // Courses that were created before ownership existed go to the first account
        // (the original owner of the portfolio).
        await using (var adopt = new NpgsqlCommand(@"
            UPDATE portfolio.course
               SET user_id = (SELECT MIN(user_id) FROM portfolio.app_user)
             WHERE user_id IS NULL
               AND EXISTS (SELECT 1 FROM portfolio.app_user)", conn))
        {
            var adopted = await adopt.ExecuteNonQueryAsync();
            if (adopted > 0)
                logger.LogInformation("{Count} existing course(s) were given to the first account.", adopted);
        }

        // Lock the column down once every course has an owner.
        // (Courses but no account yet? They are adopted on a later start, after someone registers.)
        await using (var anyLeft = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM portfolio.course WHERE user_id IS NULL)", conn))
        {
            var orphans = (bool)(await anyLeft.ExecuteScalarAsync() ?? true);
            if (!orphans)
            {
                await using var alter = new NpgsqlCommand(
                    "ALTER TABLE portfolio.course ALTER COLUMN user_id SET NOT NULL", conn);
                await alter.ExecuteNonQueryAsync();
            }
        }
    }
}
