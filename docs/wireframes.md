# Quill Wireframes (Subphase 0.2)

> Note: `Quill_SRS.pdf` could not be parsed directly in this environment; all actions from the Phase 0 prompt are included below. Any additional P0 requirements from the SRS should be cross-checked against this table.

---

## 1. Dashboard

```text
+-----------------------------------------------------------------------------+
|  Quill                                                          [_] [□] [X] |
+-----------------------------------------------------------------------------+
|                                                                             |
|   Quill                                                                     |
|   Local-first writing & manuscript studio                                   |
|                                                                             |
|   +--------------------+   +--------------------+                           |
|   |  + New Project     |   |  Open Project...   |                           |
|   |  (Ctrl+Shift+P)    |   |  (Ctrl+O)          |                           |
|   +--------------------+   +--------------------+                           |
|                                                                             |
|   Recent Projects                                                           |
|   +---------------------------------------------------------------------+   |
|   | The Glass Horizon                                  2026-12-16 21:14 |   |
|   | C:\Users\utkar\Documents\Quill\GlassHorizon.quill                   |   |
|   +---------------------------------------------------------------------+   |
|   | Short Stories 2026                                 2026-12-10 14:02 |   |
|   | D:\Writing\ShortStories\ShortStories.quill                          |   |
|   +---------------------------------------------------------------------+   |
|   | [!] Old Draft (Missing)                            2026-11-28 09:30 |   |
|   | C:\Users\utkar\Desktop\OldDraft.quill  -- File not found  [Remove]  |   |
|   +---------------------------------------------------------------------+   |
|                                                                             |
+-----------------------------------------------------------------------------+
```

- **Missing project**: Marked with `[!]`, muted/warning styling, `File not found` indicator, and a `[Remove]` action to clear it from the recent list (or prompt to locate/remove if clicked).

---

## 2. Main Window

```text
+-----------------------------------------------------------------------------------+
| File  Edit  Format  Binder  Project  Help                             [_] [□] [X] |
+-----------------------------------------------------------------------------------+
| [New Doc] [New Folder] | [Save] [Undo] [Redo] | [B] [I] [H1 v] [• List] [1. List] |
+-------------------+-----------------------------------+---------------------------+
| BINDER            |                                   | INSPECTOR                 |
|                   |  Chapter 1: The Arrival           |                           |
| v Manuscript      |                                   | Synopsis                  |
|   v Part I        |  The rain fell in steady sheets   | +-----------------------+ |
|     > Ch 1: Arr.. |  against the station glass.       | | Mara arrives at the   | |
|       Ch 2: Echo  |                                   | | station and finds the | |
|   + Research      |  "You're late," he said without   | | letter waiting.       | |
|     Characters    |  turning around.                  | +-----------------------+ |
|                   |                                   |                           |
|                   |                                   | Notes                     |
|                   |                                   | +-----------------------+ |
|                   |                                   | | Check train schedule  | |
|                   |                                   | | for 1924 accuracy.    | |
|                   |                                   | +-----------------------+ |
+-------------------+-----------------------------------+---------------------------+
| Saved  |  Words: 1,248  |  Characters: 6,892                                      |
+-----------------------------------------------------------------------------------+
```

### Status Bar States

- **Saved**: `Saved  |  Words: 1,248  |  Characters: 6,892`
- **Saving**: `Saving...  |  Words: 1,248  |  Characters: 6,892`
- **Unsaved**: `Unsaved  |  Words: 1,248  |  Characters: 6,892`
- **Failed**: `[!] Save failed: <reason>  [Retry]  |  Words: 1,248  |  Characters: 6,892`
  - Stays visible until a save succeeds; `[Retry]` triggers `Save now`.

### Binder Context Menu

Right-clicking a Binder item opens:
- `New Document` (`Ctrl+N`)
- `New Folder` (`Ctrl+Shift+D`)
- `Rename` (`F2`)
- `Duplicate` (`Ctrl+D`)
- `Move Up` (`Ctrl+Up`)
- `Move Down` (`Ctrl+Down`)
- `Move To...` (`Ctrl+M`)
- `Delete` (`Del`)

---

## 3. Dialogs

### New Project

```text
+---------------------------------------------------+
| New Project                                   [X] |
+---------------------------------------------------+
| Project Name:                                     |
| [ My Novel                                      ] |
|                                                   |
| Location:                                         |
| [ C:\Users\utkar\Documents\Quill\    ] [Browse..] |
|                                                   |
|                               [Cancel]  [Create]  |
+---------------------------------------------------+
```

### Move To

```text
+---------------------------------------------------+
| Move "Ch 1: Arrival" To...                    [X] |
+---------------------------------------------------+
| +-----------------------------------------------+ |
| | v Manuscript                                  | |
| |   > Part I                                    | |
| |   > Part II                                   | |
| | > Research                                    | |
| +-----------------------------------------------+ |
|                                                   |
|                                 [Cancel]  [Move]  |
+---------------------------------------------------+
```

### Backups

```text
+-----------------------------------------------------------+
| Project Backups                                       [X] |
+-----------------------------------------------------------+
| [+ Create Backup Now (Ctrl+Shift+B)]                      |
|                                                           |
| Available Backups:                                        |
| +-------------------------------------------------------+ |
| | 2026-12-16 21:15  |  Manual   |  1.4 MB               | |
| | 2026-12-16 18:00  |  Auto     |  1.3 MB               | |
| | 2026-12-15 22:10  |  Manual   |  1.1 MB               | |
| +-------------------------------------------------------+ |
|                                                           |
|                           [Close]  [Restore Selected]     |
+-----------------------------------------------------------+
```

### Error Message

```text
+---------------------------------------------------+
| [!] Error                                     [X] |
+---------------------------------------------------+
| Could not open project file.                      |
|                                                   |
| Details: The file may be locked by another        |
| process or the path is no longer accessible.      |
|                                                   |
|                                            [OK]   |
+---------------------------------------------------+
```

---

## 4. Actions, UI Locations, and Shortcuts

| Action | Where in the UI | Shortcut |
|---|---|---|
| New project | Dashboard button; `File > New Project` | `Ctrl+Shift+P` |
| Open project | Dashboard button; `File > Open Project...` | `Ctrl+O` |
| Close project | `File > Close Project` | `Ctrl+W` |
| New document | Toolbar `[New Doc]`; `Binder > New Document`; Binder context menu | `Ctrl+N` |
| New folder | Toolbar `[New Folder]`; `Binder > New Folder`; Binder context menu | `Ctrl+Shift+D` |
| Rename | `Binder > Rename`; Binder context menu | `F2` (Binder focus only) |
| Duplicate | `Binder > Duplicate`; Binder context menu | `Ctrl+D` (Binder focus only) |
| Delete | `Binder > Delete`; Binder context menu | `Del` (Binder focus only) |
| Move up | `Binder > Move Up`; Binder context menu | `Ctrl+Up` (Binder focus only) |
| Move down | `Binder > Move Down`; Binder context menu | `Ctrl+Down` (Binder focus only) |
| Move To | `Binder > Move To...`; Binder context menu | `Ctrl+M` |
| Save now | Toolbar `[Save]`; `File > Save`; Status bar `[Retry]` on failure | `Ctrl+S` |
| Undo | Toolbar `[Undo]`; `Edit > Undo` | `Ctrl+Z` |
| Redo | Toolbar `[Redo]`; `Edit > Redo` | `Ctrl+Y` |
| Bold | Toolbar `[B]`; `Format > Bold` | `Ctrl+B` |
| Italic | Toolbar `[I]`; `Format > Italic` | `Ctrl+I` |
| Heading 1–3 | Toolbar `[H1 v]` dropdown; `Format > Heading 1..3` | `Ctrl+Alt+1..3` |
| Normal text | Toolbar `[H1 v]` dropdown; `Format > Normal Text` | `Ctrl+Alt+0` |
| Bulleted list | Toolbar `[• List]`; `Format > Bulleted List` | `Ctrl+Shift+L` |
| Numbered list | Toolbar `[1. List]`; `Format > Numbered List` | `Ctrl+Shift+N` |
| Back up now | `Project > Back Up Now`; Backups dialog `[+ Create Backup Now]` | `Ctrl+Shift+B` |
| Export | `File > Export...` | `Ctrl+Shift+E` |
| Edit synopsis | Inspector `Synopsis` text box | none |
| Edit notes | Inspector `Notes` text box | none |
| Restore backup | `Project > Backups...` > `[Restore Selected]` | none |

---

## 5. WPF `RichTextBox` Shortcut Clashes

- **`Ctrl+B`, `Ctrl+I`, `Ctrl+Z`, `Ctrl+Y`**: Built into `RichTextBox` (`EditingCommands.ToggleBold`, `ToggleItalic`, `ApplicationCommands.Undo`, `Redo`). Our menu/toolbar bindings match these behaviors, so no conflict—let `RichTextBox` handle them when focused or route to the same commands.
- **`Ctrl+Shift+L` (Bulleted list) / `Ctrl+Shift+N` (Numbered list)**: `RichTextBox` binds `Ctrl+Shift+L` to `EditingCommands.ToggleBullets` and `Ctrl+Shift+N` to `EditingCommands.ToggleNumbering` (or `Ctrl+Shift+N` may be unbound depending on template). Safe to align with our list commands.
- **`Ctrl+Up` / `Ctrl+Down` (Move up / down)**: `RichTextBox` uses `Ctrl+Up` / `Ctrl+Down` for paragraph navigation. **Safe** because Binder move shortcuts are scoped to **Binder focus only**.
- **`Del` (Delete)**: `RichTextBox` uses `Del` to delete the next character/selection. **Safe** because Binder delete is scoped to **Binder focus only**.
- **`F2` / `Ctrl+D`**: Not bound to conflicting editing commands in `RichTextBox`, and scoped to **Binder focus only**.
- **`Ctrl+Alt+1..3`, `Ctrl+Alt+0`**: No built-in `RichTextBox` clashes.
