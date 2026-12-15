# Handoff: WD Passport organize & flash-drive merge

**For the next agent.** Read this before touching the user's drives.

**Last updated:** 2026-12-15  
**Repo:** `/home/rockiesmagicnumber/Repos/file-reorganizer`

---

## Current status (2026-12-15)

| Step | Status |
|------|--------|
| **Backup** | **Verified** — re-run after initial rsync exit 23; user confirmed complete |
| **Drive repair** | **chkdsk** run in **win10** VM (USB passthrough); 12 former I/O-error paths resolved or removed |
| **Phase 1 (`--copy`)** | **Complete** — exit 0, 2026-05-31 ~2h; **12,574** imports; `Processed/` ~**41 GB** |
| **Errors cleanup** | **Done** — deduped `SokkaCorp/Errors/Misc/` (24 files removed, ~25 GB freed) |
| **Camera.zip manual extract** | **Done** — 2026-06-01; **228** new imports, **372** MD5 dup skips (already in manifest from Phase 1 loose files) |
| **Consolidation run** (move, no `--copy`) | **Ran exit 0** (2026-06-02 ~1h06m) but that specific pass used `--on-duplicate skip`, so it only logged skips without clearing anything. |
| **Legacy dedupe cleanup** | **Done** — 2026-06-02, ~22:00–23:15, `--on-duplicate quarantine`. **67,225** duplicate sources moved into `SokkaCorp/Duplicates/` (**227 GB**). All top-level legacy trip folders are now empty. **Re-run 2026-07-10 confirmed as a no-op** (0 new files touched, exit 0) — nothing left to quarantine. **Note:** the previous version of this doc said this step was "not started" — that was stale; the work had already happened, just not logged here. |
| **Tool changes (2026-12-11)** | CLI + Core retargeted to **net10.0**; layout reorganized to `{out}/SokkaCorp/MediaLibrary/…` with tool internals in `_state/`; `Original/` removed; copy-mode quarantine no longer re-copies duplicates on re-runs. Verified on a `~/Downloads` test output (`~/DownloadsOrganized`). |
| **Layout migration on Passport** | **Done 2026-12-10** — ran with an empty `--source`; `MediaLibrary/` moved to `SokkaCorp/MediaLibrary/`, manifest rewritten (12,802 paths, all exist on disk, 0 warnings/errors). Pre-migration manifest kept as `_state/jsonBackup.json.pre-migration.bak` and at `~/jsonBackup.passport.json`. |
| **Tool change (2026-12-14)** | Directory skips added for `.Spotlight-V100`, `.fseventsd`, `.TemporaryItems`, `.DocumentRevisions-V100`; file skips for `._*`, `.DS_Store`, `Thumbs.db` (commit `d8b156b`). |
| **Phase 2** (flash merge) | **Done 2026-12-14/15** — 11 drives processed, **8 net new files** (library now **12,810**). User confirmed those were all the drives; if more resurface, handle them then. See "Phase 2 results". |

> **Paths in the history above** (`SokkaCorp/Errors/…`, `SokkaCorp/Duplicates/`, `MediaLibrary/Processed/`) describe the layout *as it was when those steps ran*. After migration, prepend `SokkaCorp/MediaLibrary/` and note `Logs/`, `Unzipped/`, `jsonBackup.json` live under `_state/`.

### Phase 2 results (2026-12-14/15)

Almost everything on the flash drives was already in the library from earlier passes. Method per drive: scan read-only, then (where the drive mixed media with vendor software) **stage** only the wanted files to a scratch folder *outside* `SokkaCorp/`, run the tool on the stage with `--copy --track --on-duplicate skip` (no `--interactive`, so no wipe prompt), reconcile counts (processed = skipped + imported; manifest growth = imports), then delete the stage. No flash drive was wiped or modified, except removing the tool's own leftover files from `USB20FD` (below).

| Drive (label) | Outcome |
|---|---|
| `HP v100w` (1.9 GB) | **Skipped** — 2010 geophysical instrument logs (`.ipr`/`.log`, "NEWDAS 4.10"), not media; user chose to skip |
| `USB DISK` (1.9 GB) | Empty |
| `Lexar` (3.7 GB) | 2,229 content files: **6 new** (5 photos from `Pictures/`, `_disk_id.pod`), 2,223 dups |
| `2094-D1F3` (3.7 GB) | 148 photos staged: **0 new**. SanDisk software left out |
| `2094-B18F` (3.7 GB) | 2,322 files staged: **0 new** |
| `ESD-USB` (32 GB part.) | **Skipped** — Windows install image |
| `F19E-9426` (15 GB) | 12 `.MOV` all dups; business-card PDF **1 new** → `Misc/2021/11/04/` |
| `88D3-AD3D` (15 GB) | Jim memorial project → **archived**, not imported |
| `USB20FD` (15 GB) | `Chris Memorial.m4v` → **archived**; deleted the tool's leftovers `MediaReorganizer.zip` (0 B) and `FOUND.000/FILE0000.CHK` (recovered fragment of an old publish build) |
| `Lexar` (15 GB, 2nd drive) | 2,790 files staged: **1 new** (`Recipes/Side Dishes/Crispy Potato Roast.odt` → `Misc/2013/09/21/`). `Pictures/Dad's Memorial/` SHA-256-matched the archive exactly (skipped); `HP Downloads/` installer and `.lnk` shortcuts left out |
| `389A-AFEA` (7.5 GB) | Extended Jim memorial (2 `.m4v` + 390 slides, a superset of the 323 archived slides) → **archived** |

**`_archives/` (personal memorial material, deliberately not imported):** `/media/rockiesmagicnumber/My Passport/_archives/{88D3-AD3D-jim-memorial, USB20FD-chris-memorial, 389A-AFEA-jim-memorial-extended}` — 721 files. Importing would scatter slide images into `Photos/` and interviews into `Music/`. Copied to `/mnt/network-storage/Backups/My-Passport-archives-2026-12-15/` and checksum-verified (0 diffs). **`_archives/` sits at the Passport root, outside `SokkaCorp/`, so a run with `--source` set to the whole Passport would import it — don't do that, or move it first.**

**Tooling lessons:** FAT32 flash drives read at only ~4–5 MB/s, so large copies take many minutes (run them in the background). Staging with `rsync -rt` (preserves mtimes, which drive the Photos/Misc date folders) plus a size-only dry-run diff verified each stage. The tool does not skip vendor software (SanDisk `club_application`, `RunSanDiskSecureAccess_Win.exe`), so exclude it when staging.

### `$RECYCLE.BIN` audit (2026-07-11/12) — closed out

Ran a standalone read-only MD5 scan (not the app — it hard-skips `$RECYCLE.BIN` by name) of every file under `original-original/$RECYCLE.BIN` and its nested copies, against `jsonBackup.json`. Also independently verified the manifest itself: all 12,802 entries point into `Processed/`, none circular. Result: **29,161 files scanned, all accounted for** — 24,256 matched an existing manifest hash, 4,884 were pure OS metadata (`$I*` stubs, `._*` macOS sidecars), and exactly **3 unique files (1.8 MB) were genuinely new**: two Allstate insurance-claim PDFs (`ALFP126.pdf`, `JENNIFER_MARTIN3_...pdf`, both from 2015, deleted from an `F:` drive 2020-11-22) plus one empty 22-byte stub, each duplicated 7x across the nested `CHRISTMAS SMORES.doc/CHRISTMAS SMORES.doc/...` folder-loop bug. Also fully extracted and hash-verified the leftover `Wedding Photos 2-20200719T171437Z-001.zip` (36 real photos) — zero new content.

**User decision:** discard the Allstate PDFs rather than recover them (not photos/media, just old insurance paperwork). Deleted 2026-07-11/12:
- All 42 files (3 unique × 7 nested locations × `$R` content + `$I` metadata pairs) under the `CHRISTMAS SMORES.doc` recursion.
- 12 orphaned `$I*.zip` metadata-stub copies sitting in `SokkaCorp/Errors/Misc/` (leftover from an April 2026 import attempt that failed because `$I` files aren't valid zips despite the extension).

**`SokkaCorp/Duplicates/`** (67,225 files, 227 GB — every one with a verified twin in `Processed/`) was also deleted 2026-07-11/12 to reclaim space. Not required for the tool to function; `DirectoryManager` recreates it on demand next time something needs quarantining.

**Net result:** drive usage dropped from **390 GB → 164 GB used** (768 GB free). `Processed/` (41 GB) untouched throughout.

### What's actually left on the WD drive outside `MediaLibrary/`/`Original/`

- `original-original/` is now just empty legacy folder shells + `$RECYCLE.BIN`/System Volume Information OS internals (System Volume Information itself is ~38 KB, negligible — mostly index GUIDs, tracking logs, VSS restore-point data, and a chkdsk log from the 2026-05-31 drive repair). None of this is user media; the tool is designed to never import it.
- 12,608 legacy directories remain, mostly now-empty shells from the old trip-folder layout — cosmetic only, no space to reclaim by removing them.

### Logs on AllTheThings

| Log | Purpose |
|-----|---------|
| `_backup-rsync.log` | Backup |
| `_phase1-run.log` | Phase 1 `--copy` pass |
| `_camera-extract-organize.log` | Manual Camera.zip organize |
| `_phase1-consolidation-run.log` | Consolidation (move) pass — includes interrupted 2026-06-01 run + successful RE-RUN |

---

## Mission (remaining)

~~0. Layout migration~~ — **done 2026-12-10.**
~~1. Phase 2 flash merge~~ — **done 2026-12-14/15** (see "Phase 2 results"). If more drives resurface, repeat the per-drive method there.

Remaining, all optional and **ask the user first**:
1. **Camera zips:** `SokkaCorp/MediaLibrary/Errors/Misc/` holds 14 files / ~29 GB, mostly identical ~2.1 GB `Camera_20260418…zip` copies (the earlier "keep one" cleanup didn't hold, or later runs re-added them). Contents are already in `Processed/`.
2. Delete the now-empty legacy trip-folder shells (~12.6k dirs) — cosmetic only.
3. Raise the **`ZipProcessor` 1 GB uncompressed limit** (see Known issues).
4. Wiping the flash drives — never done; the user's call per drive.

~~Decide fate of `SokkaCorp/Duplicates/`~~ — **done 2026-07-11/12**, deleted, 226 GB reclaimed. See audit section above.

---

## Drives & paths

| Role | Path | Notes |
|------|------|--------|
| **Source / repo (WD)** | `/media/rockiesmagicnumber/My Passport` | **~170 GB** used; library at `SokkaCorp/MediaLibrary/` (12,810 files); memorial archives in `_archives/` |
| **Backup mirror (original folders)** | `/mnt/network-storage/Backups/My-Passport-2026-05-30/` (and `…-05-31/`) | sshfs mount of `192.168.1.5:/mnt/storage` — **not** on AllTheThings. Pre-library: the 05-31 mirror's `Processed/` is an empty skeleton. rsync from [`scripts/backup-my-passport.sh`](../scripts/backup-my-passport.sh) |
| **Library backup** | `/mnt/network-storage/Backups/My-Passport-library-2026-12-10/` | `Processed/` + `_state/` (12,812 files, 44 GB), taken right after migration, checksum-clean. Excludes `Errors/` |
| **Archives backup** | `/mnt/network-storage/Backups/My-Passport-archives-2026-12-15/` | copy of `_archives/` |
| **Release binary** | `MediaLibraryReorganizer/bin/Release/net10.0/MediaLibraryOrganizer` | Build from repo root (needs .NET 10 SDK) |
| **win10 VM (chkdsk)** | `qemu:///session`, disk `/mnt/network-storage/VMs/win10.qcow2` | See [`scripts/win10.xml`](../scripts/win10.xml), [`scripts/define-win10-vm.sh`](../scripts/define-win10-vm.sh) — **BIOS boot**, user session in virt-manager |

```bash
test -d "/media/rockiesmagicnumber/My Passport" && test -d "/mnt/network-storage/Backups/My-Passport-library-2026-12-10"
```

---

## Layout on passport

**Pre-migration layout (historical — the Passport was migrated 2026-12-10):**

```text
/media/rockiesmagicnumber/My Passport/
  MediaLibrary/
    Processed/              ← ~41 GB organized media
    SokkaCorp/
      Logs/
      jsonBackup.json       ← --track manifest
      Errors/Misc/
        Camera_20260418131012.zip   ← sole kept copy (~2.1 GB); contents mostly already in Processed
  Original/                 ← empty
  (legacy trip/event folders) ← empty shells
```

**Current layout (since 2026-12-10), plus `_archives/` at the drive root:**

```text
/media/rockiesmagicnumber/My Passport/
  SokkaCorp/
    MediaLibrary/
      Processed/{Photos,Videos,Music,Misc}/…
      Errors/Misc/Camera_20260418131012.zip
      Duplicates/            ← created on demand
      _state/
        Logs/
        Unzipped/            ← scratch
        jsonBackup.json      ← manifest (+ jsonBackup.json.pre-migration.bak after migration)
  Original/                  ← untouched if it exists; no longer created, scanner skips it
  _archives/                 ← memorial material, NOT in the library (see Phase 2 results)
```

### Layout migration (automatic on first run of the new build — completed on the Passport 2026-12-10; kept for reference)

`ToolLayoutMigrator` runs on startup regardless of `--copy`. It renames `MediaLibrary/` (and `MediaLibrary/SokkaCorp/*`) into `SokkaCorp/MediaLibrary/`, moves `Logs/`, `Unzipped/`, `jsonBackup.json` into `_state/`, and rewrites manifest paths only where the file exists at the new location (original kept as `.pre-migration.bak`). Same-drive renames, so near-instant. It was verified on a `~/Downloads` test output and then ran on the Passport 2026-12-10 (all manifest paths rewritten and present on disk).

To trigger it with nothing to import, point `--source` at a tiny empty folder and `--output` at the Passport. Then check: `MediaLibrary/` gone from the drive root; `SokkaCorp/MediaLibrary/Processed/` holds ~41 GB; first manifest path starts with `…/SokkaCorp/MediaLibrary/Processed/`; log in `_state/Logs/` shows no `[Warning]`/`[Error]` from the migrator. If paths look wrong, `--repopulate-json` rebuilds the manifest from `Processed/`.

**Back up the manifest before the first run** — the 2026-05-30 backup mirror predates the organized library and does not cover the migration.

---

## Step 2b — Manual large zip extract (pattern used for Camera.zip)

**Do not extract under `SokkaCorp/`** — same-drive scan skips the whole company directory (`IsUnderOutputTree`).

```bash
ZIP="/media/rockiesmagicnumber/My Passport/SokkaCorp/MediaLibrary/Errors/Misc/Camera_20260418131012.zip"   # pre-migration: …/MediaLibrary/SokkaCorp/Errors/Misc/…
EXTRACT="/media/rockiesmagicnumber/My Passport/_camera-extract"   # outside SokkaCorp/
mkdir -p "$EXTRACT"
unzip -o "$ZIP" -d "$EXTRACT"

./MediaLibraryReorganizer/bin/Release/net10.0/MediaLibraryOrganizer \
  --source "$EXTRACT" \
  --output "/media/rockiesmagicnumber/My Passport" \
  --track --on-duplicate skip

rm -rf "$EXTRACT"   # only after verifying imports / dup skips in log
```

---

## Step 2c — Consolidation run (2026-06-02)

**Scanner pass complete (exit 0)** but **`--on-duplicate skip` does not move or delete** sources already in `jsonBackup.json`. Phase 1 `--copy` already placed media under `MediaLibrary/Processed/{Photos,Videos,Music,Misc}/…`. This pass only logged skips; ~96k files still under `original-original/`.

**Next — legacy dedupe cleanup** (ask user):

```bash
./MediaLibraryReorganizer/bin/Release/net10.0/MediaLibraryOrganizer \
  --source "/media/rockiesmagicnumber/My Passport" \
  --output "/media/rockiesmagicnumber/My Passport" \
  --track \
  --on-duplicate quarantine \
  --interactive
```

Use `delete` instead of `quarantine` only with explicit approval (faster, no `Duplicates/` copies).

Reference — original consolidation command (skip-only; does not clear legacy):

```bash
./MediaLibraryReorganizer/bin/Release/net10.0/MediaLibraryOrganizer \
  --source "/media/rockiesmagicnumber/My Passport" \
  --output "/media/rockiesmagicnumber/My Passport" \
  --track \
  --on-duplicate skip \
  --interactive
```

Omit `--copy`. Omit `--interactive` only if unattended and errors → `SokkaCorp/MediaLibrary/Errors/` is acceptable.

---

## Step 3 — Phase 2: Merge flash drives

For each flash mount under `/media/rockiesmagicnumber/`:

```bash
./MediaLibraryReorganizer/bin/Release/net10.0/MediaLibraryOrganizer \
  --source "/media/rockiesmagicnumber/FLASH_MOUNT_NAME" \
  --output "/media/rockiesmagicnumber/My Passport" \
  --track \
  --on-duplicate skip \
  --interactive
```

On success, `--interactive` offers flash wipe (default **No**).

---

## Known issues / lessons

| Issue | Detail |
|-------|--------|
| **Copy-mode quarantine** | Fixed 2026-12-11: `--copy --on-duplicate quarantine` used to re-copy every duplicate into `Duplicates/` on each re-run (`_N_` suffixes). Now skips if `{md5}_{name}` already exists. |
| **Zip 1 GB limit** | `ZipProcessor.MaxUncompressedSize` = 1 GB — rejects legit **`Camera.zip`** (~2 GB uncompressed). No CLI override yet. Validation failure → copy to `SokkaCorp/MediaLibrary/Errors/`. Two Humble bundle zips (~1.5 GB each) hit this in the 2026-12-10 Downloads test; user decided to leave the limit alone for now. |
| **Duplicate Camera copies in Errors** | Phase 1 `--copy` + repeated nested paths copied same 2.1 GB zip many times; **cleaned 2026-06-01** (keep one). |
| **Corrupt `$I*.zip` stubs** | Windows temp fragments (~98 B) in legacy `Errors/Misc` — **removed**; safe to ignore if seen elsewhere. |
| **pgrep monitor false positive** | Background watch scripts matching `pgrep -af 'rsync.*My Passport'` or `MediaLibraryOrganizer` can match their own shell — use `pgrep -x rsync` or check finish markers in logs. |
| **USB / metadata stalls** | Occasional ~108 s `ProcessPhoto` waits = USB I/O retry, not CPU. |
| **win10 VM** | Legacy **MBR/BIOS** disk — use **SeaBIOS**, not OVMF. Session libvirt for USB; Spice USB redirect if host passthrough permission denied. |

---

## Safety rules (non-negotiable)

1. **Rollback:** `/mnt/network-storage/Backups/My-Passport-2026-05-30/` (original folders) and `/mnt/network-storage/Backups/My-Passport-library-2026-12-10/` (organized library + manifest) — ask before overwriting WD.
2. **No destructive ops** on WD (delete legacy folders, wipe, bulk rm) without **explicit user approval**.
3. **`--on-duplicate delete`** on same drive is OK **only** when `Processed/` already holds the manifest copy (post `--copy` dedupe). Do not use `delete` on first import of unknown files.
4. **Manual extract scratch** must live **outside** `SokkaCorp/` (and any legacy `Original/`).

---

## Ask the user before

- Consolidation run (drop `--copy`)
- Deleting empty legacy folders on WD
- Deleting the kept `Camera_*.zip` in Errors (photos largely already in `Processed`)
- Wiping a flash drive
- Any git commit or push

---

## Related docs

- [`AGENTS.md`](../AGENTS.md) — repo map, build, behavior
- [`README.md`](../README.md) — CLI reference
- [`scripts/backup-my-passport.sh`](../scripts/backup-my-passport.sh)
- [`scripts/phase1-after-backup.sh`](../scripts/phase1-after-backup.sh) — automation (backup gate + Phase 1)
