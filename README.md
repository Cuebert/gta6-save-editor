# StorySave for Windows

[Download StorySave for Windows x64](https://github.com/Cuebert/gta6-save-editor/releases/latest/download/StorySave-Windows-x64.zip)

StorySave opens and writes GTA VI Xbox Series story saves used by VIctory and XCL. It runs offline on Windows x64. Keep the two executables beside the `lib`, `runtime` and `vendor` directories. The package includes its Node.js runtime. The Windows front ends use the system .NET Framework 4.x.

## Open a save

1. Run **StorySave.exe**. Use **Find saves…** on your runtime’s data or provider folder, or browse to a VIctory `manifest`, numbered story blob, XCL story blob, raw ASAV, or StorySave archive. A slot folder path can also be pasted into **Save source**. Discovery shows the current readable committed revision. To inspect an older preserved revision, open its manifest directly.
2. For authenticated inspection or edits, use **Title image → Browse…** and select your local Xbox `game_scarlett_master.exe` for build 1.0.2.1. The image must match SHA-256 `e95020b2fa4a721db3df59fdecf75621730ac559d8835252f6c3b658d5a08993`. The codec reads its parameters into memory. It does not launch the image. Header inspection, backup and transport work without it.
3. Choose **Inspect**. The green cells in **Game state** show the available editable values. **Slot and title** contains the ASAV title, slot ID, provider display name and actual save timestamp in UTC. The world clock and checkpoint time have their own fields.
4. Change a value and choose **Preview edits…**. Choose a new archive filename and review the change list. **OK** rechecks the source against the preview and writes the verified copy.
5. To install, inspect the resulting archive, choose **Install slot…**, select the runtime and point to its provider folder. Use a fresh staging provider to try a copy when a slot with the same name already exists. **Back up…** and **Restore backup…** work with complete portable slot archives. **Export data…** writes a packed ASAV or, after full validation, the decoded JSAV. A decoded JSAV contains private game state and is for inspection.

**Use story donor…** takes the complete story snapshot from a second compatible save. It carries the donor’s progress, checkpoint, inventory, clocks, position and unknown story fields together. Use it to resume a known saved point. The preview identifies the donor. For an already decoded JSAV, select its matching 368-byte ASAV story header when prompted. The header supplies the donor title, timestamp and slot summary. The editor checks both inputs independently. A detached header does not cryptographically bind the supplied JSAV, so choose the pair from the same export. Independent mission-completion and checkpoint-selection switches have no verified mapping in this release.

## Agent CLI

Run from the extracted StorySave directory. Replace the paths in these PowerShell examples with your files. An existing staging directory is sufficient for the restore example.

```powershell
$cli = '.\storysave-cli.exe'
$env:STORYSAVE_IMAGE = 'D:\Games\GTA VI\game_scarlett_master.exe'
& $cli discover --root 'D:\RuntimeData\saves'
& $cli inspect --input 'D:\Slots\autosave.viss'
& $cli validate --input 'D:\Slots\autosave.viss'

$edit = @('edit','--input','D:\Slots\autosave.viss','--set','clockMinute=23',
          '--set','checkpointMinute=17','--out','D:\Slots\evening.viss')
$preview = & $cli @edit --dry-run | ConvertFrom-Json
if ($LASTEXITCODE -eq 0) { & $cli @edit --expect $preview.result.planSha256 }
& $cli restore --input 'D:\Slots\evening.viss' --format victory --out 'D:\StagingProvider'
```

To build a Chapter 4 slot from the Company Cars decoded example, use its JSAV and matching ASAV header with a saved Xbox manual slot as the template. The following PowerShell example previews the three inventory edits and writes the verified result to a new archive.

```powershell
$chapter = @('progress','--input','D:\Slots\manual.viss',
             '--donor','D:\Donor\SARC0001','--donor-header','D:\Donor\ps5-header.bin',
             '--slot','SARC0001','--set','item.0.ammo_pistol=93',
             '--set','item.0.ammo_rifle=295','--set','item.0.ammo_smg=247',
             '--out','D:\Slots\Company-Cars.viss')
$preview = & $cli @chapter --dry-run | ConvertFrom-Json
if ($LASTEXITCODE -eq 0) { & $cli @chapter --expect $preview.result.planSha256 }
```

| Command | Arguments and result |
| --- | --- |
| `help` | Lists commands and recognized game-state field names. |
| `discover` | `--root DIR`. Recursively lists story slots and archives in deterministic path order. Check `result.issues` for unreadable or damaged entries. |
| `inspect` | `--input SOURCE [--image EXE]`. Metadata, blob names, checks and hashes. With an image, includes verified field ranges, completion-record count, saved player position and the checkpoint-save flag when present. |
| `validate` | `--input SOURCE --image EXE`. Verifies the complete supported story, including its 32-byte trailer, LZ4 output and indexed JSAV document. The environment setting can supply the image instead. |
| `copy` / `export` | `--input SOURCE [--format archive\|asav\|victory\|xcl] [--out PATH]`. Both support those four representations. Additionally, `export --format jsav` with an image writes the exact decoded indexed document and returns `decodedSha256`. The default is an archive. Raw ASAV export drops provider metadata and companion blobs by design. |
| `backup` | `--input SOURCE [--out FILE]`. Creates a checksummed `.viss` with the logical manifest and all enumerated blobs. |
| `import` | `--input SOURCE [--format victory\|xcl] --out PROVIDER_DIR`. Creates an unused native slot under that directory. Default runtime is VIctory. |
| `restore` | Same destination arguments as import. Requires an intact `.viss` archive. |
| `edit` | `--input SOURCE`, image, one or more changes and optional format/output. Changes are `--set FIELD=INTEGER` (repeatable), `--slot SARCnnnn`, `--title TEXT`, `--display TEXT`, or `--saved-at UNIX_SECONDS`. |
| `progress` | `--input RECIPIENT --donor SOURCE`, image and optional edit/output arguments. Copies the donor snapshot with the recipient slot ID and provider display as defaults. For an already decoded JSAV, add `--donor-header FILE` and use an authenticated Xbox slot of the same manual/autosave class as the template. The editor compresses, protects, signs and reopens the new slot using the local image. Checks the ordered JSAV block identities and slot class. Returns both story summaries in the preview. |

All write commands accept `--dry-run`, `--out` and `--expect PLAN_SHA256`. A dry run builds and verifies the proposed bytes in memory and returns the resolved destination. Archive/file output defaults to a **new** `SARCnnnn.COMMAND.viss` or the selected raw format’s extension in the working directory. Native output requires an existing provider or staging directory. StorySave returns the exact new child path. Native VIctory exports start at `v1`; revisions belong to the provider. Existing targets are refused. File commits use a same-volume hard link to publish complete bytes and require a filesystem with hard-link support such as NTFS.

The CLI writes one UTF-8 JSON object and newline to stdout. Success is `{"apiVersion":1,"ok":true,"result":{...}}`. Failure is `{"apiVersion":1,"ok":false,"error":{"code":"validation","message":"..."}}`. Branch on the exit code and stable `error.code`. Message wording can change. Source and output paths in local results may be personal.

| Exit | Meaning |
| --- | --- |
| 0 | Success, including a valid dry run. |
| 2 | Command usage, required argument or field syntax (`usage`). |
| 3 | Invalid/unsupported data, ambiguous field, output collision or preview mismatch (`validation`). |
| 4 | Filesystem/runtime access failure (`io`). |

### Editable fields

| Field | Values and behavior |
| --- | --- |
| `clockHour`, `clockMinute`, `clockSecond` | 0–23, 0–59, 0–59. Both saved game-clock records must agree. Both change together. |
| `checkpointHour`, `checkpointMinute` | 0–23, 0–59. Edits the time-of-day checkpoint script record. The effect depends on when a mission uses that record. |
| `cash`, `stash` | Integers within the per-save range reported by `inspect`. Enabled only for a corroborated wallet/stash mapping. Updates quantity and its mapped statistics together. The manual Gone Fishing save exposed both. Neither Prologue revision qualified. |
| `item.N.ammo_KIND` | Changes the quantity of an existing registered stack. `inspect` lists editable keys and integer ranges per inventory. Supported kinds are pistol, rifle, SMG, shotgun, sniper and revolver. For example, `--set item.0.ammo_pistol=93`. Inventory numbers come from the save. The editor requires a unique matching row, saves the original item identity and refuses missing or ambiguous stacks. |
| Slot and labels | Manual IDs `SARC0000`–`SARC0014` can be moved to another manual ID. `SARC0015` is the autosave. The title and provider display are separate fields. The ASAV title can differ from the label generated by the game menu. |

## Format and compatibility evidence

Tested November 26, 2026 with three unique real Xbox story blobs. The local renderer corpus contained two distinct Prologue autosave revisions and a separately sourced Gone Fishing manual slot. Duplicate provider trees were counted once. No account ID is hardcoded. Compatibility with other title images, protected format variants, retail Xbox cloud containers, stock console import, PS5 saves and other runtime layouts is unverified.

* **Provider.** VIctory stores a length-prefixed UTF-8 manifest and numbered blobs in a committed version directory. The slot directory uses the exact-name FNV-1a suffix. XCL stores a display string and named blobs in a `b` directory beneath its provider. The editor converted all three real pairs to the XCL layout and reopened them. The live game test used VIctory.
* **ASAV.** The three game-data blobs share a 0x170-byte ASAV v2 kind-1 mode-3 header. Checked sizes cover a protected, padded raw-LZ4 block followed by 32 integrity bytes. The protected stream starts at 0x170. The codec derives its parameters from the fingerprinted local image and reproduced the original integrity bytes for all three inputs. The seeded signed-byte Jenkins checksum at 0x160 covers the header with that field zeroed.
* **Outer header.** Each 296-byte version-6 companion matched its ASAV, including its data hash and chained metadata hash. Real saves mirror the four bytes at ASAV 0x154 into companion 0x18. Those bytes were nonzero on every sample. Existing companion tail bytes are preserved. For a raw ASAV input, the editor synthesizes a companion and reports that fact.
* **JSAV.** All three decoded documents had a v3 index over 38 code and 44 script blocks. Selected fields are located by block and member identity. Numeric edits preserve unrelated JSON bytes, including the exact spelling of wide integers, and repair index offsets, lengths and alignment. Duplicate JSON keys found in real samples remain intact. Edits through an ambiguous repeated key are rejected. The validator also re-encrypts the unmodified padded data and compares it byte-for-byte to the original protected payload. The complete output is re-authenticated, decoded and compared with the planned plaintext before publication.
* **Structural tests.** Unchanged backup/restore and no-op edit/export preserved each source ASAV, paired header and VIctory manifest byte-for-byte. All five clock/checkpoint fields were edited and reopened on every sample. Cash and stash were also edited and reopened on the manual save. Restoring the later Prologue snapshot into the earlier autosave reproduced the donor’s story-data hash. Tests also covered altered input checksums, modified body and trailer bytes, a damaged archive, stale previews, occupied targets and unavailable wallet fields.
* **Prologue load.** The isolated VIctory profile contained one story slot, a rewritten Prologue with ASAV title “Editor load check,” clock minute 23 and checkpoint minute 17. It autoloaded to the counselor. Selecting the sole row in Game → Load and confirming returned to the counselor cinematic without a warning or crash. The menu showed the stock Prologue label and original save timestamp. The individual edited clock values were verified in the decoded file. Money edits were tested by reopening the edited file.

### Chapter 4 donor test

The public Company Cars example contains a decoded story and its slot-summary header. The editor imported its 167 completion records and 70.29% summary into a protected manual Xbox slot. It then changed three inventory-0 stacks. Pistol rounds went from 79 to 93, rifle rounds from 282 to 295 and SMG rounds from 212 to 247. The original chapter, other inventory, and other numeric values were retained. The sample comes from a previously modified PS5-origin save; its existing money and trophy progress come from the donor. [Example and provenance](https://github.com/LilBigJP/ztrx-ps5-save-import/tree/main/examples/company-cars-70pct)

VIctory started from an isolated provider containing that single manual slot and entered a playable bathroom scene with the Freshen Up prompt. The Load menu displayed Company Cars (70%). The game created a separate autosave named (Autosave) Company Cars. StorySave authenticated and decoded that new file. It retained 70.29% completion, 167 completion records, and all three edited quantities. The three registered stacks also retained their exact item-instance identifiers. This test verifies existing stack quantity edits and whole-story transfer for this donor, title image and runtime. Creating new item types and advancing individual mission flags remain unverified.

## Sources and rebuilding

The shared codec adapts MIT-licensed research from GTA VI Save Tools at commit `eca87aa91a3d42cbcc593c1380f77db89d374376`. This implementation adds v2 framing checks, reads the required procedure descriptions from the fingerprinted user file in memory and verifies the paired Xbox header. The editor ships no title image, disassembly, proprietary lookup tables or save fixtures. [GTA VI Save Tools](https://github.com/Twiggy4K/gta-vi-save-tools)

The provider adapters and paired-header implementation were written against public format descriptions and checked against local files. [VIctory XGameSave](https://github.com/Marvisak/VIctory/blob/main/crates/victory-hle/src/modules/xgamesave.rs) · [XCL provider](https://github.com/xcl-dev/xcl/blob/main/crates/xcl/src/hle/xgameruntime/gamesave.rs) · [MrCheese5’s paired-header research](https://github.com/xcl-dev/xcl/pull/665/files)

The package includes the Node.js 24.14.0 Windows runtime, iced-x86 1.21.0 for bounded instruction decoding, and LZMA-JS 2.3.2 for in-memory table expansion. License notices accompany each component under `runtime` and `vendor`. [Node.js](https://nodejs.org/) · [iced](https://github.com/icedland/iced) · [LZMA-JS](https://github.com/LZMA-JS/LZMA-JS)

Source for both Windows entry points is in `src`; the shared CLI, reader and write engine are in `lib`. Run `.\src\build.ps1` on Windows with the .NET Framework 4.x compiler to rebuild the two small desktop executables. Keep the included runtime and vendor directories with the rebuilt files.

For a source checkout, copy `runtime\node.exe` from the Windows release into the same location in your checkout, then run the build script. The release uses the Windows x64 Node.js 24.14.0 executable with SHA-256 `63c259c81e5d472b5f11c8d506070130cb04a1ecf84b80377a34ed6ec9048088`. To run the CLI directly with that version of Node.js, use `node lib/cli.cjs help`.

