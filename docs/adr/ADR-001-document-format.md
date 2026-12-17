# ADR-001: Document Storage Format

**Status:** Proposed

## Context

Quill needs a persisted document format that round-trips cleanly with WPF `FlowDocument` / `RichTextBox`, supports plain-text compilation (word count, search, export) without requiring WPF or `[STAThread]`, and safely rejects untrusted or malformed input.

## Options

1. **Custom JSON model** (`DocContent` with polymorphic `DocBlock` subtypes via `System.Text.Json`) mapped in code to/from `FlowDocument`.
2. **FlowDocument XAML** (`XamlWriter.Save` / `XamlReader.Parse`).

## Evidence

| Criterion | Custom JSON Model | FlowDocument XAML |
|---|---|---|
| Round-trip fidelity (Tests A–C) | PASS | PASS |
| 100k-word save / load (Test F) | 6 ms / 20 ms | 1,300 ms / 240 ms |
| 100k-word file size (Test F) | 561,030 bytes | 534,095 bytes |
| Type safety (Test E) | Rejects unknown types, versions, depth > 64 | `XamlReader.Parse` instantiates arbitrary types (e.g. `Button`) |
| Plain-text without WPF | Direct traversal (~15 lines, no WPF) | Requires WPF `[STAThread]` or custom XML parser |
| Heading split (`InsertParagraphBreak`) | Both halves retain `Tag` (`[h1, h1]`) | Same |

## Decision

Use the **custom JSON model** (`DocContent` / `DocBlock` / `DocRun`) with `System.Text.Json` `[JsonPolymorphic]` and `[JsonDerivedType]`, mapped to/from `FlowDocument` in code.

## Consequences

- Fast save/load (200x faster save, 12x faster load at 100k words) and strict schema/type/depth validation.
- Domain, export, and word-count logic stay decoupled from WPF.
- Requires maintaining `FlowDocMapper` (`ToFlowDocument` / `FromFlowDocument`) as block/inline types evolve.
