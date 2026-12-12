# Release process

## Scope

Producing, verifying, documenting and burning a disc image built with Blu Ray Maker Pro 9000, and its supporting
artifacts. (Releasing the tool itself is described in `CONTRIBUTING.md`.)

## Requirements

1. **[RECOMMENDED]** The disc is built from the database project with scripted steps, no hand edits. The database is
   the source of truth; the project's deterministic export (`bdmaker project export`) is committed to the production's
   repository for review and recovery. Writes to a production database follow
   `Project Specific Guidelines/STUDIO_DATABASE_GUIDELINES.md` (**[TOOL-ENFORCED]** write guard).
2. **[RECOMMENDED]** Reproducibility: the build records source fingerprints, project-subtree hash, tool versions and
   command lines per stage. Rebuilding from the same inputs, config and tool versions must produce the same BDMV file set.
   Bit-identity of re-encodes and of the ISO container (UDF timestamps/UUIDs) is **not guaranteed**, so reproducibility is
   checked with a per-file SHA-256 manifest of the BDMV tree; the shipped image's own SHA-256 is what is published.
3. **[RECOMMENDED]** Release artifacts: image, authored BDMV folder, `.sha256` of the image, content manifest, source
   inventory, capacity report, video/audio encoding report, menu screenshots and previews, navigation map, chapter
   listing, supplement listing, source attribution and rights report, validation report, compatibility matrix, known
   limitations, burning instructions, manual hardware checklist.
4. **[RECOMMENDED]** Pre-release gate: all automated tests pass; structural and software validation pass; capacity within
   disc-capacity.md; no assets without cleared rights; sources unchanged; open production decisions resolved or listed;
   every claim worded per compatibility.md.
5. **[RECOMMENDED]** Burning, buying media and publishing an image are deliberate steps, never side effects of a build.
   The build produces an image; burning is a separate act.
6. **[RECOMMENDED]** Final output is written atomically (temp name, then rename); an incomplete image must never carry
   the final name. SHA-256 is computed after the final rename and stored beside the image.
7. **[DECISION]** The image is UDF 2.50. Today the tool writes the disc folder (`bdmaker disc build`) and a helper
   script packs it: `scripts/disc/make-udf-iso.ps1` uses the Windows IMAPI2 file-system image builder, which writes UDF
   2.50 directly from a folder tree. (`mkudffs` in udftools 2.3 offers UDF 2.50 only for write-once media types and
   Linux mounts those images read-only, so "format, loop-mount, copy" cannot fill a 2.50 image; tsMuxer's ISO writer is
   another candidate.) A native, cross-platform image writer is on the roadmap. Whatever writes the image is
   validated for UDF revision and BDMV layout before use (see Validation).
8. **[RECOMMENDED / UNVERIFIED]** Burn guidance (forum-grade, not spec): BD-R SL HTL, reputable brand; low to moderate
   speed (4x-6x recommended by forum sources; lower is not shown to be better); burn **without** defect management/spare
   areas or re-budget; use the UDF 2.50 image as-is (no re-mastering); finalize/close the disc; **verify after burn** by
   reading back and comparing the SHA-256 of the disc's recorded area (image length) with the image.
9. **[RECOMMENDED]** Release notes state exactly what was verified (structural, software, which hardware) and what is
   unverified; the manual hardware checklist (quality-assurance.md) ships with the release.

## Recommended practices

- Tag the disc release in the production's repository; record the image SHA-256, database export hash and tool versions
  (including the Blu Ray Maker Pro 9000 version) in its changelog.
- Keep the last-known-good image and its manifest; never overwrite a validated build with an unvalidated one.
- Build from a clean workspace stage for the final run (stale caches only reused when fingerprints match).
- Label each test disc with version and checksum prefix.

## Prohibited / discouraged practices

- Claiming "burn-ready" before validation passes.
- Releasing an image whose size exceeds the budget or whose checksum is not recorded; editing an image after hashing.
- Hand-assembling the BDMV or patching the image.
- Speed, media or burner claims presented as facts when they are forum-grade.
- Publishing the image or sources without the rights holders' permission.

## Rationale

A disc cannot be patched after burning, so the cost of an unverified claim is a wasted disc and a wrong statement. Hashing
the BDMV tree (not only the container) lets a rebuild be compared meaningfully even when UDF metadata differs.

## Implementation examples

Build and checksum (PowerShell; the clips are the tsMuxeR outputs, the plan is the disc plan JSON):
```
bdmaker doctor
bdmaker disc inject-ig --plan disc-plan.json --clips clips --out clips-ig     # only for a plan with an in-film menu
bdmaker disc build     --plan disc-plan.json --clips clips-ig --out disc
pwsh -File scripts/disc/make-udf-iso.ps1 -Source disc -Destination output/MY_DISC.iso -VolumeName MY_DISC
Get-FileHash -Algorithm SHA256 output/MY_DISC.iso | ForEach-Object { "$($_.Hash.ToLower())  MY_DISC.iso" } | Set-Content -Encoding ascii output/MY_DISC.iso.sha256
```
On Linux: `sha256sum MY_DISC.iso > MY_DISC.iso.sha256`.
BDMV tree manifest: `Get-ChildItem -Recurse -File BDMV,CERTIFICATE | Get-FileHash -Algorithm SHA256` (or
`find BDMV CERTIFICATE -type f -exec sha256sum {} +`) saved with the build.
Mount/inspect: `Mount-DiskImage -ImagePath <iso> -StorageType ISO` (read-only) on Windows, or
`sudo mount -o loop,ro,uid=$(id -u) <iso> /mnt/iso` on Linux, then run the libbluray tools on the mounted tree.
Burning on Windows: insert a blank BD-R SL (25 GB, HTL); in the burning software choose "write image file", select the
image; write it as-is; speed 4x (RECOMMENDED, UNVERIFIED); verify after burn on; finalize/close; eject; record media
brand, burner, speed, date; then run the hardware checklist.
Burning on Linux: GNU xorriso (for example `xorriso -as cdrecord -v dev=/dev/sr0 speed=4 -dao <iso>`), then
`xorriso -indev /dev/sr0 -check_media --` and a raw read-back of the image length compared with the `.sha256`. A
Linux machine or VM reads the whole recorded area; Windows reads a mounted disc only up to the file system's end, so a
raw read-back from Windows can stop a few hundred sectors short of the image length.

## Validation procedure

1. Every build step completes without error; logs are retained.
2. Image size <= 25,025,314,816 bytes and within the planned margin; compare to the capacity report.
3. Mount the image read-only; confirm UDF revision 2.50 and the BDMV layout (`udfinfo` from udftools reports `udfrev`;
   the tool's proof of concept used it, see `docs/testing/poc-report.md`); run the structural suite
   (quality-assurance.md) on the mounted tree.
4. Compare the BDMV tree file hashes with the staging folder; confirm CERTIFICATE and BACKUP exist and AACS does not.
5. Recompute the image SHA-256 and match the `.sha256` file; store it in the release report and changelog.
6. Source fingerprints unchanged (asset-management.md).
7. Confirm the release report lists verified, software-only and unverified items, with the manual hardware checklist.
8. If a disc is burned: read back and verify, then run the hardware checklist and update the matrix.

## References

- [disc-capacity.md](disc-capacity.md), [quality-assurance.md](quality-assurance.md), [compatibility.md](compatibility.md),
  [asset-management.md](asset-management.md); research: [compatibility.md](../research/compatibility.md) sections 1-2,
  [disc-capacity.md](../research/disc-capacity.md) section 1; `Project Specific Guidelines/` (database, architecture).
