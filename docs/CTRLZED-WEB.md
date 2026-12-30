# CtrlZed Web — first integration plan

30 December 2026 · Proposed architecture · No production deployment

## Decision

Start with an embeddable rich-text editor for existing web applications. Pilot it in The Design Factory (TDF) Ideas, first in **Notes and links**, then in individual comments. Use the same editing core later in a full-page writing application. Keep the Windows development line independent. A web release must never change which Windows beta is accepted.

The first useful outcome is a note written on a PC, saved with an attachment, reopened on an iPhone and edited without losing formatting, attribution or the document. A second project should be able to use the same package by supplying its own storage adapter.

## What the writer sees

The compact toolbar starts with Bold, Italic, a font-size list in points, Link, Attach, Undo and Redo. Support Ctrl or Command with B, I, K and Z. Keep buttons keyboard accessible, label them for screen readers and retain the selection when opening a menu. Show attachment name, type, size, upload progress, retry and remove controls. Show Saving, Saved, Unsaved or Conflict alongside the editor. A read-only user sees formatted content and authorised downloads.

A TDF comment remains a separate TDF record. Editing its body never changes its author, parent, creation time or access rights. Desktop-style annotations within a document are a later feature.

## Technical approach

Prototype a TypeScript custom element named `ctrlzed-editor`, backed by ProseMirror with a small schema. Bundle scripts and styles locally with the host application. Keep the package independent of React, Vue and TDF. Verify current package licences and lock dependencies before choosing the release build. Test focus, selection, paste, undo, composition and mobile keyboards early. If the host cannot load the component directly, evaluate a same-origin frame with an explicit message contract.

| Boundary | Responsibility |
| --- | --- |
| Editor | Selection, formatting, undo history, keyboard shortcuts, validation feedback and unsaved draft state |
| Host adapter | Load the record, pass read-only capabilities, save against its revision, upload and fetch authorised attachments |
| Host server | Authenticate each request, authorise record access, enforce schema and limits, sanitise rendered content, retain revisions, log and back up changes |
| Desktop bridge later | Map supported content to and from CZD and DOCX through a separate converter with a visible loss report |

TDF remains authoritative on tdf-production. The editor has no separate user directory, content database or access to printers. A host may choose its own persistence implementation. Do not require an external editing service.

## Proposed adapter contract

The companion [example payload](../web/examples/ideas-note.v1.json) uses fictional identifiers. It describes the portable editor value, independent of any editor library's internal JSON. Record identity and revision travel separately.

| Operation | Inputs | Result |
| --- | --- | --- |
| load | Record ID and field | Value, opaque revision, edit and attachment capabilities |
| stageAttachment | Record ID, file, request ID, cancellation signal | Temporary host-owned ID and validated metadata |
| save | Record ID, field, base revision, value, unique request ID | Stored revision and canonical value, or a conflict with current revision |
| download | Record ID and attachment ID | Authorised file response |
| discard | Uncommitted upload ID | Release staging data without removing any committed attachment |

Version 1 contains ordered paragraphs and text runs. Optional run properties are bold, italic, sizePt and href. Use positive point sizes from the host's published list. Permit absolute HTTP and HTTPS links without credentials. Store attachment references outside the runs. The server resolves IDs and determines file metadata. Never persist bearer tokens, temporary URLs or base64 file data in the body. Unknown schema versions open read-only with an explanation.

## Saving and recovery

1. Load the current revision and a snapshot. Keep a draft while the user edits. Debounce autosaves, serialise requests per record and retain changes typed during an in-flight save.
2. Stage attachments with server-side permission, content and size checks. Reject active content and executable uploads. Start with PDF, DOCX, PNG and JPEG subject to the host's own policy. Serve untrusted documents as downloads. Authorise each retrieval, including access to historical versions.
3. Commit body and attachment references together. Check ownership of each staged ID. Record the request ID to make retries idempotent. Show Saved only when the host confirms the current draft. An older response must never clear newer edits.
4. If two editors start at revision A, the first save creates B. The second receives a conflict and retains its own draft. Offer comparison, copy and reload. Require deliberate reconciliation before saving against B. Defer simultaneous character-level collaboration.
5. On disconnect keep the draft visible, warn before navigation and allow retry. Avoid persistent browser copies of confidential notes by default. Expire orphan uploads. Preserve committed files referenced by historical revisions.

## Delivery sequence

| Stage | Deliverable | Exit test |
| --- | --- | --- |
| 0 · Inventory | Inspect the live Ideas field formats, attachment routes, permissions, backups and deployment process. Capture anonymised fixtures. | Existing notes and comments render unchanged in a read-only comparison. Record unsupported cases. |
| 1 · Isolated prototype | One local demonstration page with two independent editor instances and a mock adapter. | Copy formatted text between instances, undo independently, attach and retry a file, simulate a stale save. No live writes. |
| 2 · TDF staging | Implement a TDF adapter and enable Notes and links behind a per-field switch. | Retain legacy text, links, paragraphs, attachments and line breaks through edit, reload, backup and restore. Test two accounts, a denied download and an expired session. |
| 3 · Limited pilot | Enable one test idea, then its comments. Test desktop Chrome and Edge, iPhone Safari and keyboard-only use. | The owner and a second authorised editor can work independently. Read-only users cannot change content. Verify no duplicate uploads or lost revisions. |
| 4 · Reuse | Publish a versioned internal package and a second example adapter. | A separate project embeds the same build without TDF-specific imports. Verify rollback against saved v1 content. |
| 5 · Full-page editor | Add named styles, lists, tables, pictures, review threads and interchange in measured increments. | Compare fixtures against accepted Windows behaviour. Report unsupported content before any conversion. |

## Migration and rollback

Inspect the actual schema before writing migration code. Read legacy values through a converter, preserve originals and write a v1 revision only on a successful edit. Convert pasted HTML to permitted nodes and strip scripts, event attributes and remote resources. Escape plain text. Generate a safe display projection for older readers, with a separate attachment list. Never allow a legacy form to overwrite richer content it cannot represent.

Before the pilot, take a restorable backup and demonstrate recovery on staging. Roll back by disabling the editor switch and retaining the versioned records and attachments. Use a read-only fallback for upgraded records until the previous editor can preserve them. Reconcile record counts, attachment hashes and revision histories before widening access.

## Scope after the pilot

Prioritise portable styles, import/export fidelity and review workflows before print pagination. Desktop macros, local file access, font installation, AI provider keys and password vaults stay outside the first web component. Treat live collaboration, offline storage and hosting a standalone service as separate decisions with their own tests.
