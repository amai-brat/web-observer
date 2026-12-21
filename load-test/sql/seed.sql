\set ON_ERROR_STOP on

-- Seed deterministic file tracked resources for the load-test user.
-- Requires psql variables: email, count, cron.
INSERT INTO tracked_resources (
    id,
    user_id,
    template_id,
    started_at,
    cron_expression,
    lock_id,
    locked_until,
    save_to_storage,
    is_deleted,
    discriminator,
    file_url,
    playlist_url,
    playlist_name,
    next_run_at,
    consecutive_failures
)
SELECT
    md5('webobserver-loadtest-' || g)::uuid,
    u.id,
    1,
    now(),
    :'cron',
    NULL,
    NULL,
    false,
    false,
    'file',
    'http://target:8080/file/loadtest-' || g,
    NULL,
    NULL,
    now(),
    0
FROM users u
CROSS JOIN generate_series(1, :count) AS g
WHERE u.email = :'email'
ON CONFLICT (id) DO UPDATE SET
    next_run_at = now(),
    lock_id = NULL,
    locked_until = NULL,
    consecutive_failures = 0,
    is_deleted = false,
    ended_at = NULL,
    cron_expression = EXCLUDED.cron_expression,
    file_url = EXCLUDED.file_url,
    save_to_storage = false;

SELECT count(*) AS seeded_tracked_resources
FROM tracked_resources tr
JOIN users u ON u.id = tr.user_id
WHERE u.email = :'email';
