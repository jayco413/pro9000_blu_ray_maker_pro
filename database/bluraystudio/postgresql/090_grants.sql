-- =============================================================================
-- Blu-ray Studio database, partial 090: privileges.
--
-- The editor role (GUI and CLI) may read and write rows but never change the schema. The role name is a parameter
-- read from the migration connection (Npgsql Options: -c bluray_studio.editor_role=<role>):
--   production   bluray_studio_editor
--   development  bluray_studio_dev        (owns its schemas; tests run as the owner)
-- When the setting is absent or names the current owner, no grant is needed and this partial only revokes PUBLIC.
--
-- Project exception to the Pixel Samurai pattern: no SECURITY DEFINER write functions. The tool is LAN-only with a
-- single trusted client type; the role boundary (no DDL, no access to other schemas) is the security
-- (STUDIO_DATABASE_GUIDELINES.md section 1).
-- Re-runnable.
-- =============================================================================

DO $grants$
DECLARE
    editor text := nullif(current_setting('bluray_studio.editor_role', true), '');
    s      text := current_schema();
BEGIN
    EXECUTE format('REVOKE ALL ON SCHEMA %I FROM PUBLIC', s);
    EXECUTE format('REVOKE ALL ON ALL TABLES IN SCHEMA %I FROM PUBLIC', s);
    EXECUTE format('REVOKE ALL ON ALL FUNCTIONS IN SCHEMA %I FROM PUBLIC', s);

    IF editor IS NOT NULL AND editor <> current_user THEN
        EXECUTE format('GRANT USAGE ON SCHEMA %I TO %I', s, editor);
        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO %I', s, editor);
        EXECUTE format('GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA %I TO %I', s, editor);
    END IF;
END
$grants$;
