-- 002: index matching the task list query
-- TaskRepository.ListAsync: WHERE user_id = @user_id
--                           ORDER BY due_date ASC NULLS LAST, created_at
-- One composite index serves both the filter and the order (an index scan,
-- no sort), and its leading column covers plain user_id lookups too, so the
-- single-column index from 001 is redundant.

CREATE INDEX ix_tasks_user_due ON tasks (user_id, due_date ASC NULLS LAST, created_at);
DROP INDEX ix_tasks_user_id;
