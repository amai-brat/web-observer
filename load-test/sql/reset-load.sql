\set ON_ERROR_STOP on

-- Remove all tracked resources (and cascaded observations/diffs/snapshots)
-- belonging to the load-test user. The user itself is kept so sign-in stays fast.
DELETE FROM tracked_resources
WHERE user_id = (SELECT id FROM users WHERE email = :'email');
