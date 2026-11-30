-- Run this ONCE on an existing database (it keeps your data).
-- Fresh installs can just run schema.sql instead.

-- 1) Allow images uploaded to the site (/uploads/...) as well as web URLs
ALTER TABLE portfolio.image DROP CONSTRAINT IF EXISTS chk_image_url;
ALTER TABLE portfolio.image
    ADD CONSTRAINT chk_image_url
    CHECK (
        public_url LIKE 'http://%'
        OR public_url LIKE 'https://%'
        OR public_url LIKE '/uploads/%'
    );

-- 2) Table for YouTube / Facebook / Instagram / Google Drive links
CREATE TABLE IF NOT EXISTS portfolio.project_link (
    link_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,
    url VARCHAR(500) NOT NULL,
    label VARCHAR(60),
    CONSTRAINT chk_project_link_url
        CHECK (url LIKE 'http://%' OR url LIKE 'https://%')
);
  