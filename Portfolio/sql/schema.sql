
-- =========================================================
-- FRESH INSTALL. Creates every table from scratch.
-- (Careful: it first DROPS the "portfolio" schema.)
-- Already have data? Run migration_add_course_owner.sql instead.
-- =========================================================

DROP SCHEMA IF EXISTS portfolio CASCADE;

CREATE SCHEMA portfolio;

-- =========================================
-- USER ACCOUNT TABLE
-- (created first: every course belongs to a user)
-- =========================================

CREATE TABLE portfolio.app_user (
    user_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    username VARCHAR(50) NOT NULL,

    password_hash TEXT NOT NULL,

    full_name VARCHAR(120) NOT NULL,

    email VARCHAR(254),
     
    bio TEXT,

    profile_image_url VARCHAR(500),

    created_at TIMESTAMPTZ NOT NULL
        DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT uq_app_user_username
        UNIQUE (username)
);

CREATE UNIQUE INDEX uq_app_user_email
ON portfolio.app_user (LOWER(email))
WHERE email IS NOT NULL;

-- =========================================
-- COURSE TABLE
-- A course belongs to ONE user. Only that user can
-- edit or delete it; everybody else can only look.
-- The same course code may be used by different users.
-- =========================================

CREATE TABLE portfolio.course (
    course_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    user_id BIGINT NOT NULL
        REFERENCES portfolio.app_user(user_id),

    code VARCHAR(20) NOT NULL,
    name VARCHAR(100) NOT NULL,
    semester VARCHAR(50),
    academic_year VARCHAR(20),
    description TEXT,

    CONSTRAINT uq_course_user_code UNIQUE (user_id, code)
);

CREATE INDEX ix_course_user ON portfolio.course (user_id);

-- =========================================
-- PROJECT TABLE
-- A project belongs to a course, so it belongs to the
-- same user as that course.
-- =========================================

CREATE TABLE portfolio.project (
    project_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    course_id BIGINT NOT NULL
        REFERENCES portfolio.course(course_id)
        ON DELETE RESTRICT,

    title VARCHAR(150) NOT NULL,
    description TEXT,
    completed_date DATE,
    video_url VARCHAR(500),

    CONSTRAINT chk_video_url
        CHECK (
            video_url IS NULL
            OR video_url LIKE 'https://%.%'
        )
);

-- =========================================
-- IMAGE TABLE
-- =========================================

CREATE TABLE portfolio.image (
    image_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,

    public_url VARCHAR(500) NOT NULL,
    caption VARCHAR(200),

    CONSTRAINT uq_image_url UNIQUE (public_url),

    CONSTRAINT chk_image_url
        CHECK (
            public_url LIKE 'http://%'
            OR public_url LIKE 'https://%'
            OR public_url LIKE '/uploads/%'
        )
);

-- =========================================
-- PROJECT LINK TABLE (YouTube, Facebook,
-- Instagram, Google Drive, ...)
-- =========================================

CREATE TABLE portfolio.project_link (
    link_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,

    url VARCHAR(500) NOT NULL,
    label VARCHAR(60),

    CONSTRAINT chk_project_link_url
        CHECK (
            url LIKE 'http://%'
            OR url LIKE 'https://%'
        )
);
