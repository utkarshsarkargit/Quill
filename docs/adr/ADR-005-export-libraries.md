# ADR-005: DOCX and PDF Export Libraries

**Status:** Proposed

## Context

Quill needs local, offline export to DOCX and PDF without requiring Microsoft Word or external headless browsers.

## Decision

Accepted as is:
- **DOCX:** `DocumentFormat.OpenXml` (pinned `3.5.1`) with an explicit `StyleDefinitionsPart` defining `Heading1`.
- **PDF:** `QuestPDF` (pinned `2026.9.2`) with `QuestPDF.Settings.License = LicenseType.Community`.

## Consequences

- `OpenXmlValidator` reports 0 errors on generated DOCX; generated PDF starts with `%PDF`.
- Manual verification in Word/LibreOffice and a PDF viewer is pending.
