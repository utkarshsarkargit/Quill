# Quill Phase 0 Spike Results

## 0.2 Wireframes
- **What was tested:** Created ASCII wireframes for Dashboard, Main Window, and Dialogs (New Project, Move To, Backups, Error), status bar save states, UI action/shortcut mapping, and WPF `RichTextBox` shortcut clash check in `docs/wireframes.md`.
- **Result:** PASS (all prompt actions have visible UI locations; Binder-only shortcuts avoid `RichTextBox` clashes).
- **Open items:** `Quill_SRS.pdf` could not be parsed in this environment; cross-check any additional P0 actions from the SRS if needed.

## 0.3 Spike: document format
- **What was tested:** `spikes/DocFormat` (`net10.0-windows`, WPF) with `DocContent` JSON model and `FlowDocMapper` (`ToFlowDocument`/`FromFlowDocument`). Ran tests A–F on sample and 100,000-word documents.
- **Result:** PASS. Tests A, B, C passed. Test D: `InsertParagraphBreak()` preserved `Tag` (`[h1, h1]`). Test E: `XamlReader.Parse` instantiated `Button`; JSON loader rejected unknown block type, unknown schema version, and nesting > 64. Test F (100k words): JSON save 6 ms / load 20 ms (561,030 bytes) vs XAML save 1,300 ms / load 240 ms (534,095 bytes).
- **Open items:** ADR-001 written as Proposed.
