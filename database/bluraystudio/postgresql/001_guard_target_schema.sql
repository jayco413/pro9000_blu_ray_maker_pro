-- =============================================================================
-- Blu-ray Studio database, partial 001: target-schema guard.
--
-- Partials never name their schema. Every object is created in current_schema(), which the deployer selects
-- through the connection's search_path (Npgsql "Search Path=studio" for persistent databases,
-- "studio_test_<n>" for test runs). The deployer creates the schema; this guard stops a connection whose
-- search_path is missing or points at public from spilling objects into the wrong place.
-- Re-runnable.
-- =============================================================================

DO $guard$
BEGIN
    IF current_schema() IS NULL THEN
        RAISE EXCEPTION USING
            ERRCODE = 'BS001',
            MESSAGE = 'studio schema: the connection search_path names no existing schema',
            HINT = 'Create the target schema first and put it first in the search_path (Npgsql: Search Path=studio).';
    END IF;

    IF current_schema() = 'public' THEN
        RAISE EXCEPTION USING
            ERRCODE = 'BS002',
            MESSAGE = 'studio schema: refusing to deploy into public',
            HINT = 'Set the search_path to the studio schema (or a studio_test_<n> schema for tests).';
    END IF;
END
$guard$;

-- No extensions: gen_random_uuid() is built into PostgreSQL 13+, so deploying needs no CREATE privilege on the database.
