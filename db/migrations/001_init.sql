-- 001_init: users and their tasks.
-- Applied once by the startup migration runner (see DatabaseInitializer),
-- which records it in schema_migrations.

CREATE TABLE users (
    id            uuid        PRIMARY KEY,
    email         text        NOT NULL,
    password_hash text        NOT NULL,
    created_at    timestamptz NOT NULL DEFAULT now()
);

-- Case-insensitive uniqueness. The app also stores emails lowercased.
CREATE UNIQUE INDEX ux_users_email_lower ON users (lower(email));

CREATE TABLE tasks (
    id          uuid        PRIMARY KEY,
    user_id     uuid        NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    title       text        NOT NULL CHECK (char_length(title) BETWEEN 1 AND 100),
    description text        CHECK (description IS NULL OR char_length(description) <= 500),
    status      text        NOT NULL DEFAULT 'Todo' CHECK (status IN ('Todo', 'InProgress', 'Done')),
    due_date    date,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now()
);

-- Every query filters by owner.
CREATE INDEX ix_tasks_user_id ON tasks (user_id);
