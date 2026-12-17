# ADR-004: WPF Three-Pane Layout and Per-Monitor DPI

**Status:** Accepted

## Context

Quill's main window uses a three-pane layout (Binder, Workspace, Inspector) with resizable splitters, a minimum window size of 820×500, and crisp rendering across 100%, 150%, and 200% Windows display scaling.

## Decision

Accepted as is:
- Use a WPF `Grid` with `Menu` (row 0), content (row 1), `StatusBar` (row 2).
- Content columns: Binder (`250`, `MinWidth="180"`), `GridSplitter` (`5`), Workspace (`*`, `MinWidth="400"`), `GridSplitter` (`5`), Inspector (`280`, `MinWidth="200"`), with `HorizontalAlignment="Stretch"` and `ResizeBehavior="PreviousAndNext"`.
- Set `PerMonitorV2` DPI awareness in `app.manifest`.

## Consequences

- `LayoutSpike` builds cleanly with `net10.0-windows` and `UseWPF`.
- Manual visual verification at 100%, 150%, and 200% scaling is pending.
