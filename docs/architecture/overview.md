# Architecture overview: Blu Ray Maker Pro 9000

```
            ┌──────────────────────┐        ┌───────────────────────────┐
 agents ───►│ bdmaker (CLI)       │        │ Blu Ray Maker Pro 9000 (Avalonia) │◄─── producer / editor
            └─────────┬────────────┘        └────────────┬──────────────┘
                      │   same application services (AppSupport DI)  │
                      ▼                                              ▼
   ┌───────────────────────────────────────────────────────────────────────────────┐
   │ Domain: Project, Title, Segment, Chapter, AudioTrack, SubtitleTrack, Menu,       │
   │         Page, Element(Button/Text/Image), Navigation, Action, EncodeProfile      │
   │         + validation (navigation graph, references, capacity)                    │
   ├──────────────────────────────┬──────────────────────────────┬───────────────────┤
   │ Authoring (pure)             │ Media (side effects)          │ Data.Postgres     │
   │ index.bdmv, MovieObject,     │ tool locator, ffprobe,        │ DataManager repos │
   │ MPLS, CLPI, sound.bdmv,      │ ffmpeg/x264 encodes, tsMuxeR, │ schema partials   │
   │ IG encoder, nav compiler,    │ UDF/ISO, libbluray + VLC      │                   │
   │ menu clip mux                │ validation, stage cache       │                   │
   └──────────────────────────────┴──────────────────────────────┴───────────────────┘
          │                                   │                           │
          ▼                                   ▼                           ▼
   BDMV bytes                     <Workspace:MediaRoot>/<project>/   PostgreSQL bdmaker(_dev)
```

## Build pipeline (target design)

The stages below are the planned `bdmaker build --project <slug>` pipeline. Today the authoring core is in place and
`bdmaker disc build` / `disc inject-ig` cover the author step from a disc plan and pre-muxed clips; the other stages
are open work (see [ROADMAP.md](../ROADMAP.md)).

1. **doctor**: tools present, versions recorded, workspace writable, free space.
2. **inventory/analyze**: probe every referenced asset; fingerprints; scan type, crop, loudness, scene cuts.
3. **plan**: capacity budget (exact bytes), per-title bitrate allocation, stage list with cache hits/misses.
4. **encode**: video (x264, BD-compliant per profile, IDR at chapter points), audio (AC-3/LPCM), subtitles (PG).
5. **supplements**: assemble new featurettes from edit decision lists stored in the project.
6. **menus**: render page graphics (same layout engine as the GUI), quantize to IG palette, encode IG streams,
   menu background video/audio, button sounds.
7. **navigation**: compile the project's menu/title graph into MovieObjects, index.bdmv, playlist marks.
8. **mux**: tsMuxeR for titles (m2ts + clpi + mpls); own muxer for menu clips (video + audio + IG) if needed.
9. **author**: assemble BDMV/ + CERTIFICATE/ (+ BACKUP copies) in the staging folder.
10. **iso**: UDF 2.50 image; size check against the BD-25 budget.
11. **validate**: structural (libbluray parsers), navigation (HDMV VM walk), stream checks, playback smoke (VLC).
12. **report**: manifest, capacity, encoding, chapters, navigation map, checksums.

Every stage records an input fingerprint in `build_artifact`; unchanged inputs are cache hits.

## Key decisions

- [ADR-0001](../decisions/0001-database-driven-csharp-authoring-tool.md): database-driven C# tool, GUI + CLI,
  projects in PostgreSQL.
- [ADR-0004](../decisions/0004-in-film-menu-button.md): always-on in-film menu button in every title.
- [ADR-0005](../decisions/0005-avalonia-gui-with-mdi.md): the GUI is Avalonia (Windows and Linux) with classic MDI
  windows, replacing WPF.
- Menu technology: HDMV interactive graphics, not BD-J (proof of concept in
  [poc-report.md](../testing/poc-report.md)). ADR numbers 0002 and 0003 were production decisions and are not part of
  this repository.
