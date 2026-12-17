# Quill: implement Phase 0 (subphases 0.2 to 0.6)

I will say **"Do subphase 0.x"**. Do only that subphase, then stop.

## Context

- Quill is a Windows-only, local-first writing and manuscript app: C#, .NET 10, WPF, SQLite with EF Core.
- Phase 0 is small **throwaway programs (spikes)** that answer risky questions before production code.
- Subphase 0.1 is done: tools installed and Git repo created. `docs/` should hold the SRS, the architecture document and `adr/`.
- Everything you need from the implementation plan is in this file. Do not open the plan.

## Rules

**Scope**
- Spike code goes in `spikes/<Name>/`. Never add it to `Quill.slnx`, never reference it from `src/`, and do not edit `src/` or `tests/`.
- Keep spikes minimal: no MVVM, dependency injection, logging framework or test projects.
- Use only the packages named here.

**Saving tokens**
- Start with `git status`, `git branch` and a listing of the root and `docs/`. Do not scan the whole repo.
- Never read `bin/`, `obj/` or `.vs/`. Read only the parts of the SRS and architecture document named below. If you cannot read them, ask me to paste those parts.
- Do not paste file contents into chat. No long explanations.
- If the same error happens twice after a fix attempt, stop and tell me.
- End with a report of at most 8 lines: what was built, PASS/FAIL, and what I must check by hand.

**Environment**
- Windows with PowerShell. Do not chain commands with `&&`.
- Target `net10.0`, or `net10.0-windows` with `<UseWPF>true</UseWPF>` for WPF. Never .NET 11.
- EF Core packages and `dotnet-ef` must all be the same 10.0.x version (10.0.16). Always pass `--version`.
- Generated files (database, DOCX, PDF, temp files) go in `spikes/output/`. Add that folder to `.gitignore`.

**Git**
- If there are no commits yet, commit the 0.1 work to the default branch first.
- If the previous spike branch is unmerged, merge it into the default branch. My asking for the next subphase means I approved it.
- Work on a new branch (named below). Commit when done. Do not merge or push the current branch.

**Results**
- Add a short section per subphase to `docs/spike-results.md`: what was tested, result, open items.
- Never mark something as passed unless you ran it. Mark human checks `PENDING (manual)`.

---

## 0.2 Wireframes

Branch: `spike/0.2-wireframes`. No code and no images.

Create `docs/wireframes.md` with ASCII wireframes of:
1. **Dashboard**: New project, Open project, recent projects (name, path, last opened), and how a missing project looks.
2. **Main window**: menu, toolbar, Binder (left), central workspace (middle), Inspector (right, with synopsis and notes), status bar.
3. **Dialogs**: New project, Move To, Backups (create, list, restore), error message.

The status bar shows save state (Saved, Saving, Unsaved, Failed), word count and character count. A failed save stays visible until it succeeds, with a way to retry.

Add a table: `Action | Where in the UI | Shortcut`. Start with these actions and default shortcuts:

| Action | Shortcut |
|---|---|
| New / Open / Close project | Ctrl+Shift+P / Ctrl+O / Ctrl+W |
| New document / New folder | Ctrl+N / Ctrl+Shift+D |
| Rename / Duplicate / Delete | F2 / Ctrl+D / Del |
| Move up / down / Move To | Ctrl+Up / Ctrl+Down / Ctrl+M |
| Save now / Undo / Redo | Ctrl+S / Ctrl+Z / Ctrl+Y |
| Bold / Italic | Ctrl+B / Ctrl+I |
| Heading 1-3 / Normal text | Ctrl+Alt+1..3 / Ctrl+Alt+0 |
| Bulleted / Numbered list | Ctrl+Shift+L / Ctrl+Shift+N |
| Back up now / Export | Ctrl+Shift+B / Ctrl+Shift+E |
| Edit synopsis, edit notes, restore backup | none |

- Delete, move and rename shortcuts work only when the Binder has focus.
- Check for clashes with WPF `RichTextBox` built-in shortcuts and note any.
- Then search the SRS for requirements marked **P0** and add any action missing from the table.

**Done when:** every P0 action has a visible place (menu, button or context menu), not only a shortcut.

---

## 0.3 Spike: document format

Branch: `spike/0.3-document-format`.

**Question:** store documents as a custom JSON model, or as FlowDocument XAML?

**Project:** `dotnet new console -n DocFormat -o spikes/DocFormat -f net10.0 --use-program-main`, then switch to `net10.0-windows` with `UseWPF`. Put `[STAThread]` on `Main` (FlowDocument needs it).

**Model** (the `Doc` prefix avoids clashes with WPF types):
- `DocContent(int SchemaVersion, List<DocBlock> Blocks)`
- `DocBlock` subtypes: `DocParagraph(Runs)`, `DocHeading(Level 1-3, Runs)`, `DocList(Ordered, Items)`
- `DocRun(Text, Bold, Italic)`, `DocListItem(Runs, DocList? Children)`
- Use System.Text.Json with `[JsonPolymorphic]` and a closed set of `[JsonDerivedType]` names.

**Mapper:** `ToFlowDocument` and `FromFlowDocument`.
- FlowDocument has no heading type. Use a `Paragraph` with `Tag` = `h1`, `h2` or `h3`, plus font size and weight.
- A run is bold if it, or an ancestor span below the Paragraph, is a `Bold` element or has a local bold `FontWeight`. Same for italic. A heading's own weight must not be read as bold runs.

**Sample document:** all heading levels; plain, bold, italic and bold-italic runs; an empty paragraph; leading, trailing and double spaces; a tab; curly quotes, em-dash, ellipsis, emoji, one line of non-Latin text; literal `<`, `&`, `{`; bulleted, numbered and nested lists.

**Tests** (merge adjacent same-format runs and drop empty runs, then compare as JSON strings):
- A: model > JSON > model
- B: model > FlowDocument > model
- C: model > FlowDocument > `XamlWriter.Save` > `XamlReader.Parse` > model
- D: split a heading with `TextPointer.InsertParagraphBreak()` and report the `Tag` on both halves.
- E (safety): show that `XamlReader.Parse` creates whatever type the file names, using a harmless XAML string containing only a `Button`. Show the JSON loader rejects an unknown block type, an unknown schema version and very deep nesting. Do not write exploit payloads.
- F: time save and load of a 100,000-word document in both formats and record file sizes.

Also compare how easily each format compiles to plain text without WPF.

**Write the ADR:** check the architecture document's ADR list. Reuse its number for document format if there is one, otherwise use the next free number. Sections: Context, Options, Evidence (table), Decision, Consequences. Status: Proposed.

The expected decision is the **custom JSON model** with FlowDocument built in code. Choose XAML only if the evidence clearly says so.

**Done when:** A and B pass, C to F are recorded, and the ADR is written.

---

## 0.4 Spike: safe save

Branch: `spike/0.4-safe-save`.

**Project:** `spikes/SafeSave`, console, `net10.0`.

**`SafeSave(target, bytes)`:**
1. Temp file in the same folder: `target + "." + Guid + ".tmp"`.
2. Write in 64 KB chunks, call `Flush(flushToDisk: true)`, close.
3. If the target exists use `File.Replace(temp, target, null)`, otherwise `File.Move(temp, target)`.
4. On `IOException` or `UnauthorizedAccessException` in step 3, retry up to 5 times with a short delay. If it still fails, delete the temp file, keep the old target and throw.

**Payload:** about 10 MB with a header holding version number, body length and SHA-256.

**Harness:** the parent starts `Environment.ProcessPath` as `child <mode> <path>`. The child prints `ready`, then saves increasing versions in a loop. The parent waits a random 0-500 ms after `ready`, calls `Kill()`, waits for exit and checks the file.

**Runs:**
- Replace: 200 kills.
- First save (delete the target each time): 100 kills.
- Control, writing straight into the target: 50 kills. This **must** produce partial files. If it does not, the harness is not interrupting writes, so fix it.

**Report:** counts of complete, partial, missing, version went backwards, and leftover `.tmp` files.

If `File.Replace` ever leaves the target missing, do not hide it. Record it, retry with a backup path as the third argument plus a load-time fallback to the backup, and rerun.

Note in the results that killing a process does not simulate power loss.

**Done when:** Replace has 0 partial and 0 missing; First save is always either absent or complete; the control shows partial files.

---

## 0.5 Spike: SQLite and EF Core

Branch: `spike/0.5-sqlite`.

**Project:** `spikes/SqliteSpike`, console, `net10.0`.
- Packages: `Microsoft.EntityFrameworkCore.Sqlite` and `Microsoft.EntityFrameworkCore.Design`, both `--version 10.0.16`.
- Tool: `dotnet-ef` 10.0.16 (install or update if needed).
- Two tables with a foreign key, a `DbContext` usable by `dotnet ef`, and one migration named `SpikeInit`.

**Steps:**
1. Create `spikes/output/db-test/project.db` with `Database.Migrate()` and insert rows.
2. Print `PRAGMA journal_mode` and list the files in the folder (expect WAL, with `-wal` and `-shm` files).
3. With the context still open, commit more rows, then back up with `SqliteConnection.BackupDatabase` to a destination opened with `Pooling=False`.
4. Check the backup: `integrity_check` is `ok`, `foreign_key_check` is empty, row counts match.
5. Confirm a foreign key violation is rejected.
6. Dispose everything. Try `Directory.Move` **without** clearing pools and record the result (rename back if it works). Then call `SqliteConnection.ClearAllPools()` and rename again.

**Done when:** the backup passes all checks and the folder renames after `ClearAllPools()`.

---

## 0.6 Spike: layout and export

Branch: `spike/0.6-layout-export`. First read only **ADR-004 and ADR-005** in the architecture document.

**Layout:** `spikes/LayoutSpike`, WPF, `net10.0-windows`.
- Rows: menu, content, status bar.
- Columns: Binder (250, min 180), splitter (5), workspace (`*`, min 400), splitter (5), Inspector (280, min 200).
- `GridSplitter`: `HorizontalAlignment="Stretch"`, `ResizeBehavior="PreviousAndNext"`.
- Window minimum 820 x 500. Add `app.manifest` with `PerMonitorV2` DPI awareness.
- Placeholder content only: `TreeView`, `RichTextBox`, two text boxes.

**Export:** `spikes/ExportSpike`, console, `net10.0`.
- Packages: `DocumentFormat.OpenXml` and `QuestPDF`. Record the installed versions and pin them.
- Set `QuestPDF.Settings.License = LicenseType.Community;` before generating.
- Make a one-page DOCX and PDF with a heading, bold and italic text, and curly quotes with an em-dash.
- The DOCX needs a style definitions part that defines `Heading1`.
- Run `OpenXmlValidator` (expect 0 errors) and check that the PDF starts with `%PDF`.

**Manual checks (mine, not yours).** Give me the exact run commands and file paths:
- LayoutSpike at 100%, 150% and 200% Windows scaling: both splitters drag, nothing is clipped, text is sharp.
- The DOCX opens in Word or LibreOffice with no repair prompt, and the PDF opens correctly.

Write ADR-004 and ADR-005 in `docs/adr/` as Proposed, stating whether each is accepted as is or changed.

**Done when:** both projects build, the validator reports 0 errors, both files exist, and I confirm the manual checks.

---

## Wrap up Phase 0 (only when I say so)

1. Record my manual results in `docs/spike-results.md`, set the ADRs to Accepted and merge the last branch.
2. Ask me one question: should Synopsis live on `BinderNode` (so folders and chapters can have one) or stay on `Document`? Moving it to `BinderNode` is the simple option. It must be decided before subphase 1.3. Record my answer as an ADR.
3. List anything from the spikes that Phase 1 or 2 must take into account, in at most 5 lines.
