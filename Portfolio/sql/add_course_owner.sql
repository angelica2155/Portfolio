-- =========================================================
-- Run ONCE on an EXISTING database (it keeps your data).
-- Fresh installs can just run schema.sql instead.
--
-- NOTE: the app runs these same steps automatically when it
-- starts, so running this file by hand is optional.
--
-- What it does:
--   * every course now belongs to a user (course.user_id)
--   * courses that already exist are given to the FIRST account
--     (the original owner of the portfolio)
--   * the course code only has to be unique per user, so two
--     different users can both have a course called "PROGIT1"
--   * projects belong to the user who owns their course
-- =========================================================

ALTER TABLE portfolio.course
    ADD COLUMN IF NOT EXISTS user_id BIGINT
    REFERENCES portfolio.app_user(user_id);

UPDATE portfolio.course
SET user_id = (SELECT MIN(user_id) FROM portfolio.app_user)
WHERE user_id IS NULL;

-- Only lock the column down when every course has an owner
-- (if you have courses but no account yet, register first and
--  run this file again). 
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM portfolio.course WHERE user_id IS NULL) THEN
        ALTER TABLE portfolio.course ALTER COLUMN user_id SET NOT NULL;
    END IF;
END $$;

ALTER TABLE portfolio.course DROP CONSTRAINT IF EXISTS uq_course_code; 

CREATE UNIQUE INDEX IF NOT EXISTS uq_course_user_code
    ON portfolio.course (user_id, code);

CREATE INDEX IF NOT EXISTS ix_course_user
    ON portfolio.course (user_id);
