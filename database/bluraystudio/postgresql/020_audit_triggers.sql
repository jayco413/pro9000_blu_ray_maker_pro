-- =============================================================================
-- Blu-ray Studio database, partial 020: audit columns maintained by trigger.
--
-- created_by / modified_by = "<session_user>/<actor>", where <actor> is the self-reported actor the client sets
-- per connection (Npgsql Options: -c bluray_studio.actor=<windows-user>@<machine>:gui or agent:<session>).
-- session_user is the authenticated login; the actor is attribution only
-- (Project Specific Guidelines/STUDIO_DATABASE_GUIDELINES.md section 4).
-- On insert both pairs are set; on update created_* are preserved and modified_* refreshed; a row_version
-- column, where present, is incremented so clients can detect concurrent edits.
-- Re-runnable.
-- =============================================================================

CREATE OR REPLACE FUNCTION studio_actor()
RETURNS text
LANGUAGE sql
STABLE
AS $$
    SELECT session_user || '/' || coalesce(nullif(current_setting('bluray_studio.actor', true), ''), 'unknown');
$$;

CREATE OR REPLACE FUNCTION studio_audit_row()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        NEW.created_by    := studio_actor();
        NEW.created_date  := now();
    ELSE
        NEW.created_by    := OLD.created_by;
        NEW.created_date  := OLD.created_date;
        IF to_jsonb(NEW) ? 'row_version' THEN
            NEW := jsonb_populate_record(NEW, jsonb_build_object('row_version', (to_jsonb(OLD) ->> 'row_version')::integer + 1));
        END IF;
    END IF;
    NEW.modified_by   := studio_actor();
    NEW.modified_date := now();
    RETURN NEW;
END
$$;

DO $triggers$
DECLARE
    t text;
BEGIN
    FOREACH t IN ARRAY ARRAY['project', 'asset', 'encode_profile', 'title', 'title_segment', 'chapter',
                             'audio_track', 'subtitle_track', 'menu', 'menu_page', 'menu_element',
                             'build', 'build_artifact', 'validation_result']
    LOOP
        EXECUTE format('DROP TRIGGER IF EXISTS tr_%1$s_audit ON %1$I', t);
        EXECUTE format('CREATE TRIGGER tr_%1$s_audit BEFORE INSERT OR UPDATE ON %1$I '
                       'FOR EACH ROW EXECUTE FUNCTION studio_audit_row()', t);
    END LOOP;
END
$triggers$;
