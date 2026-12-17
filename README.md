# Quill

Quill is a Windows-only, local-first writing and manuscript application built with C#, .NET 10, WPF, and SQLite with EF Core.

## Repository Structure

- `docs/` — Wireframes ([wireframes.md](docs/wireframes.md)), Phase 0 spike results ([spike-results.md](docs/spike-results.md)), and Architecture Decision Records (`docs/adr/`).
- `spikes/` — Phase 0 throwaway prototypes validating risky technical areas:
  - `DocFormat` — Custom JSON document model (`DocContent`) vs. FlowDocument XAML.
  - `SafeSave` — Atomic file replacement with `.bak` fallback under process kills.
  - `SqliteSpike` — EF Core 10.0.16 + SQLite WAL mode, online backup, FK enforcement, and pool clearing.
  - `LayoutSpike` — Three-pane WPF layout (`Binder`, `Workspace`, `Inspector`) with `PerMonitorV2` DPI awareness.
  - `ExportSpike` — DOCX (`DocumentFormat.OpenXml` 3.5.1) and PDF (`QuestPDF` 2026.9.2) export.
- `src/` — Production application source (Phase 1+).
- `tests/` — Automated tests (Phase 1+).

## Accepted Architecture Decisions

- [ADR-001: Document Storage Format](docs/adr/ADR-001-document-format.md) — Custom JSON model (`DocContent`) mapped to/from WPF `FlowDocument`.
- [ADR-004: WPF Three-Pane Layout and Per-Monitor DPI](docs/adr/ADR-004-wpf-layout-and-dpi.md) — 3-pane `Grid` with `GridSplitter`s and `PerMonitorV2` manifest.
- [ADR-005: DOCX and PDF Export Libraries](docs/adr/ADR-005-export-libraries.md) — `DocumentFormat.OpenXml` (3.5.1) and `QuestPDF` (2026.9.2, Community license).

## Prerequisites

- Windows 10/11
- .NET 10 SDK (`global.json`)
- `dotnet-ef` `10.0.16` (for EF Core migrations)
