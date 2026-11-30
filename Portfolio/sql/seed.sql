
-- =========================================================
-- OPTIONAL demo data.
-- Register an account in the app first: the demo courses and
-- projects are added to the FIRST registered account.
-- =========================================================

DO $$
DECLARE
    owner_id   BIGINT;
    course_one BIGINT;
    course_two BIGINT;
    project_one BIGINT;
BEGIN
    SELECT MIN(user_id) INTO owner_id FROM portfolio.app_user;

    IF owner_id IS NULL THEN
        RAISE EXCEPTION 'Register an account in the app first, then run seed.sql again.';
    END IF;

    INSERT INTO portfolio.course
        (user_id, code, name, semester, academic_year, description)
    VALUES
        (owner_id, 'PROGIT1', 'Programming 1', '1st semester', '2025-2026',
         'Introduction to programming using C#')
    RETURNING course_id INTO course_one;

    INSERT INTO portfolio.course 
        (user_id, code, name, semester, academic_year, description)
    VALUES
        (owner_id, 'DBMWEB1', 'Database Management and Web Systems', '1st semester', '2026-2027',
         'Relational databases and ASP.NET Core MVC')
    RETURNING course_id INTO course_two;

    INSERT INTO portfolio.project
        (course_id, title, description, completed_date, video_url)
    VALUES
        (course_one, 'Grade Calculator',
         'A C# console program that reads quiz, project and exam scores and computes the final grade.',
         '2025-10-10', NULL)
    RETURNING project_id INTO project_one;

    INSERT INTO portfolio.project
        (course_id, title, description, completed_date, video_url)
    VALUES
        (course_two, 'Library System',
         'An ASP.NET Core MVC application on PostgreSQL: books, members and loans.',
         '2026-11-06', 'https://www.youtube.com/watch?v=dQw4w9WgXcQ'),
        (course_two, 'This Portfolio',
         'The site you are viewing: courses, projects and images.',
         CURRENT_DATE, NULL);

    INSERT INTO portfolio.image
        (project_id, public_url, caption)
    VALUES
        (project_one, 'https://i.imgur.com/6WmXQfL.png', 'Calculator Icon');
END $$;
