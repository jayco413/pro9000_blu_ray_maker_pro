-- =============================================================================
-- Blu-ray Studio database, partial 010: tables, constraints and indexes.
--
-- Design: docs/architecture/database.md. The database stores the authoring model, references to media (path +
-- fingerprint, never film media bytes), small design assets inline (<= 16 MiB), probe results and build records.
--
-- Conventions (DATABASE_GUIDELINES.md, PostgreSQL exception): lowercase snake_case, singular tables,
-- <entity>_id keys, named constraints, audit columns on every table. actor_name-style attribution is described in
-- Project Specific Guidelines/STUDIO_DATABASE_GUIDELINES.md section 4: created_by/modified_by hold
-- "<session_user>/<actor>" written by trigger (partial 020).
--
-- Times are milliseconds from the start of the title's program timeline unless a column says otherwise;
-- authoring converts to 45 kHz ticks. Geometry is in pixels of the 1920x1080 graphics plane.
-- Re-runnable: every statement is IF NOT EXISTS.
-- =============================================================================

-- ------------------------------------------------------------------ project

CREATE TABLE IF NOT EXISTS project (
    project_id                  uuid        NOT NULL DEFAULT gen_random_uuid(),
    slug                        text        NOT NULL,
    display_name                text        NOT NULL,
    disc_title                  text        NOT NULL,
    disc_capacity_bytes         bigint      NOT NULL DEFAULT 25025314816,
    safety_margin_bytes         bigint      NOT NULL DEFAULT 0,
    video_system                text        NOT NULL DEFAULT 'ntsc',
    is_region_free              boolean     NOT NULL DEFAULT true,
    first_play_menu_id          uuid        NULL,
    top_menu_id                 uuid        NULL,
    media_workspace_path        text        NULL,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    row_version                 integer     NOT NULL DEFAULT 1,
    is_archived                 boolean     NOT NULL DEFAULT false,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_project PRIMARY KEY (project_id),
    CONSTRAINT uq_project_slug UNIQUE (slug),
    CONSTRAINT ck_project_slug CHECK (slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'),
    CONSTRAINT ck_project_disc_capacity_bytes CHECK (disc_capacity_bytes > 0),
    CONSTRAINT ck_project_safety_margin_bytes CHECK (safety_margin_bytes >= 0 AND safety_margin_bytes < disc_capacity_bytes),
    CONSTRAINT ck_project_video_system CHECK (video_system IN ('ntsc', 'pal'))
);

-- ------------------------------------------------------------------ asset

CREATE TABLE IF NOT EXISTS asset (
    asset_id                    uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    asset_kind                  text        NOT NULL,
    display_name                text        NOT NULL,
    source_path                 text        NULL,
    is_read_only_source         boolean     NOT NULL DEFAULT true,
    size_bytes                  bigint      NULL,
    last_write_date_time        timestamptz NULL,
    quick_hash                  text        NULL,
    full_sha256                 text        NULL,
    probe                       jsonb       NULL,
    probe_date_time             timestamptz NULL,
    content                     bytea       NULL,
    content_type                text        NULL,
    rights_status               text        NOT NULL DEFAULT 'unknown',
    rights_note                 text        NULL,
    notes                       text        NULL,
    row_version                 integer     NOT NULL DEFAULT 1,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_asset PRIMARY KEY (asset_id),
    CONSTRAINT fk_asset_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT ck_asset_asset_kind CHECK (asset_kind IN
        ('video', 'audio', 'subtitle', 'image', 'font', 'sound_effect', 'document', 'other')),
    CONSTRAINT ck_asset_location CHECK (source_path IS NOT NULL OR content IS NOT NULL),
    CONSTRAINT ck_asset_content_size CHECK (content IS NULL OR octet_length(content) <= 16777216),
    CONSTRAINT ck_asset_rights_status CHECK (rights_status IN
        ('unknown', 'owned', 'licensed', 'open_license', 'needs_clearance', 'excluded'))
);

CREATE INDEX IF NOT EXISTS ix_asset_project_id ON asset (project_id);
CREATE UNIQUE INDEX IF NOT EXISTS uq_asset_project_id_source_path ON asset (project_id, source_path) WHERE source_path IS NOT NULL;

-- ------------------------------------------------------------------ encode_profile

CREATE TABLE IF NOT EXISTS encode_profile (
    encode_profile_id           uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    profile_name                text        NOT NULL,
    video_settings              jsonb       NOT NULL DEFAULT '{}'::jsonb,
    audio_settings              jsonb       NOT NULL DEFAULT '{}'::jsonb,
    row_version                 integer     NOT NULL DEFAULT 1,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_encode_profile PRIMARY KEY (encode_profile_id),
    CONSTRAINT fk_encode_profile_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_encode_profile_project_id_profile_name UNIQUE (project_id, profile_name)
);

-- ------------------------------------------------------------------ title

CREATE TABLE IF NOT EXISTS title (
    title_id                    uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    title_kind                  text        NOT NULL,
    production_number           text        NULL,
    display_name                text        NOT NULL,
    release_year                integer     NULL,
    sort_order                  integer     NOT NULL,
    encode_profile_id           uuid        NULL,
    priority_weight             numeric(6,3) NOT NULL DEFAULT 1.0,
    end_action                  jsonb       NOT NULL DEFAULT '{"kind":"return_to_menu"}'::jsonb,
    is_in_play_all              boolean     NOT NULL DEFAULT false,
    notes                       text        NULL,
    row_version                 integer     NOT NULL DEFAULT 1,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_title PRIMARY KEY (title_id),
    CONSTRAINT fk_title_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT fk_title_encode_profile_encode_profile_id FOREIGN KEY (encode_profile_id) REFERENCES encode_profile (encode_profile_id),
    CONSTRAINT ck_title_title_kind CHECK (title_kind IN ('feature', 'supplement', 'trailer', 'gallery')),
    CONSTRAINT ck_title_priority_weight CHECK (priority_weight > 0)
);

CREATE INDEX IF NOT EXISTS ix_title_project_id ON title (project_id);

-- ------------------------------------------------------------------ title_segment (source ranges, in order)

CREATE TABLE IF NOT EXISTS title_segment (
    title_segment_id            uuid        NOT NULL DEFAULT gen_random_uuid(),
    title_id                    uuid        NOT NULL,
    sort_order                  integer     NOT NULL,
    segment_kind                text        NOT NULL DEFAULT 'source_range',
    asset_id                    uuid        NULL,
    source_start_ms             bigint      NULL,
    source_end_ms               bigint      NULL,
    duration_ms                 bigint      NULL,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_title_segment PRIMARY KEY (title_segment_id),
    CONSTRAINT fk_title_segment_title_title_id FOREIGN KEY (title_id) REFERENCES title (title_id) ON DELETE CASCADE,
    CONSTRAINT fk_title_segment_asset_asset_id FOREIGN KEY (asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_title_segment_title_id_sort_order UNIQUE (title_id, sort_order),
    CONSTRAINT ck_title_segment_segment_kind CHECK (segment_kind IN ('source_range', 'title_card', 'still', 'black')),
    CONSTRAINT ck_title_segment_range CHECK (source_end_ms IS NULL OR source_start_ms IS NULL OR source_end_ms > source_start_ms)
);

-- ------------------------------------------------------------------ chapter

CREATE TABLE IF NOT EXISTS chapter (
    chapter_id                  uuid        NOT NULL DEFAULT gen_random_uuid(),
    title_id                    uuid        NOT NULL,
    chapter_number              integer     NOT NULL,
    chapter_name                text        NOT NULL,
    start_ms                    bigint      NOT NULL,
    thumbnail_ms                bigint      NULL,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_chapter PRIMARY KEY (chapter_id),
    CONSTRAINT fk_chapter_title_title_id FOREIGN KEY (title_id) REFERENCES title (title_id) ON DELETE CASCADE,
    CONSTRAINT uq_chapter_title_id_chapter_number UNIQUE (title_id, chapter_number),
    CONSTRAINT ck_chapter_chapter_number CHECK (chapter_number >= 1),
    CONSTRAINT ck_chapter_start_ms CHECK (start_ms >= 0)
);

-- ------------------------------------------------------------------ audio_track

CREATE TABLE IF NOT EXISTS audio_track (
    audio_track_id              uuid        NOT NULL DEFAULT gen_random_uuid(),
    title_id                    uuid        NOT NULL,
    sort_order                  integer     NOT NULL,
    language_code               text        NOT NULL,
    track_label                 text        NOT NULL,
    asset_id                    uuid        NULL,
    offset_ms                   bigint      NOT NULL DEFAULT 0,
    is_commentary               boolean     NOT NULL DEFAULT false,
    is_default                  boolean     NOT NULL DEFAULT false,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_audio_track PRIMARY KEY (audio_track_id),
    CONSTRAINT fk_audio_track_title_title_id FOREIGN KEY (title_id) REFERENCES title (title_id) ON DELETE CASCADE,
    CONSTRAINT fk_audio_track_asset_asset_id FOREIGN KEY (asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_audio_track_title_id_sort_order UNIQUE (title_id, sort_order),
    CONSTRAINT ck_audio_track_language_code CHECK (language_code ~ '^[a-z]{3}$')
);

-- ------------------------------------------------------------------ subtitle_track

CREATE TABLE IF NOT EXISTS subtitle_track (
    subtitle_track_id           uuid        NOT NULL DEFAULT gen_random_uuid(),
    title_id                    uuid        NOT NULL,
    sort_order                  integer     NOT NULL,
    language_code               text        NOT NULL,
    track_label                 text        NOT NULL,
    asset_id                    uuid        NOT NULL,
    is_default                  boolean     NOT NULL DEFAULT false,
    is_forced                   boolean     NOT NULL DEFAULT false,
    is_hearing_impaired         boolean     NOT NULL DEFAULT false,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_subtitle_track PRIMARY KEY (subtitle_track_id),
    CONSTRAINT fk_subtitle_track_title_title_id FOREIGN KEY (title_id) REFERENCES title (title_id) ON DELETE CASCADE,
    CONSTRAINT fk_subtitle_track_asset_asset_id FOREIGN KEY (asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_subtitle_track_title_id_sort_order UNIQUE (title_id, sort_order),
    CONSTRAINT ck_subtitle_track_language_code CHECK (language_code ~ '^[a-z]{3}$')
);

-- ------------------------------------------------------------------ menu

CREATE TABLE IF NOT EXISTS menu (
    menu_id                     uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    menu_name                   text        NOT NULL,
    menu_kind                   text        NOT NULL DEFAULT 'full_screen',
    background_asset_id         uuid        NULL,
    music_asset_id              uuid        NULL,
    loop_duration_ms            bigint      NULL,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    row_version                 integer     NOT NULL DEFAULT 1,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_menu PRIMARY KEY (menu_id),
    CONSTRAINT fk_menu_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT fk_menu_asset_background_asset_id FOREIGN KEY (background_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT fk_menu_asset_music_asset_id FOREIGN KEY (music_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_menu_project_id_menu_name UNIQUE (project_id, menu_name),
    CONSTRAINT ck_menu_menu_kind CHECK (menu_kind IN ('full_screen', 'pop_up'))
);

-- ------------------------------------------------------------------ menu_page

CREATE TABLE IF NOT EXISTS menu_page (
    menu_page_id                uuid        NOT NULL DEFAULT gen_random_uuid(),
    menu_id                     uuid        NOT NULL,
    page_number                 integer     NOT NULL,
    page_name                   text        NOT NULL,
    background_asset_id         uuid        NULL,
    default_element_id          uuid        NULL,
    settings                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_menu_page PRIMARY KEY (menu_page_id),
    CONSTRAINT fk_menu_page_menu_menu_id FOREIGN KEY (menu_id) REFERENCES menu (menu_id) ON DELETE CASCADE,
    CONSTRAINT fk_menu_page_asset_background_asset_id FOREIGN KEY (background_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_menu_page_menu_id_page_number UNIQUE (menu_id, page_number),
    CONSTRAINT ck_menu_page_page_number CHECK (page_number >= 0 AND page_number <= 254)
);

-- ------------------------------------------------------------------ menu_element (buttons, text, images)

CREATE TABLE IF NOT EXISTS menu_element (
    menu_element_id             uuid        NOT NULL DEFAULT gen_random_uuid(),
    menu_page_id                uuid        NOT NULL,
    element_kind                text        NOT NULL,
    element_name                text        NOT NULL,
    x                           integer     NOT NULL,
    y                           integer     NOT NULL,
    width                       integer     NOT NULL,
    height                      integer     NOT NULL,
    z_order                     integer     NOT NULL DEFAULT 0,
    label_text                  text        NULL,
    style                       jsonb       NOT NULL DEFAULT '{}'::jsonb,
    normal_asset_id             uuid        NULL,
    selected_asset_id           uuid        NULL,
    activated_asset_id          uuid        NULL,
    up_element_id               uuid        NULL,
    down_element_id             uuid        NULL,
    left_element_id             uuid        NULL,
    right_element_id            uuid        NULL,
    action                      jsonb       NULL,
    is_auto_action              boolean     NOT NULL DEFAULT false,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_menu_element PRIMARY KEY (menu_element_id),
    CONSTRAINT fk_menu_element_menu_page_menu_page_id FOREIGN KEY (menu_page_id) REFERENCES menu_page (menu_page_id) ON DELETE CASCADE,
    CONSTRAINT fk_menu_element_asset_normal_asset_id FOREIGN KEY (normal_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT fk_menu_element_asset_selected_asset_id FOREIGN KEY (selected_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT fk_menu_element_asset_activated_asset_id FOREIGN KEY (activated_asset_id) REFERENCES asset (asset_id),
    CONSTRAINT uq_menu_element_menu_page_id_element_name UNIQUE (menu_page_id, element_name),
    CONSTRAINT ck_menu_element_element_kind CHECK (element_kind IN ('button', 'text', 'image')),
    CONSTRAINT ck_menu_element_geometry CHECK (
        x >= 0 AND y >= 0 AND width > 0 AND height > 0 AND x + width <= 1920 AND y + height <= 1080),
    CONSTRAINT ck_menu_element_button_action CHECK (element_kind <> 'button' OR action IS NOT NULL)
);

CREATE INDEX IF NOT EXISTS ix_menu_element_menu_page_id ON menu_element (menu_page_id);

-- ------------------------------------------------------------------ build and build_artifact

CREATE TABLE IF NOT EXISTS build (
    build_id                    uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    build_status                text        NOT NULL DEFAULT 'running',
    started_date_time           timestamptz NOT NULL DEFAULT now(),
    finished_date_time          timestamptz NULL,
    machine_name                text        NOT NULL,
    project_fingerprint         text        NOT NULL,
    iso_path                    text        NULL,
    iso_size_bytes              bigint      NULL,
    iso_sha256                  text        NULL,
    summary                     jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_build PRIMARY KEY (build_id),
    CONSTRAINT fk_build_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT ck_build_build_status CHECK (build_status IN ('running', 'succeeded', 'failed', 'cancelled'))
);

CREATE TABLE IF NOT EXISTS build_artifact (
    build_artifact_id           uuid        NOT NULL DEFAULT gen_random_uuid(),
    project_id                  uuid        NOT NULL,
    stage_name                  text        NOT NULL,
    artifact_key                text        NOT NULL,
    input_fingerprint           text        NOT NULL,
    output_path                 text        NOT NULL,
    output_size_bytes           bigint      NOT NULL,
    output_sha256               text        NULL,
    tool_versions               jsonb       NOT NULL DEFAULT '{}'::jsonb,
    details                     jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_build_artifact PRIMARY KEY (build_artifact_id),
    CONSTRAINT fk_build_artifact_project_project_id FOREIGN KEY (project_id) REFERENCES project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_build_artifact_project_id_stage_name_artifact_key UNIQUE (project_id, stage_name, artifact_key)
);

CREATE TABLE IF NOT EXISTS validation_result (
    validation_result_id        uuid        NOT NULL DEFAULT gen_random_uuid(),
    build_id                    uuid        NOT NULL,
    check_name                  text        NOT NULL,
    check_status                text        NOT NULL,
    detail                      text        NULL,
    evidence                    jsonb       NOT NULL DEFAULT '{}'::jsonb,
    created_by                  text        NOT NULL,
    created_date                timestamptz NOT NULL DEFAULT now(),
    modified_by                 text        NOT NULL,
    modified_date               timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_validation_result PRIMARY KEY (validation_result_id),
    CONSTRAINT fk_validation_result_build_build_id FOREIGN KEY (build_id) REFERENCES build (build_id) ON DELETE CASCADE,
    CONSTRAINT ck_validation_result_check_status CHECK (check_status IN ('passed', 'failed', 'warning', 'skipped', 'manual'))
);

-- ------------------------------------------------------------------ deferred foreign keys (cycles)

DO $fk$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_project_menu_first_play_menu_id'
                   AND connamespace = current_schema()::regnamespace) THEN
        ALTER TABLE project ADD CONSTRAINT fk_project_menu_first_play_menu_id
            FOREIGN KEY (first_play_menu_id) REFERENCES menu (menu_id) DEFERRABLE INITIALLY DEFERRED;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_project_menu_top_menu_id'
                   AND connamespace = current_schema()::regnamespace) THEN
        ALTER TABLE project ADD CONSTRAINT fk_project_menu_top_menu_id
            FOREIGN KEY (top_menu_id) REFERENCES menu (menu_id) DEFERRABLE INITIALLY DEFERRED;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_menu_page_menu_element_default_element_id'
                   AND connamespace = current_schema()::regnamespace) THEN
        ALTER TABLE menu_page ADD CONSTRAINT fk_menu_page_menu_element_default_element_id
            FOREIGN KEY (default_element_id) REFERENCES menu_element (menu_element_id) DEFERRABLE INITIALLY DEFERRED;
    END IF;
END
$fk$;
