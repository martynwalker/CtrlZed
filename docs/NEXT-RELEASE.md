# CtrlZed — Beta 73 release record and queue

Updated 30 December 2026.

## Baselines and acceptance

[Beta 72 (0.72.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.72.0-beta.72) is the **accepted baseline** for future development. Martyn confirmed this build as a pass on 30 December 2026. [Download Beta 72 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.72.0-beta.72/CtrlZed-0.72.0-beta.72-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.72.0-beta.72/CtrlZed-0.72.0-beta.72-win-x64.sha256).

Select a passage and choose **Review → [Sentiment Rephraser](LANGUAGE-ASSISTANCE.md#sentiment-rephraser)…** below **Character Voice**. The default tone follows your Writing Mode. You can edit the proposed wording before copying it or applying it.

Use **Review → [Check Consistency](LANGUAGE-ASSISTANCE.md#check-consistency)…** to compare spelling, names, dates, units and repeated phrases locally. Save the manuscript as **.czd** to keep its [Document Dictionary](LANGUAGE-ASSISTANCE.md#document-dictionary) and editorial choices with it.

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/50129156620) passed on `a1a476a2c9245155fe831fe1f1507bd92acc05d8`. The release ZIP passed the archive and SHA-256 checks. The rephrasing tests used simulated AI replies to check request contents, preview, cancellation, editing and Undo. Check the meaning, figures and commitments in the wording returned by your provider.

[Beta 61.1 (0.61.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.61.1-beta.61.1) was the previous accepted baseline, passed on 17 December 2026. [Download Beta 61.1 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.1-beta.61.1/CtrlZed-0.61.1-beta.61.1-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.1-beta.61.1/CtrlZed-0.61.1-beta.61.1-win-x64.sha256).

**File → Print** now shows the document beside the printer controls. Choose the paper and orientation, check the result and select **Print** once. For a single page, move to it in the preview and choose **Current preview page**. See [Preview and print](EDITING.md#preview-and-print).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/50112811639) passed on `4508a0a4752f134789d103c390dd8c2622061fbb`. The tests used simulated printers for the dialogue and checked the selected page in an XPS file written by Windows. Windows also validated a landscape job with the Microsoft Print to PDF driver without sending it. The release ZIP passed the archive and SHA-256 checks. The automated checks did not cover a physical printer or its preferences dialogue.

[Beta 61 (0.61.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.61.0-beta.61) was the previous accepted baseline, passed on 17 December 2026. [Download Beta 61 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.0-beta.61/CtrlZed-0.61.0-beta.61-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.0-beta.61/CtrlZed-0.61.0-beta.61-win-x64.sha256).

Use **File → Page Setup** to check the current paper and margins or set a custom sheet size. **View → Page Preview** fits the page or its width and lets you jump to a page. In Beta 61, **File → Print** showed the preview after the printer settings dialogue. See [pages and printing](EDITING.md#pages-navigation-and-printing).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49025118851) passed on `aa005341151af492ec49b8671be7d563f4ab5465`. They covered the Page Setup dialogue, preview scale and navigation, simulated printer margins, picture resizing and reopening, body fields and continued tables. The release ZIP passed the archive and SHA-256 checks. Physical printing remains unverified.

[Beta 60.1 (0.60.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.60.1-beta.60.1) was the previous accepted baseline, passed on 12 December 2026. [Download Beta 60.1 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.1-beta.60.1/CtrlZed-0.60.1-beta.60.1-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.1-beta.60.1/CtrlZed-0.60.1-beta.60.1-win-x64.sha256).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49008963530) passed on `d3b8b02c83a73497b4a46e103c02099b76b351c5`. The release ZIP passed the archive and SHA-256 checks. Voice tests used simulated responses. They confirm the controls and request contents, leaving the literary interpretation to the reader.

In [Character Voice](CHARACTER-VOICE.md), select **Willie Rushton → Himself** to preview the author's own delivery. Jane Austen has **Herself**. Authors found through AI have **Author’s own voice**. You can edit the notes and choose **Rewrite** without looking up a fictional character.

[Beta 60 (0.60.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.60.0-beta.60) was the previous prerelease. [Download Beta 60 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.0-beta.60/CtrlZed-0.60.0-beta.60-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.0-beta.60/CtrlZed-0.60.0-beta.60-win-x64.sha256).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49002394646) passed on `e03e42242770d66ea69a1463c74621ffba22d118`. They covered the review pane, native reopening, independent DOCX examples, Open XML validation and the earlier feature tests. The release ZIP passed integrity and SHA-256 checks. Desktop Microsoft Word remains unverified.

[Beta 59.1 (0.59.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.59.1-beta.59.1) was the previous accepted baseline, passed on 10 December 2026. [Download Beta 59.1 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.59.1-beta.59.1/CtrlZed-0.59.1-beta.59.1-win-x64.zip).

Beta 59.1 addresses blank pasted pictures and saves picture dimensions in native documents. The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/48516668718) tested rendered colours before selection in both views, PNG transparency, resizing and reopening a saved document. The published ZIP passed the SHA-256 and archive checks.

[Beta 59](https://github.com/martynwalker/CtrlZed/releases/tag/v0.59.0-beta.59) fits pasted pictures within the page margins and adds corner handles to inline pictures. **Insert → Hyperlink** links selected words to a web or email address. Use **Ctrl+K** in Word and WordPerfect, or **Ctrl+K** then **H** in WordStar. **Ctrl+click** opens a link.

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/48513222342) passed on `2474a2ee870f2172dee70290346889f363d798f4`. They covered bitmap paste, mouse resizing in both editing views and hyperlink exchange through CZD and DOCX. The published ZIP passed the SHA-256 and archive checks. Desktop Word rendering remains unverified.

[Beta 58 (0.58.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.58.0-beta.58) was the previous accepted baseline. Martyn confirmed this build as a pass on 9 December 2026. [Download Beta 58 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.58.0-beta.58/CtrlZed-0.58.0-beta.58-win-x64.zip). The [Windows tests and packaging](https://github.com/martynwalker/CtrlZed/actions/runs/48290437252) passed on `eff1b5712f795a89ec1dc37bfe8cc2cc20d248bd`. The published ZIP passed SHA-256 and archive integrity checks.

[Beta 57.1 (0.57.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.57.1-beta.57.1) was an earlier accepted baseline. Martyn confirmed this build as a pass on 8 December 2026. [Download the Windows 64-bit ZIP](https://github.com/martynwalker/CtrlZed/releases/download/v0.57.1-beta.57.1/CtrlZed-0.57.1-beta.57.1-win-x64.zip). The [Windows checks, packaging and publication](https://github.com/martynwalker/CtrlZed/actions/runs/48074012164) passed on `62e3f53d1da54f50a57f14f95b8c3f45316c8b36`.

[Beta 57](https://github.com/martynwalker/CtrlZed/releases/tag/v0.57.0-beta.57) introduced row sizing and decimal alignment. Martyn confirmed that row sizing worked well and requested column sizing and control of the table’s width and position on 8 December 2026.

[Beta 56.2 (0.56.2)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.56.2-beta.56.2) was an earlier accepted baseline. Martyn confirmed the review highlighting fix and passed this build on 5 December 2026. The [Windows tests, packaging and publication](https://github.com/martynwalker/CtrlZed/actions/runs/47513068753) passed on source `41a24f1c9f7ff3002146744ae1ce4d0be7f25120`.

[Beta 56.1 (0.56.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.56.1-beta.56.1) was the preceding development build. The [Windows tests, packaging and publication](https://github.com/martynwalker/CtrlZed/actions/runs/47502358988) passed on source `158f80752db925780e4351ed6ca1cae1a339a660`.

[Beta 56 (0.56.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.56.0-beta.56) was the preceding development build. The [Windows checks, packaging and publication](https://github.com/martynwalker/CtrlZed/actions/runs/47382492211) passed on source `bc40fe13319e5963360c8c913768c6eef6b0e94f`.

## Beta 63 acceptance checks

1. Start with a fresh profile. Open Actions → Manage Macros, restart, then add and remove the last assigned action. Confirm the menu remains. Check an existing profile for duplicate entries.
2. Select 125%, enable Fit and narrow the window. Open and close Navigation and Review panes. Check both editing modes and landscape paper. Widen the window and confirm 125% returns.
3. Restart and check Fit remains selected. Compare line breaks and print preview with Fit disabled.

## Implemented in Beta 62

The consistency pane groups variants, counts occurrences and takes you to the selected passage. You can choose a preferred form, keep an exception or replace one or more occurrences with a single Undo. Dates and repetitions are for manual review. The document dictionary keeps names and terminology separate from your personal dictionary, including when reopening protected CZD files and recovery copies.

Sentiment Rephraser uses your current Writing Mode and an optional tone and audience note. Only **Rephrase** sends a request. The provider receives the text in **Original**, the mode profile, the chosen tone and your note. Changing the inputs invalidates the preview. Applying a replacement uses the opening format of the selection.

## Implemented in Beta 61.1

The printer and document preview share a single CtrlZed window. The document appears while Windows locates the printers. The print button stays disabled until a printer returns valid settings and the page selection is valid. Paper and orientation changes update the printed layout without changing Page Setup. The driver can apply additional colour or sheet transformations after preview.

The tests cover printer changes, unavailability, cancellation, paper and orientation, copy counts, page selection, original numbering, and output through the Windows XPS writer. Physical printer testing remains open.

## Implemented in Beta 61

The paper diagram updates as you edit dimensions in millimetres. Inline pictures remember their requested size through paper and margin changes in CZD. Print Preview fits wide tables and images to the available space. Merged heading rows can repeat and fields on those rows use the continuation page number. Use [Fields and Values](MACROS-AND-FIELDS.md#show-field-codes-or-values) to check page numbers within a manuscript.

Repetition covers top-level tables with a single row group and paragraph headings. With automatically sized columns, picture limits use an estimate of the space each column occupies. [Issue #30](https://github.com/martynwalker/CtrlZed/issues/30) remains deferred.

## Implemented in Beta 60

The [review pane](REVIEW.md) keeps a discussion together under its opening comment. You can reply to a particular message, edit or delete a reply, resolve the thread or reopen it. Character formatting changes appear in blue. Rejecting a deletion can restore different character styles within the same passage.

**Review → Move Selection** and **Place Here** track text moved within or between paragraphs. The source passage must lie within one paragraph. A matching Cut and Paste can also link the two ends. Accepting or rejecting either end decides the whole move. The pane's Undo and Redo buttons share the document's editing history, including comment changes and bulk decisions.

Windows checks used the real reply editor and clipboard, saved and reopened CZD files, restored mixed styles, checked changes across overlapping ranges and exercised Undo and Redo between ordinary edits. DOCX checks included nested replies, linked moves, historical run properties, hyperlink order and rejection of broken references. Picture decisions, paragraph and page layout changes and moves spanning paragraph marks remain outside this release.

## Implemented in Beta 58

The [Table menu](EDITING.md#tables) adds Sum, Average, Minimum and Maximum. A result uses the figures above it and skips earlier calculations. Use **Update Calculations** after editing. Saving, previewing and printing also refresh the results. Keep the master in **.czd** to retain the calculations. Word receives the displayed values.

**Column Margins** sets the space inside the selected columns on each side in millimetres. You can also merge and split cells, set borders and shading, and repeat the first row or several heading rows on subsequent printed pages. The editor shows the headings once. Use Page Preview to check page breaks.

Windows checks covered sterling, percentages, mixed units, protection of edited results, merge and split, Undo and Redo, native reopening, DOCX validation and reimport, and heading placement across print preview pages. Physical printing and desktop Word rendering remain unverified. Use ordinary paragraph headings in top-level tables. Split merges before inserting or deleting whole columns.

## Implemented in Beta 57.1

The [table controls](EDITING.md#tables) now include draggable column dividers, measured widths, equal distribution and left, centre or right alignment at a specified percentage of the available page width. The percentage follows changes in paper size and margins. Internal dividers redistribute space between neighbouring columns.

Windows tests exercised mouse drags in Continuous and Paged Editing, blank tables, Undo and Redo, a 52 mm column, equal distribution, full width, centred and right-aligned layouts, changed margins, native reopening, print preview and DOCX validation and reimport. Physical printing and rendering in desktop Word remain unverified.

## Implemented in Beta 57

### Table editing

The [table guide](EDITING.md#tables) covers insertion on either side of a selection, deletion, row sizing by dragging or millimetres, automatic height and Text or Number columns. The requested height is a minimum so additional lines remain visible. Number aligns a single figure per cell on its decimal point and treats an integer as having an implied point after its last digit.

The Windows regression checks rendered positions before and after editing and reopening, row height and divider detection, column and grid undo, native settings and the print layout copy. Manual checks remain for dragging in both views, physical printing and interchange with desktop Word. Merged cells and editable Word decimal tabs remain outside this release.

## Implemented in Beta 56.2

Selected review entries have an independent on-screen highlight in Continuous and Paged Editing. The right-hand pane retains focus, and the selected revision remains visible even when the document contains no comments.

The Windows test clicks an insertion in a document with no comments and checks the rendered highlight while the list has keyboard focus. It covers both views at 125%, scrolling, wrapped text, deletion positions and closing the pane.

## Implemented in Beta 56.1

The [review pane](REVIEW.md) navigates to individual lines and shows clickable, non-printing comment markers in both editing views. Word import reads nested edits and offers a separate working copy when formatting history or tracked picture insertions need the original.

Windows tests checked navigation and marker placement in Continuous and Paged Editing, reopening a comment from its marker, nested revisions, picture import and protection of the original. Desktop Word testing remains outstanding.

## Implemented in Beta 56

[Comments and tracked changes](REVIEW.md) covers manuscript review, CZD storage and Word exchange. Windows checks exercised replacement, Undo and Redo, comment navigation and resolution, print output, individual and bulk decisions, earlier notes, mixed formatting, field positions and independently constructed Word markup. Desktop Word testing remains outstanding.

## Earlier releases

Beta 55 (`0.55.0-beta.55`) was an earlier accepted baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/46621627705) on source `5fcb4a86f1ab3ec7aa676beac47452a06023384d`, including packaging and publication on 1 December 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. Native Help routing and all manual paths/anchors were checked, and the final Help menu was inspected. Martyn confirmed Beta 55 as a pass on 4 December 2026.

Beta 54 (`0.54.0-beta.54`) was the preceding development baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45652237595) on source `1fe1371e1180f8ca416992e3c8dddc8eff38649a`, including packaging and publication on 25 November 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. AI Settings and both provider-selector screenshots were inspected. No separate user pass was recorded for Beta 54.

Beta 53.1 (`0.53.1-beta.53.1`) was the preceding development baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45615954830) on source `43e6ff8a3f3e0ed55732f3d3039e0883b9665bc3`, including packaging and publication on 25 November 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. Busy, success and error workshop screenshots were inspected. No separate user pass was recorded for Beta 53.1.

Beta 53 (`0.53.0-beta.53`) was the preceding development baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45589758528) on source `799eb1cb1b2f4de135a8b441da64d21cf76276d1`, including packaging and publication on 25 November 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. The final Wordplay Workshop screenshot was inspected. No separate user pass was recorded for Beta 53.

Beta 52 (`0.52.0-beta.52`) was the previous accepted baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45457086330) on source `9a14abbacfcc5218660767463c557ff336987ad6`, including packaging and publication on 24 November 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. The final Story Workshop screenshot was inspected. Martyn confirmed Beta 52 and Story Workshop as a first-time pass on 25 November 2026.

Beta 51 (`0.51.0-beta.51`) was the preceding accepted baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45439998902) on source `da6f33cbb2ba01b11a894e48d972e949a139aadc`, including packaging and publication on 24 November 2026. The release ZIP comes from that tested source; baseline promotion adds release documentation. The final Windows dialogue screenshot was inspected. Martyn confirmed Beta 51 and Character Voice as a pass on 24 November 2026.

Beta 50.2 (`0.50.2-beta.50.2`) was the preceding accepted baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45408843008) on source `c4c225e2108d70032bc125e7ee721a0d32b6541b`, including packaging and publication on 24 November 2026. The release ZIP is built from that tested source; baseline promotion adds release documentation. The final Windows toolbar screenshot was inspected. Martyn accepted Beta 50.2 on 24 November 2026 after reviewing the original transparent icon.

Beta 50.1 (`0.50.1-beta.50.1`) was the preceding accepted functional baseline. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45368663583) on source `6d12d8e503cd40fc8b11702df3af88a25923bf6d`, including packaging and publication on 24 November 2026. Martyn reported it as all good on 24 November, with the colour-icon square as a cosmetic follow-up addressed in Beta 50.2.

Beta 50 (`0.50.0-beta.50`) was the preceding development release. The [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45293288540) on source `26afca04def681354f61875b3e8361179519ecfd`, including packaging and publication on 24 November 2026.

Beta 49 (`0.49.0-beta.49`) was the preceding user-accepted baseline. Its [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45196647649) on source commit `bae79ec445f4af4a2f9514b24ac5a030777086f2`, including packaging and prerelease publication. Martyn confirmed Beta 49 as a pass on 23 November 2026.

Beta 48 (`0.48.0-beta.48`) was the preceding user-accepted baseline. The [Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45036690638) on source commit `0d630c7e8e260ece357abc4b01169c975ed210dc`. The release ZIP comes from that source; baseline promotion adds release documentation. Martyn confirmed Beta 48 as a pass on 22 November 2026, reporting that it works extremely well.

Beta 47 was the preceding development release. Its vector creation was reported working, with a separate low-priority Page Editing display report tracked as [issue #30](https://github.com/martynwalker/CtrlZed/issues/30); overall acceptance was not recorded.

Beta 46.2 was the previous accepted baseline. Martyn confirmed it as a pass on 22 November 2026 after retesting Return/navigation. Beta 48 builds forward from Beta 47 and retains that accepted work.

Beta 45.1 (`0.45.1-beta.45.1`) was the previous user-accepted baseline, confirmed as a pass by Martyn on 21 November 2026. Beta 46.2 builds forward from that source.

## Implemented in Beta 55 — maintained GitHub help

- [x] Add a User Guide entry and route Language Assistance, Coming Soon and Word Choice & Poetry directly to maintained GitHub chapters.
- [x] Remove duplicate embedded prose while preserving native keyboard-profile help, existing command wrappers and About.
- [x] Document editing, formats, recovery, protection, styles, pages, images, signatures, fields, macros, language tools, fonts and creative workshops through one manual index.
- [x] Audit delivered features against the actual source; distinguish partial implementations and remaining work in the current roadmap.
- [x] Validate documentation paths/anchors and native routed-click/no-op/failure behaviour, then run every existing Windows release gate.

All Windows release checks passed. The documentation validator checked the complete manual index and local file/heading links. Native Help tests checked each actual menu route, no browser work on opening the menu, duplicate prevention, unchanged rich manuscript state, browser-launch errors and the retained local Keyboard Shortcuts/About dialogues. The final Help menu was inspected. Help content can be corrected on GitHub without an application rebuild; changing application commands still needs a release. No native document format, AI-provider or editing behaviour changes.

## Implemented in Beta 54 — AI Settings and workshop providers

- [x] Dedicated provider/model/direct-key settings with a saved default, existing credential retention, per-provider drafts, explicit key removal and Cancel without writes.
- [x] Wordplay and Story provider selectors initialised from the default, with local choices outside document metadata.
- [x] Explicit provider routing, provider/model/key-change cancellation and late-response guards.
- [x] AI settings entry points open configuration directly; ordinary writing and macro assistants remain available separately.
- [x] Windows settings persistence, protected-key handling, provider routing, cancellation and all existing release gates.

All Windows release checks passed. Real settings windows exercised existing configuration, per-provider drafts, Save/Cancel/Close, blank-key retention, explicit removal/replacement and failed-save rollback. Synthetic HTTP/model fixtures verified explicit provider/model routing, absence of implicit requests, local/default isolation and late replies after provider/model/key changes. AI Settings and both workshop provider-selector screenshots were inspected. Opening, switching and saving make no AI requests. Direct API keys remain protected with Windows-user DPAPI; named macro secrets are separate. No document format changes. Floating-picture issue #30 stays deferred.

## Implemented in Beta 53.1 — workshop activity and reply reliability

On 25 November, Wordplay Workshop reported an unreadable association reply after an initial successful exploration. That exact error occurs at JSON syntax parsing. Beta 53 requested plain text and relied on prompt instructions for the response format. The screenshot does not establish whether the unreadable reply was wrapped, incomplete or otherwise non-JSON; no raw reply was retained. Repeated requests do not carry old results or favourites into the prompt.

- [x] Explicit OpenAI JSON-schema output for both workshops, without changing the chosen model/provider or ordinary free-text AI calls.
- [x] Provider refusal/incomplete/failure/empty-response diagnostics and a timeout distinct from user cancellation; no automatic retries or raw-reply logging.
- [x] Conservative whole-document JSON fence/BOM compatibility, retaining all semantic, size, identity and source-anchor validation.
- [x] Activity bars and elapsed time, green success/red errors, immediate cancellation/close stop and generation-owned late-reply guards.
- [x] Invalid local input cancels before validation so an old request cannot commit against changed visible input.
- [x] Windows native HTTP fixtures, repeated requests, gauge/colour/cancellation, existing persistence and editing release gates.

All Windows release checks passed. Deterministic HTTP/model fixtures cover complete and wrapped replies, unreadable/refused/incomplete/failed/empty replies, timeout and cancellation, repeated successful requests, retained favourites/planning, invalid local edits and old-completion guards. The activity indicators, elapsed time and green/red status were checked in real windows and the diagnostic screenshots were inspected. These checks make no live AI calls. No saved file format changes. The low-priority Page Editing floating-picture issue #30 stays deferred.

## Implemented in Beta 53 — Wordplay Workshop

- [x] Independent General-default axes for form, style, comic flavour, device, subject/target and physical/situational wordplay.
- [x] Bounded per-document pile, options, generated directions and independent favourites, including native/protected/recovery support alongside Story Workshop.
- [x] Explicit source-linked AI exploration, editable examples, favourite bank, Copy and guarded manuscript application.
- [x] Windows taxonomy, source evidence, UI, cancellation, native/recovery/export and existing release gates.

All Windows release checks passed. They cover independent creative choices, exact-source associations and strict responses, both workshops' native/protected/recovery records, rich manuscript application/Undo, edited favourite retention and provenance, offline saved-idea use, body exports, read-only controls and obsolete responses. Automated AI checks use deterministic examples; live wordplay quality remains the writer's judgement. Beta 52 is accepted. The low-priority Page Editing floating-picture issue #30 remains deferred.

## Implemented in Beta 52 — Story Workshop

- [x] Versioned, bounded per-document planning metadata for cast, characterisation, five arc stages, story logic, event cards, fair-play clues, questions and workshop conversation.
- [x] Native and protected `.czd` capture/restore, recovery and document isolation; native Save and explicit body-only non-native export.
- [x] Guided explicit-request conversation, strict proposal patches and confirmed-decision conflict protection.
- [x] Editable structured character/storyboard views, planning Undo and own-character access to Character Voice.
- [x] Windows metadata, conversation, cancellation, native/recovery/export and existing release gates.

All Windows release checks passed. They cover complete native/protected/recovery metadata, old-file/document isolation, body and print separation, body-export protection, explicit conversational requests, editable cast/arcs/storyboard, planning Undo, own-character voice profiles and late-response guards. Automated AI checks use a deterministic provider; live literary judgement remains the author's decision. The low-priority Page Editing floating-picture issue #30 stays deferred.

## Implemented in Beta 51 — Character Voice

- [x] First-class Review/context-menu preview for selected or pasted prose, with author → character searches.
- [x] Built-in original trait profiles for Aubrey, Maturin, Holmes, Watson, Elizabeth Bennet and Darcy; editable notes, four delivery modes and a meaning/audience hint.
- [x] Local partial-name/alias filtering, with explicit AI discovery for further authors and characters; discovery receives no prose and suggestions are labelled for review.
- [x] Separate explicit rewrite through the configured direct AI provider, current Writing Mode and AI language-service opt-in; strict bounded responses and cancellation/stale guards.
- [x] Captured ordinary-text destination, multi-paragraph replacement or caret insertion, retained opening format and one native Undo.
- [x] Windows deterministic service, preview, cancellation, editing and existing release gates.

All Windows release checks passed, including both-view rich replacement/Undo, selected boundary spaces and paragraph separators with unchanged following formatting, pasted insertion, manual page breaks, explicit private discovery, real preview actions, cancellation and stale configurations. Martyn accepted the feature on 24 November 2026. Automated tests use a deterministic transport; live literary interpretation and prose quality are assessed by the writer. No document text or generated profile/result is persisted by this feature. The low-priority Page Editing floating-picture issue #30 remains deferred.

## Corrected in Beta 50.2 — original colour-picker artwork

Martyn reported Beta 50.1 as functionally all good on 24 November 2026 and requested removal of the square around the colour icon.

- [x] Recover and use the original 32×32 transparent pinwheel from the saved ColourPicker v1.0.0 icon resource, with no screenshot background or crop.
- [x] Remove square button chrome while retaining the same 26×24 clickable target, action and accessible name, with rounded hover/pressed feedback.
- [x] Retain all existing Windows release checks and inspect the toolbar at rest.

All Windows release checks passed and the final toolbar screenshot was inspected. The patch changes presentation only. The embedded PNG is the original 32×32 RGBA resource (SHA-256 `b18675ee0c2d13e878052807679d6d0870026bc008e7f1f67c82c8e66d2cd588`); its transparent corners are retained.

## Implemented in Beta 50.1 — preview clicks and text colour

- [x] Activate a clicked Google Fonts result immediately, open Preview while it downloads and reuse verified cached previews on repeated clicks.
- [x] Keep programmatic first-result selection passive and installation explicitly gated by licence acknowledgement and an Install action.
- [x] Add Format → Text Colour and the supplied colour-picker image in the toolbar before Fields, using the existing native Windows palette.
- [x] Foreground-only selection editing and future-typing colour through the shared insertion bridge, preserving pending font choices and existing text formatting.
- [x] Windows physical-click, palette-routing, cancellation, rich editing/Undo, pending-choice composition and persistence checks alongside all existing gates.

All Windows release checks passed. The product patch builds forward from the tested Beta 50 source; selected foreground is preserved in native, protected-native and DOCX saves, while unchanged character/paragraph properties and original letters remain intact. Martyn reported Beta 50.1 as functionally all good on 24 November 2026, with the icon correction recorded above.

## Implemented in Beta 50 — Google Fonts

- [x] Generate a pinned supported-static-font catalogue from the official source, retaining real face metadata, licence text and notices.
- [x] Local discovery and optional direct-provider AI ranking without sending the document sample.
- [x] Explicit download of a verified real private-file preview, with no document changes or installation during search/preview.
- [x] Explicit per-user installation, existing-registration protection, transaction rollback and source/licence receipts.
- [x] Honest restart guidance for WPF's cached installed-font list; continue applying ordinary installed family names through the accepted finder.
- [x] Windows catalogue/download/preview/UI/install checks alongside every accepted editing gate.

All Windows release checks passed. The catalogue scans 2,042 source families and supplies 1,423 supported static families; 607 variable/unsupported families and 12 families without a recognised complete licence record are excluded. The source pin is `06bfe0d62a98375cb09c942fa18e68bd32cff057` of the official Google Fonts repository. The [Google Fonts guide](ONLINE-FONTS.md) records the workflow and static-font scope. Broader catalogues, variable fonts and generated fonts remain queued.

## Implemented in Beta 49 — installed Font Finder

- [x] Format → Find a Font, installed-family catalogue, local name/description search and Writing Mode ranking.
- [x] Real editable previews, eight or fewer installed choices, exact family/alias handling and explicit standard emphasis.
- [x] Separate optional Ask AI through the configured direct provider; strict source whitelist and bounded catalogue scope. Document sample text stays local.
- [x] Explicit captured-selection/caret apply and named-style updates preserving other character/paragraph settings, stable identities and aliases.
- [x] Cancellable modeless requests, stale query/mode/provider/document guards and no document changes during search or preview.
- [x] Guard the first inserted text span against WPF clearing pending font properties when keyboard/document languages differ, without changing either language or keyboard layout. Defer interior-word caret changes so existing letters keep their formatting.
- [x] Deterministic Windows search/schema/privacy tests, real modeless windows and Close, both editing views, native input, rich range/Undo/Redo, inside-word source fidelity, stale destinations and named-style/native persistence.

The full Windows release gate passed on 23 November 2026. The release ZIP is built from the tested source above; baseline promotion adds release documentation. The [usage guide](FONT-FINDER.md) records the workflow and scope. Selection formatting uses native document Undo; saved named-style definitions are outside that Undo history. Online catalogue discovery, licence-aware download/install and generated fonts remain queued. Martyn accepted Beta 49 as a pass on 23 November 2026.

## Implemented in Beta 48

- [x] Finish Sentence in Review and text context menus, using the current Writing Mode and selected inflection.
- [x] Six built-ins, custom named inflections, three strength levels and an optional meaning hint.
- [x] Three sentence previews with highlighted proposed words, editable wording and explicit insertion.
- [x] Accurate caret insertion or short phrase replacement, retained destination formatting and single-operation Undo.
- [x] Automatic, Paragraph, Section and Whole document context; complete-source ordered summarisation for larger contexts and bounded memory-only cache.
- [x] Explicit AI opt-in and configured provider, cancellation and stale-source/mode/provider protection.
- [x] Safe and compiled macro preview access without automatic generation or document changes; compatibility with older safe-macro starter references.
- [x] Windows deterministic-provider gates for strict responses, context coverage, preferences, cancellation/cache, real UI, rich range fidelity, both views and macro wrappers.

The [usage guide](SENTENCE-COMPLETION.md) records the supported workflow and limits. Live model quality and real-provider configuration are assessed manually; the automated release gate uses a deterministic provider. Custom inflections/last choices persist locally; portable profile-archive inclusion is later work. The previously reported [Page Editing floating-picture issue #30](https://github.com/martynwalker/CtrlZed/issues/30) is explicitly deferred at low priority.

## Implemented in Beta 47

- [x] Import supported outlined SVG signatures and retain a canonical vector master with a readable bitmap fallback.
- [x] Trace raster signatures to cropped, single-ink SVG contours with transparent backgrounds and preserved holes/dots.
- [x] Review original/result previews; adjust threshold, light ink and colour; export SVG and prevent stale trace acceptance.
- [x] Configure the named profile signature and retain existing safe/compiled macro interfaces and 40 mm placement.
- [x] Embed vector masters and exact dimensions in native documents and recovery, independently of the profile original; preserve them in portable profiles.
- [x] Use vector drawing sources for inline/floating editing and printing; retain RTF/current-DOCX bitmap compatibility.
- [x] Gate the release on real preview interaction, insertion/Cut Undo/Redo, clipboard/DOCX fallback pixels, tracing/SVG pixel checks, macros, native/profile/recovery persistence and vector print sources, alongside all accepted editing checks.

SVG scope: outlined paths/basic shapes/groups and solid paints are supported. Text, CSS, gradients/effects, linked/embedded content and SVG root transforms must be converted to supported paths. Clipboard, RTF and current-DOCX interchange use the bitmap fallback; native `.czd` and profiles retain the vector master.

## Corrected in Beta 46.2

A [baseline Windows reproduction](https://github.com/martynwalker/CtrlZed/actions/runs/45008775733) confirmed two causes: old automatic boundary positions became extra provisional sheets after Return, and native paragraph splitting copied direct/manual page breaks into new blank paragraphs.

- [x] Refill provisional pages using current text geometry and actual explicit breaks; keep the settled print map authoritative.
- [x] Retain one direct/manual boundary when Return inserts a blank line before its paragraph; preserve intentional named-style page-break rules.
- [x] Physically navigate by thumbnail and press Return five times, checking live/thumbnail/print page counts and stable re-navigation.
- [x] Check paragraph count, deliberate page-break count and Undo, plus WPF command and safe-macro paragraph insertion.
- [x] Decode imported DOCX pictures from a detached seekable stream, removing the background image-read/ZIP-disposal race established by a captured crash stack. Check decoded pixels and readiness immediately after import; run the full document suite in six normal processes.
- [x] Retain the scrolling, picture, style, clipboard, macro and menu-responsiveness release gates.

## Corrected in Beta 46.1

- [x] Preserve manual wheel/scrollbar browsing through pagination and native bring-into-view requests while retaining caret reveal during editing and keyboard movement.
- [x] Route ordinary paged wheel input to the outer document viewer, respecting Windows wheel settings.
- [x] Remove pagination invalidation caused by applying a map changing the projected page height.
- [x] Keep existing page thumbnails interactive while a new map is pending; follow live anchors and suppress navigation from internal selection restoration.
- [x] Refresh thumbnails after text/picture changes, including both floating-image layers and header/footer text.
- [x] Gate the patch on physical wheel input, retained browse offsets, typing after browsing, thumbnail pixel changes, pending navigation and repeat-click navigation.

## Implemented in Beta 46

- [x] Separate paper pages, margins and gaps with click-to-edit positioning in Paged Editing.
- [x] One canonical RichTextBox/document for typing, selection, clipboard commands, Undo/Redo and existing macros.
- [x] Live provisional page boundaries and automatic caret scrolling while background pagination waits for idle.
- [x] Preserve paragraph layout omitted by RTF and map worker positions back to canonical text offsets.
- [x] Render floating pictures independently of short text slices, preserving full-height signatures and anchor-page positioning.
- [x] Persist an optional picture page offset and apply it in editing, continuous view and printing.
- [x] Gate the release on physical page input, cross-page selection/Undo, visible caret movement, view/document fidelity, macro insertion, picture reflow and tall-image pixel agreement with print preview.
- [x] Retain the 600-paragraph menu-responsiveness check in Paged mode and all existing functional/style/clipboard checks.

Scope: this is the first stage of page-by-page editing. Field-code and non-printing-comment representations can differ from printed output, and advanced tables/oversized objects still need further layout work. Full Word publishing fidelity is not claimed.

## Corrected in Beta 45.1

On 21 November 2026, Martyn reported that normal Ctrl+V lost formatting when copying from a web page or ChatGPT. A [Windows reproduction run](https://github.com/martynwalker/CtrlZed/actions/runs/44888914303) confirmed that the HTML-plus-text clipboard case fell back to plain text; native RTF and CtrlZed/WPF paste retained their formatting.

- [x] Convert HTML clipboard fragments for normal Paste when no native rich format is selected, preserving supported font/colour/emphasis, links, headings and paragraph/line breaks.
- [x] Keep Ctrl+Shift+V as the plain-text command using destination formatting.
- [x] Preserve only the selected CF_HTML fragment while retaining inherited inline formatting and handling UTF-8 byte offsets.
- [x] Exercise both physical shortcuts with browser HTML, RTF and real CtrlZed copied content, checking actual formatting properties, selection replacement, Undo/Redo and the unchanged clipboard.
- [x] Retain the existing document, following-style and menu-responsiveness release gates.

## Implemented in Beta 45

### Named styles and paragraph controls

- [x] Expand each style set beyond the six built-in styles, with additional named styles in the visible Styles list.
- [x] Add New Style, Rename Style and Delete Style controls while protecting the six built-in names.
- [x] Add paragraph spacing before/after, left/right indentation, first-line or hanging indentation, automatic or explicit line height, keep-with-next, keep-together, page-break-before and heading outline level.
- [x] Retain stable custom style identities and rename aliases so existing named macro references remain usable.
- [x] Store style definitions, paragraph identities and paragraph layout in native `.czd` files, and support custom named styles and the implemented paragraph properties in DOCX interchange.
- [x] Apply the active set's current name when copied sets share a custom style identity.
- [x] Share following-style behaviour between Return, safe-macro `NEW_PARAGRAPH` and compiled macros using `EditingCommands.EnterParagraphBreak`. Soft breaks and splits within an existing paragraph keep the current style.

### Suggested filename on first save

- [x] Prefer the first non-empty recognised heading; otherwise use the first sentence.
- [x] Produce a Windows-safe suggestion with normalised whitespace, a sensible length and a fallback for empty/unusable text.
- [x] Supply an editable suggestion to first-save entry points, including Save As for an unsaved document, while allowing the chosen file type and extension to be handled normally.
- [x] Preserve existing filenames on subsequent saves and retain the normal Save dialogue cancellation path.

### Ctrl+Shift+V — paste unformatted text

- [x] Add Edit → Paste Unformatted Text and Ctrl+Shift+V, including shortcut help.
- [x] Insert clipboard text and line breaks using the destination typing format, replacing the selection where appropriate.
- [x] Discard source fonts, sizes, emphasis, colours, embedded objects/images and link behaviour. Visible link text may remain as ordinary text.
- [x] Reserve Ctrl+Shift+V before macro dispatch, retain existing macro definitions and identify reserved-key conflicts.
- [x] Preserve ordinary Ctrl+V rich paste, one-operation Undo and safe no-op behaviour for an empty/image-only clipboard or a read-only editor.

## Verification and promotion

The release gate includes the Windows build, self-contained publish, launch check, online-font catalogue/download/preview/per-user-installation checks, deterministic-provider installed Font Finder and sentence-completion regressions, document-fidelity/filename self-tests, actual following-style keyboard checks, menu responsiveness, custom-style/native/DOCX persistence, rich/plain-text-paste checks and physical paged-editing/picture regressions. The last complete run must pass before publishing the release or promoting the GitHub baseline.

The style checks exercise a renamed style in a copied set; paragraph settings on heading/body text and inside a table; native `.czd` save/reopen; custom DOCX style and layout round trips; and Return and macro insertion paths. The filename checks exercise heading/sentence precedence, abbreviations, Windows filename sanitisation, fallback names and length handling.

Martyn accepted Beta 45.1 as a pass on 21 November 2026. This records overall release acceptance; automated naming checks cover the naming rules and do not independently test every native Save-dialogue interaction.

Beta 55 Windows build, all functional regressions, packaging and publication passed in [run 46621627705](https://github.com/martynwalker/CtrlZed/actions/runs/46621627705). Martyn confirmed Beta 55 as a pass on 4 December 2026. Beta 56.2 superseded it on 5 December 2026.

## Remaining queue

The current [Coming Soon page](COMING-SOON.md) and remaining [language-intelligence backlog](https://github.com/martynwalker/CtrlZed/issues/17) remain separate. This release does not claim to deliver complete page-editing fidelity for fields/comments and advanced layout, broader online font-catalogues and variable-font support, experimental generated fonts, further SVG artwork support, Bitwarden integration or complete Word publishing fidelity.

## Beta 64 accepted

Check SVG export and reimport with a bold coloured title. Preview a long table with numbered items and a small table in its heading. Confirm the editor retains one heading.

## Beta 65 accepted

Check the alphabet preview against the exported sheet in Xara, export a two-line title and reopen artwork with local linear and radial gradients.

## Beta 66 accepted

Test searching replies by mention after reopening a DOCX. Check print preview across row groups and reopen mixed vector and raster artwork.

## Beta 67 accepted

Check mixed emphasis on a reply after CZD and DOCX exchange. Filter by mention and print the resulting HTML report.

## Beta 68 and 68.1 accepted

Check a custom alphabet sheet with repeated initials, a transformed SVG gradient and a formatted reply after DOCX exchange.

## Beta 69 accepted

Check links in comments and replies after DOCX exchange. Filter and copy addresses, then inspect the report and import a percentage gradient.

## Beta 70 accepted

Check screenshots and file attachments on replies, native and Word exchange, thumbnail enlargement, picture filtering and printable reports.

## Beta 71 accepted

Check picture order and labelled links on a reply after CZD and DOCX exchange. Confirm filtered reports retain every matching picture.

## Beta 72 accepted

Check a coloured, highlighted reply with mixed point sizes through CZD, DOCX and printable reports.

## Beta 73 candidate

Check decisions on a saved Word document, reopen the separate output and compare against the original.
