
-- Create the schema
CREATE SCHEMA IF NOT EXISTS portfolio;

-- Create the account table
CREATE TABLE IF NOT EXISTS portfolio.app_user (
    user_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    full_name VARCHAR(120) NOT NULL,
    email VARCHAR(254),
    bio TEXT,
    profile_image_url VARCHAR(500),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Ensure optional profile columns exist
ALTER TABLE portfolio.app_user
ADD COLUMN IF NOT EXISTS bio TEXT;

ALTER TABLE portfolio.app_user
ADD COLUMN IF NOT EXISTS profile_image_url VARCHAR(500);

ALTER TABLE portfolio.app_user
ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ
NOT NULL DEFAULT CURRENT_TIMESTAMP;

-- Prevent duplicate email addresses
CREATE UNIQUE INDEX IF NOT EXISTS uq_app_user_email
ON portfolio.app_user (LOWER(email)) 
WHERE email IS NOT NULL;

-- Verify the table
SELECT to_regclass('portfolio.app_user');

SELECT
    user_id,
    username,
    full_name,
    email,
    created_at
FROM portfolio.app_user;
