# Archival preservation and editorial integrity

## Scope

How a release treats films and supporting material as archival documents: fidelity to the originals, documentation
of every change, handling of uncertainty, and the rules for newly assembled supplements. Most useful for
retrospectives, restorations and catalogue releases. Complements asset-management.md (file protection and rights).

## Requirements

1. **[RECOMMENDED]** Complete films only: no removed scenes, no removed or trimmed credits. The only trim that fits
   this rule is removing non-feature material (for example DVD extras that follow the feature in an old rip), and
   that trim is documented with its timecode.
2. **[RECOMMENDED]** Preserve original aspect ratio, framing, color, artistic intent and audio presentation. Required
   conversions (field signalling, scaling for legal formats, SAR, matrix) use the least destructive path and are
   documented per title in the production's encoding report.
3. **[RECOMMENDED]** No upscaling SD to HD; no aggressive denoise or sharpening; no frame interpolation; no generative
   restoration or AI inpainting; do not "repair" DV dropouts, ASP blocking, grain or letterbox artifacts beyond a
   documented, minimal, reversible-in-principle step.
4. **[RECOMMENDED]** Never fabricate history, interviews, quotes, footage, dates, credits or attributions. Titles,
   years and production numbers come from the production's inventory and its evidence (existing caption files, store
   pages, prior inventories). Unknown facts are written as unknown.
5. **[RECOMMENDED]** Uncertainty is documented where it arises (inventory, manifest, report): what is uncertain, what
   evidence exists, what was decided and by whom. Material whose rights or accuracy cannot be verified is excluded.
6. **[RECOMMENDED]** Version decisions are recorded, not assumed: when a film exists in several cuts (for example a
   later final and an earlier, longer cut with its own commentary), which one is the feature and whether another ships
   as a supplement is a recorded production decision. Do not choose the "largest" or "newest" file by default.
7. **[RECOMMENDED]** Newly assembled supplements are built only from existing archival material, with title cards,
   balanced audio and credits; any text card describing events is sourced from verified production records or the
   rights holder's own statements, and labeled with its source.
8. **[RECOMMENDED]** A modern restoration chosen as a title's master (for example a deinterlaced, up-scaled master
   with new credits) is presented as that restoration, not as the original release.
9. **[RECOMMENDED]** Every build records tool versions, command lines and source fingerprints so the processing is
   reconstructable; per-film processing notes ship in the encoding report.
10. **[RECOMMENDED]** Keep a lossless or highest-quality intermediate for each title only in the workspace (not in git),
    so a re-encode never goes through a lossy generation.

## Recommended practices

- Log known defects of each source and decide, per defect, "leave" or "document and fix minimally".
- Treat old DVD rips as reference/last-resort sources; prefer original DV, final exports and masters.
- Keep supplement edits non-destructive (EDLs/project data in the database; sources untouched).
- Chapter marks follow scene and narrative structure, not only regular intervals; verified against the actual cut.
- Make credits legible: readable duration, inside title safe.

## Prohibited / discouraged practices

- Reconstructing missing footage or "improving" performances, audio or color; synthetic voices or generated interviews.
- Re-timing or trimming a film to save bytes; cropping letterbox/windowbox in a way that changes framing, other than
  documented aspect-preserving reframing (for example a 1.68:1 picture placed in 16:9 with its ratio kept).
- Inventing release/premiere dates or cast statements; embellished "about" text.
- Mixing music or imagery of unclear provenance into supplements or menus.

## Rationale

For a retrospective release, the value is authenticity, and the disc may be the only archive some material has.
Every alteration must be minimal, justified and discoverable, and gaps in knowledge must stay visible rather than be
filled with plausible fiction.

## Implementation examples

Processing record per title (in the encoding report): source path + fingerprint; chosen version and reason; chain
(`ffmpeg` filters, x264 settings, audio chain); deviations from the original (for example "29.97p signalled as 480i
fake-interlaced; crop 720x428, scale to 666x480, pad 27 px, SAR 40:33; no denoise"); known defects left as is; open
questions.
Uncertainty note format: `UNKNOWN: <fact>. Evidence: <files/notes>. Decision: <what the disc says> by <who/date>.`
"About the collection" text: only statements traceable to a manifest source.

## Validation procedure

1. Runtime and content check: each feature's disc duration equals the chosen source's feature duration (within one
   frame), end credits fully present, first/last frame compared to source.
2. Side-by-side visual comparison at several points per film (source vs authored); confirm aspect, framing, color, no
   interpolation or denoise artifacts.
3. Review every text card and menu "About" string against the manifest; flag any claim without a source.
4. Verify the encoding report lists every deviation and every open question for each title; open decisions are listed
   in the release report as unresolved.
5. Source fingerprints unchanged (asset-management.md validation 1).

## References

- [video-encoding.md](video-encoding.md), [asset-management.md](asset-management.md),
  [../research/video-encoding.md](../research/video-encoding.md).
