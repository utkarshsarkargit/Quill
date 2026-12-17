# Quill Phase 0 Spike Results

## 0.2 Wireframes
- **What was tested:** Created ASCII wireframes for Dashboard, Main Window, and Dialogs (New Project, Move To, Backups, Error), status bar save states, UI action/shortcut mapping, and WPF `RichTextBox` shortcut clash check in `docs/wireframes.md`.
- **Result:** PASS (all prompt actions have visible UI locations; Binder-only shortcuts avoid `RichTextBox` clashes).
- **Open items:** `Quill_SRS.pdf` could not be parsed in this environment; cross-check any additional P0 actions from the SRS if needed.

## 0.3 Spike: document format
- **What was tested:** `spikes/DocFormat` (`net10.0-windows`, WPF) with `DocContent` JSON model and `FlowDocMapper` (`ToFlowDocument`/`FromFlowDocument`). Ran tests A–F on sample and 100,000-word documents.
- **Result:** PASS. Tests A, B, C passed. Test D: `InsertParagraphBreak()` preserved `Tag` (`[h1, h1]`). Test E: `XamlReader.Parse` instantiated `Button`; JSON loader rejected unknown block type, unknown schema version, and nesting > 64. Test F (100k words): JSON save 6 ms / load 20 ms (561,030 bytes) vs XAML save 1,300 ms / load 240 ms (534,095 bytes).
- **Open items:** ADR-001 written as Proposed.

## 0.4 Spike: safe save
- **What was tested:** `spikes/SafeSave` (`net10.0`) writing 10 MB versioned+SHA-256 payloads in 64 KB chunks with `Flush(flushToDisk: true)` and `File.Replace`/`File.Move`, killed mid-write at random 0–500 ms delays.
- **Result:** PASS (after fix). Initial run with `File.Replace(temp, target, null)` left `target` missing 2/200 times. Switching to `File.Replace(temp, target, target + ".bak")` with a load-time fallback to `.bak` yielded: Replace (200 kills): complete=200, partial=0, missing=0, backwards=0, leftoverTmp=198; First save (100 kills): complete=100, partial=0, missing=0, backwards=0, leftoverTmp=100; Control (50 kills): complete=41, partial=9, missing=0, backwards=0.
- **Open items:** Killing a process does not simulate power loss. Production must use a `.bak` backup path with load-time fallback and clean up orphaned `.tmp` files.

## 0.5 Spike: SQLite and EF Core
- **What was tested:** `spikes/SqliteSpike` (`net10.0`, EF Core Sqlite & Design `10.0.16`, `dotnet-ef` `10.0.16`, migration `SpikeInit`) with WAL mode, online `SqliteConnection.BackupDatabase`, FK enforcement, and `Directory.Move` before/after `SqliteConnection.ClearAllPools()`.
- **Result:** PASS. `PRAGMA journal_mode` = `wal` with `-wal` and `-shm` files. Backup passed `integrity_check` (`ok`), `foreign_key_check` (empty), and row count (3). FK violation rejected (`SqliteErrorCode 19`). `Directory.Move` failed with `IOException` before `ClearAllPools()` and succeeded after `ClearAllPools()`.
- **Open items:** Always call `SqliteConnection.ClearAllPools()` before moving/deleting/restoring a project folder.

## 0.6 Spike: layout and export
- **What was tested:** `spikes/LayoutSpike` (`net10.0-windows`, WPF, `PerMonitorV2` manifest, 3-pane `Grid` + `GridSplitter`s) and `spikes/ExportSpike` (`net10.0`, `DocumentFormat.OpenXml` `3.5.1`, `QuestPDF` `2026.9.2`).
- **Result:** PASS (automated). `LayoutSpike` built with 0 errors/warnings. `ExportSpike` generated `spikes/output/export-spike.docx` (0 `OpenXmlValidator` errors) and `spikes/output/export-spike.pdf` (starts with `%PDF`).
- **Open items:**
  - `PASS (confirmed by user)`: Run `LayoutSpike` at 100%, 150%, and 200% Windows scaling (verify splitters drag, nothing clipped, text sharp).
  - `PASS (confirmed by user)`: Open `spikes/output/export-spike.docx` in Word/LibreOffice (no repair prompt) and `spikes/output/export-spike.pdf` in a PDF viewer.
