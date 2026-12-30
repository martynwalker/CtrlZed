# CtrlZed

**The word processor that knows its place.**

CtrlZed is a lightweight, keyboard-friendly Windows word processor. The project is human-directed and AI-authored, released under the MIT licence.

## Using CtrlZed

Start with the [User Guide](docs/USER-GUIDE.md) for document editing, formatting, page layout, pictures, fields, macros, language assistance and writing tools. [Coming Soon](docs/COMING-SOON.md) separates remaining work from delivered features. The Help menu opens the maintained GitHub chapters; keyboard-profile shortcut help remains inside the application.

## Current baseline and latest prerelease

[Beta 70 (0.70.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.70.0-beta.70) is the **accepted baseline** for future development. Martyn confirmed this build as a pass on 30 December 2026. [Download Beta 70 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.70.0-beta.70/CtrlZed-0.70.0-beta.70-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.70.0-beta.70/CtrlZed-0.70.0-beta.70-win-x64.sha256).

Select a passage and choose **Review → [Sentiment Rephraser](docs/LANGUAGE-ASSISTANCE.md#sentiment-rephraser)…** below **Character Voice**. The default tone follows your Writing Mode. You can edit the proposed wording before copying it or applying it.

Use **Review → [Check Consistency](docs/LANGUAGE-ASSISTANCE.md#check-consistency)…** to compare spelling, names, dates, units and repeated phrases locally. Save the manuscript as **.czd** to keep its [Document Dictionary](docs/LANGUAGE-ASSISTANCE.md#document-dictionary) and editorial choices with it.

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/50129156620) passed on `a1a476a2c9245155fe831fe1f1507bd92acc05d8`. The release ZIP passed the archive and SHA-256 checks. The rephrasing tests used simulated AI replies to check request contents, preview, cancellation, editing and Undo. Check the meaning, figures and commitments in the wording returned by your provider.

[Beta 61.1 (0.61.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.61.1-beta.61.1) was the previous accepted baseline, passed on 17 December 2026. [Download Beta 61.1 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.1-beta.61.1/CtrlZed-0.61.1-beta.61.1-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.1-beta.61.1/CtrlZed-0.61.1-beta.61.1-win-x64.sha256).

**File → Print** now shows the document beside the printer controls. Choose the paper and orientation, check the result and select **Print** once. For a single page, move to it in the preview and choose **Current preview page**. See [Preview and print](docs/EDITING.md#preview-and-print).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/50112811639) passed on `4508a0a4752f134789d103c390dd8c2622061fbb`. The tests used simulated printers for the dialogue and checked the selected page in an XPS file written by Windows. Windows also validated a landscape job with the Microsoft Print to PDF driver without sending it. The release ZIP passed the archive and SHA-256 checks. The automated checks did not cover a physical printer or its preferences dialogue.

[Beta 61 (0.61.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.61.0-beta.61) was the previous accepted baseline, passed on 17 December 2026. [Download Beta 61 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.0-beta.61/CtrlZed-0.61.0-beta.61-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.61.0-beta.61/CtrlZed-0.61.0-beta.61-win-x64.sha256).

Use **File → Page Setup** to check the current paper and margins or set a custom sheet size. **View → Page Preview** fits the page or its width and lets you jump to a page. In Beta 61, **File → Print** showed the preview after the printer settings dialogue. See [pages and printing](docs/EDITING.md#pages-navigation-and-printing).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49025118851) passed on `aa005341151af492ec49b8671be7d563f4ab5465`. They covered the Page Setup dialogue, preview scale and navigation, simulated printer margins, picture resizing and reopening, body fields and continued tables. The release ZIP passed the archive and SHA-256 checks. Physical printing remains unverified.

[Beta 60.1 (0.60.1)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.60.1-beta.60.1) was the previous accepted baseline, passed on 12 December 2026. [Download Beta 60.1 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.1-beta.60.1/CtrlZed-0.60.1-beta.60.1-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.1-beta.60.1/CtrlZed-0.60.1-beta.60.1-win-x64.sha256).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49008963530) passed on `d3b8b02c83a73497b4a46e103c02099b76b351c5`. The release ZIP passed the archive and SHA-256 checks. Voice tests used simulated responses. They confirm the controls and request contents, leaving the literary interpretation to the reader.

In [Character Voice](docs/CHARACTER-VOICE.md), select **Willie Rushton → Himself** to preview the author's own delivery. Jane Austen has **Herself**. Authors found through AI have **Author’s own voice**. You can edit the notes and choose **Rewrite** without looking up a fictional character.

[Beta 60 (0.60.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.60.0-beta.60) was the previous prerelease. [Download Beta 60 for 64-bit Windows](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.0-beta.60/CtrlZed-0.60.0-beta.60-win-x64.zip) · [SHA-256](https://github.com/martynwalker/CtrlZed/releases/download/v0.60.0-beta.60/CtrlZed-0.60.0-beta.60-win-x64.sha256).

The [Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/49002394646) passed on `e03e42242770d66ea69a1463c74621ffba22d118`. They covered the review pane, native reopening, independent DOCX examples, Open XML validation and the earlier feature tests. The release ZIP passed integrity and SHA-256 checks. Desktop Microsoft Word remains unverified.

Use **Review → Comments and Changes** to reply to a specific reviewer, inspect a formatting change or decide a move from either end. Rejecting deleted text restores its supported character formatting. Undo and Redo work for individual and bulk decisions. See the [review guide](docs/REVIEW.md) for step-by-step examples and Word exchange limits.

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

An earlier accepted baseline was **[Beta 55 (0.55.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.55.0-beta.55)**. Its [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/46621627705) on source `5fcb4a86f1ab3ec7aa676beac47452a06023384d`, including packaging and publication. **Martyn confirmed Beta 55 as a pass on 4 December 2026.**

An earlier accepted baseline was **[Beta 52 (0.52.0)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.52.0-beta.52)**. Its [full Windows release gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45457086330) on source `9a14abbacfcc5218660767463c557ff336987ad6`, including packaging and publication. **Martyn confirmed Beta 52 and Story Workshop as a first-time pass on 25 November 2026.**

[Beta 51](https://github.com/martynwalker/CtrlZed/releases/tag/v0.51.0-beta.51) was the preceding accepted baseline, confirmed on 24 November 2026 after the [Windows gate](https://github.com/martynwalker/CtrlZed/actions/runs/45439998902) verified source `da6f33cbb2ba01b11a894e48d972e949a139aadc`.

[Beta 50.2 (0.50.2)](https://github.com/martynwalker/CtrlZed/releases/tag/v0.50.2-beta.50.2) was the preceding accepted baseline, confirmed on 24 November 2026 after reviewing the original transparent colour icon. Its [Windows gate passed](https://github.com/martynwalker/CtrlZed/actions/runs/45408843008) on source `c4c225e2108d70032bc125e7ee721a0d32b6541b`.

[Beta 50.1](https://github.com/martynwalker/CtrlZed/releases/tag/v0.50.1-beta.50.1) was functionally accepted on 24 November, with the icon correction delivered and accepted in Beta 50.2. [Beta 49](https://github.com/martynwalker/CtrlZed/releases/tag/v0.49.0-beta.49) was accepted on 23 November after the [Windows gate](https://github.com/martynwalker/CtrlZed/actions/runs/45196647649) verified source `bae79ec445f4af4a2f9514b24ac5a030777086f2`.

[Beta 48](https://github.com/martynwalker/CtrlZed/releases/tag/v0.48.0-beta.48) was the preceding accepted baseline, passed by Martyn on 22 November 2026 after the [Windows gate](https://github.com/martynwalker/CtrlZed/actions/runs/45036690638) verified source `0d630c7e8e260ece357abc4b01169c975ed210dc`. Beta 46.2 and Beta 45.1 were accepted on 22 and 21 November respectively. All later development builds forward from that work.

The [release record and remaining queue](docs/NEXT-RELEASE.md) distinguishes delivered work, automated verification, user acceptance and later ideas.

### Beta 58 — calculations and table formatting

The [Table menu](docs/EDITING.md#tables) adds Sum, Average, Minimum and Maximum. A result uses the figures above it and skips earlier calculations. Use **Update Calculations** after editing. Saving, previewing and printing also refresh the results. Keep the master in **.czd** to retain the calculations. Word receives the displayed values.

**Column Margins** sets the space inside the selected columns on each side in millimetres. You can also merge and split cells, set borders and shading, and repeat the first row or several heading rows on subsequent printed pages. The editor shows the headings once. Use Page Preview to check page breaks.

### Beta 57.1 — column widths and table position

Drag an internal divider or enter a column width in millimetres. Use [Table Width and Alignment](docs/EDITING.md#tables) to centre a table at 80% of the space between the page margins, for example. New tables start at 100% with equal columns.

### Beta 57 — table editing

Use the [Table menu](docs/EDITING.md#tables) to add or remove rows and columns. Drag a row boundary or enter a height in millimetres. Choose **Column Type → Number** to align figures on the decimal point while preserving the precision of each entry. Save as `.czd` to retain these settings.

### Beta 56.2 — visible review selections

The [review pane](docs/REVIEW.md) keeps the selected passage highlighted in both editing views while the list has keyboard focus. Green indicates an insertion, amber a comment and a red bar the location of deleted wording.

### Beta 56.1 — comment navigation and Word working copies

Click a margin marker in either editing view to open the [review pane](docs/REVIEW.md) and select the passage. Word files with supported nested edits, formatting history and inserted pictures can now open as working copies.

### Beta 56 — comments and tracked changes

Use **Review → Track Changes** and **Review → Comments and Changes** to review text edits and manage comments. The [review guide](docs/REVIEW.md) explains Word exchange and its limits.

### Beta 55 — maintained GitHub help

- Help → User Guide opens a practical manual covering the built-in editing, document, page, image, field, macro, language and AI writing features.
- Language Assistance, Coming Soon and Word Choice & Poetry open dedicated GitHub chapters. Delivered and remaining work are distinguished; the old embedded help text is removed.
- Keyboard Shortcuts remains local to the selected keyboard profile. Help menus open without network activity; clicking a topic opens the default browser, with its destination shown if launching fails.
- Local documentation paths/anchors and native menu routing are checked alongside all existing Windows release gates. All Windows checks passed. The final Help menu was inspected.

### Beta 54 — AI Settings and workshop providers

- **Tools → AI Settings…** manages ChatGPT, Claude and Gemini model IDs, direct API keys and the saved application default. Existing direct credentials are retained; blank key fields preserve them, and key removal is explicit. Changes are staged until Save.
- Wordplay and Story Workshops begin with the saved default and offer a per-window provider dropdown with model/key status. A local choice leaves the global default and document metadata unchanged.
- Changing provider or its configuration cancels unfinished work; a late response cannot commit across that change. Other assistant configuration buttons open the same dedicated settings screen.
- Opening, editing and saving settings make no AI calls. Direct keys remain encrypted for the current Windows user; named macro secrets remain separate. The full Windows gate passed, including settings persistence and failed-save recovery, encrypted-key handling, explicit provider routing, local-choice isolation and late replies, alongside the existing release checks. The settings/workshop screenshots were inspected. See the [AI Settings guide](docs/AI-SETTINGS.md).

### Beta 53.1 — workshop activity and reply reliability

- Both workshops show an animated activity bar and elapsed time while awaiting AI, with green success, red errors, blue busy and grey neutral/cancel messages.
- Workshop requests to OpenAI now specify strict structured output instead of relying only on a JSON instruction in a plain-text prompt. Refused, incomplete, failed and empty replies are distinguished before parsing.
- A single whole JSON code fence or BOM is accepted for compatibility; arbitrary prose, truncated replies and invalid source/metadata remain rejected. Other providers and ordinary free-text AI features retain their existing transport.
- Invalid local edits cancel unfinished work before validation, and a late reply cannot overwrite a newer request or stop its activity display. The full Windows gate passed, including deterministic HTTP outcomes, repeated requests, real activity/colour/cancellation checks and all existing editing regressions. The workshop screenshots were inspected; live-provider creative quality remains a manual check.

### Beta 53 — Wordplay Workshop

- **Review → Wordplay Workshop…** and the text context menu open a word-pile workbench. Form, style, comic flavour, device, subject/target and situation all default independently to General.
- Explicit Explore requests six source-linked association directions and two fresh examples per direction. Review the connections, edit wording, copy it, keep a favourite or explicitly apply it to a captured manuscript destination.
- The pile, settings, current results and favourite provenance save in native/protected `.czd` files and recovery, alongside the separate Story Workshop. Local work makes no AI requests; Explore sends the supplied pile and choices rather than the manuscript or other planning data.
- The full Windows release gate passed, including source-linked responses, both workshops' persistence/recovery, edited favourites, Copy, rich Apply/Undo, export ownership and stale-response guards. See the [Wordplay Workshop guide](docs/WORDPLAY-WORKSHOP.md).

### Beta 52 — Story Workshop

- **Review → Story Workshop…** opens a guided planning conversation, normally in Novel mode, with editable cast, characterisation, five-stage arcs and a twist-aware storyboard.
- The cast covers contrasting traits, body/environment/mind, triggers, moral code and voice. Plot notes, event cards, fair-play clues, open questions and continuity problems build alongside the conversation.
- Author decisions and AI proposals are marked separately. Opening and local editing make no requests; explicit Send shares planning data and recent workshop conversation rather than the manuscript body.
- Native `.czd` saves, password protection and recovery retain the plan. Explicit non-native Save As exports the body while preserving the working plan. A character can be opened in Character Voice using its personality notes.
- The full Windows release gate passed, including metadata/recovery, strict proposals, real conversation/editing, exports, planning Undo and stale-response guards. See the [Story Workshop guide](docs/STORY-WORKSHOP.md). Beta 52 is accepted.

### Beta 51 — Character Voice

- **Review → Character Voice…** and the text context menu open a preview for selected or pasted prose, with author and character searches, editable voice notes and Spoken/Written/Reflection/Addressing crew delivery.
- Patrick O'Brian's Captain Jack Aubrey and Dr Stephen Maturin are supplied alongside four voices from Austen and Conan Doyle. Local filtering handles partial names and aliases; explicit AI discovery can suggest other authors and characters.
- Rewriting uses the current Writing Mode and an optional meaning/audience hint. Review and edit before applying or copying. A captured document destination protects against stale changes, and applying is one Undo operation.
- Opening and filtering are local. AI lookup receives no passage text; a rewrite sends only the supplied passage, chosen voice and options through the configured direct provider with AI language services enabled. The full Windows release gate passed, including both-view rich replacement/Undo, selection-boundary preservation, pasted insertion, explicit private discovery and late-response guards. See the [Character Voice guide](docs/CHARACTER-VOICE.md).

### Beta 50.2 — original transparent colour icon

- Restore the original transparent Colour Picker pinwheel from the saved application icon resource; remove the opaque screenshot tile and crop.
- Retain the same toolbar target, action and placement before Fields, with a rounded hover/pressed indication instead of square button chrome.
- All Windows release checks passed, and the final toolbar screenshot was inspected. Text-colour and font-preview behaviour is unchanged.

### Beta 50.1 — preview clicks and text colour

- Clicking a Google Fonts result starts its preview and opens the Preview tab. Re-clicking and Enter/Space also activate it; automatic search selection stays passive.
- **Format → Text Colour…** and the colour-picker icon immediately before **Fields** open the existing Windows palette. Selected text changes colour without changing its other formatting; a caret choice colours future typing.
- Colour choices compose with pending font choices, preserve existing letters inside a word and use the existing native-input/Undo bridge. Cancel leaves the document unchanged.
- The full Windows gate passed, including real result clicks, cached retry/keyboard activation, colour menu/toolbar routing, both editing views, rich Undo/Redo, pending font-and-colour choices and persistence. See the [text colour guide](docs/TEXT-COLOUR.md) and [Google Fonts guide](docs/ONLINE-FONTS.md).

### Beta 50 — Google Fonts discovery and installation

- **Format → Find a Font… → Google Fonts…** browses 1,423 supported static families from a pinned official catalogue, with local search and an optional, explicitly requested AI ranking.
- Click a family to download its real preview, and review the actual source licence and notices before installation. Preview text stays local; search, AI and previews do not install fonts or edit the document.
- Explicit installation is for the current Windows user and preserves existing registrations. Save and restart CtrlZed afterwards to refresh WPF's cached installed-font list, then apply through the existing finder.
- The [Google Fonts guide](docs/ONLINE-FONTS.md) explains catalogue scope, actual faces, installation and availability. The full Windows gate passed, including a real official download/private preview, explicit UI consent, stale face requests, per-user installation, conflict protection, rollback and cleanup.

### Beta 49 — installed Font Finder

- **Format → Find a Font…** searches installed fonts locally by name or description, previews your own text and offers an explicit **Ask AI** option through the configured direct provider.
- Apply a font family and chosen standard emphasis to captured text, the typing caret or a named style in the active set. Point size, colour, underline and paragraph layout are preserved. Previews do not dirty the document.
- The document sample stays local. AI receives only the request, Writing Mode and installed-font catalogue; returned sources must be real supplied families. No fonts are downloaded or installed.
- Selection formatting is one Undo operation. Updating a named style saves its definition separately from native document Undo; restore the definition through Styles.
- The [usage guide](docs/FONT-FINDER.md) covers setup, search limits, preview controls and saved styles. Google Fonts discovery/download/install was subsequently delivered in Beta 50; generated fonts remain later work.
- Windows regressions cover native keyboard/document language mismatches, real window focus and Close, exact rich insertion, unchanged existing word formatting at an interior caret, one Undo/Redo and stale destinations in both views. Only a proven newly typed span receives a pending caret choice; document language and keyboard layout are preserved.

### Beta 48 — Finish Sentence

- **Review → Finish Sentence…** and the editor right-click menu open a modeless preview. Choose Comedic, Prophetic, Awkward, Sharp, Cynical, Neutral or a named custom inflection, alongside Subtle/Balanced/Bold strength and an optional meaning hint.
- The current Writing Mode supplies purpose and voice conventions. Three alternatives show their proposed words highlighted within the sentence; edit a completion and explicitly Insert it. A selected short phrase is replaced precisely; an empty selection inserts at the captured caret without overwriting following text.
- Automatic context supplies nearby prose, selected headings and relevant earlier excerpts. Paragraph, Section and Whole document choices are explicit. Larger contexts are processed completely in ordered chunks and combined into continuity/voice notes, cached temporarily in memory.
- Requests run only on Generate through the configured direct AI provider, with AI language services explicitly enabled. Closing, changing options, editing the source or changing mode/provider invalidates old results. Insertion preserves destination formatting and is one Undo operation.
- Custom inflections and last choices are stored in local user settings. Meaning hints and document prose are not persisted in that preferences file; these new preferences are not yet included in portable profile archives.
- Safe macros use `FINISH_SENTENCE Cynical`; trusted compiled macros use `SentenceCompletionMacro.Show(Editor, "Cynical")`. Both open the preview without generating, inserting or dirtying an unchanged document.
- The [usage guide](docs/SENTENCE-COMPLETION.md) explains context, custom inflections, AI setup and macros. Windows tests use a deterministic transport for context/schema, real-window asynchronous behaviour, stale guards, formatting, Undo and both editor views; live model quality is a manual acceptance check.
- The low-priority [Page Editing floating-picture display issue #30](https://github.com/martynwalker/CtrlZed/issues/30) remains deferred as requested.

### Beta 47 — vector signatures

- **Settings → Configure Signature** accepts outlined SVG signatures and can trace PNG/JPEG/BMP/GIF images. The review window shows original/result previews, ink threshold, light-ink mode, the Windows ink-colour palette and SVG export before saving.
- **Tools → Profile Images** accepts SVG, can trace an uploaded/stored raster signature and can export SVG. Ordinary profile-image uploads retain their original raster data unless tracing is selected.
- Existing safe `INSERT_PROFILE_IMAGE {signature} 40 IN_FRONT` and compiled `ProfileImageMacro.Insert` calls retain their interface, 40 mm sizing and inline/front/behind placement.
- Native `.czd` documents and recovery records embed the SVG master and exact dimensions independently of the profile original. Portable profiles carry canonical SVG source bytes. Older bitmap-only documents and `LoadBitmap` macros remain compatible.
- Inline and floating signatures use vector drawing sources in editing and printing. Native/RTF serialization and pagination snapshots use prepared bitmap fallbacks without altering the live vector master. Clipboard, current DOCX and RTF interchange retain the bitmap representation.
- SVG import supports outlined paths, curves, basic shapes, groups/transforms, solid fills/strokes, opacity and viewBox alignment. Text, paint servers/effects, linked content, CSS and root transforms require conversion to supported paths before import.
- Windows regressions check traced holes and colour, SVG rendering/fill rules, live preview readiness, insertion and Cut Undo/Redo, copy/paste pixels, macros, native/profile/recovery round trips, exact sizing and true vector print sources.

### Beta 46.2 — Return after page navigation

- Temporary pagination now reflows automatic page boundaries rather than retaining moved cached boundaries as extra sheets after Return.
- Return at the start of a paragraph with a direct/manual page break retains one leading boundary instead of copying it into blank pages. Named styles with an intentional page-break-before rule retain that rule.
- A [Windows reproduction on Beta 46.1](https://github.com/martynwalker/CtrlZed/actions/runs/45008775733) confirmed an extra temporary page for natural boundaries and five additional real pages from copied manual breaks.
- DOCX pictures decode completely from detached, seekable data before the archive stream closes. This corrects the background inflater/disposal race captured during the Windows release checks; imported-image readiness and pixels are verified after archive closure. [Six repeated document checks](https://github.com/martynwalker/CtrlZed/actions/runs/45010079180) passed without the race.
- Windows regressions physically select a page thumbnail, press Return five times, compare pending/settled/thumbnail/print page counts, re-navigate and Undo. WPF paragraph commands, safe macros and intentional style-owned breaks are also checked.

### Beta 46.1 — scrolling and page thumbnails

- Manual wheel and scrollbar browsing stays where the user chooses; pagination and native layout requests no longer return the view to the caret. Typing and keyboard movement still reveal the insertion point.
- Page thumbnail navigation remains available while the next map updates. Live anchors follow edits, and internal list refreshes preserve selection without initiating navigation.
- Applying a page map no longer invalidates that same map through changes to the displayed page height.
- Page thumbnails refresh after text and picture changes and include floating pictures behind/in front of text, headers and footers.
- Windows regressions exercise actual wheel input, retained browse offsets, typing after browsing, text/picture thumbnail pixels, pending-map clicks and repeat clicks on the selected thumbnail.

### Beta 46 — first stage of page-by-page editing

- Paged Editing displays distinct paper pages, margins and page gaps. Click a page to edit it; typing, selection and Undo use one canonical document and the existing RichTextBox macro target.
- The live page view follows cached print pagination while provisional boundaries keep the caret visible during sustained typing. Heading/page navigation and keyboard movement use the projected page coordinates.
- Pagination snapshots preserve paragraph spacing, exact line height, keep/page-break settings and canonical text offsets through the RTF copy.
- Floating pictures render across the full body of their anchor page, including blank space below short text. An optional native-file page offset retains placement when a picture is dragged to another page.
- Windows regressions exercise actual page clicks, cross-page keyboard selection, Delete/Undo/Redo, caret visibility, macro insertion, document/view-switch fidelity, picture reflow, saveable page offsets and a tall portrait pixel comparison against print preview. The 600-paragraph menu gate runs in Paged mode.

This is the first stage. Field-code display and non-printing inline comments can differ from their printed representation; complex table/oversized-object layout and complete Word publishing fidelity remain later work. Continuous Editing remains available.

### Beta 45.1 — formatted browser paste

- Normal **Ctrl+V**, **Edit → Paste** and context-menu Paste now convert HTML clipboard content when WPF would otherwise select plain text. This covers the browser/ChatGPT case reported on 21 November 2026.
- The converter retains supported fonts, size, colour, emphasis, links, headings and paragraph/line-break structure. CF_HTML byte offsets retain only the copied selection and its inherited inline formatting, including accented characters and emoji.
- Native RTF and CtrlZed/WPF rich clipboard formats keep their existing paste path. **Ctrl+Shift+V** continues to paste unformatted text using the destination format.
- Tests exercise the physical shortcuts with RTF, real CtrlZed copy/paste and browser HTML, including selection replacement, Undo/Redo and an unchanged global clipboard.

### Beta 45 — custom styles and everyday editing

- The Styles list supports additional named styles in each set, with New Style, Rename Style and Delete Style controls. The six built-in style names remain protected for compatibility.
- Paragraph controls include spacing before/after, left/right and first-line or hanging indentation, automatic or explicit line height, keep-with-next, keep-together, page-break-before and heading outline level.
- Custom styles have stable identities. Renamed styles retain aliases for existing named macros; copied sets resolve shared identities using the active set's current names.
- Native `.czd` documents carry their style definitions, paragraph identities and paragraph layout. The supported custom paragraph styles and layout properties also round-trip through DOCX.
- Return, safe-macro `NEW_PARAGRAPH` and compiled macros using `EditingCommands.EnterParagraphBreak` share following-style handling at a paragraph's end. A soft break or a split within existing text retains the current style.
- First save suggests the first non-empty recognised heading, otherwise the first sentence, as an editable Windows-safe filename. Empty documents use a fallback; later saves retain the existing filename.
- **Edit → Paste Unformatted Text**, also **Ctrl+Shift+V**, inserts clipboard text and line breaks using the destination typing format. Source fonts, emphasis, colours, images and link behaviour are not imported; ordinary Ctrl+V remains the rich paste command.
- Ctrl+Shift+V is reserved before macro-shortcut dispatch. A macro previously assigned that key remains stored and can be assigned another available shortcut.
- The accepted Beta 44.5 standard Windows colour palette and menu-responsiveness changes are retained.

### Beta 35 — safe paged editing foundation

- **Paged Editing** and **Continuous Editing** views, with the selected view retained locally and in portable profiles.
- A cached, non-destructive page map calculated from an idle document snapshot on a separate STA worker.
- Current page and total page count, with stale calculations cancelled when editing resumes.

### Beta 36 — print preview

Beta 36 introduced a CtrlZed preview after the Windows printer settings dialogue. That workflow passed on 11 November 2026. Beta 61.1 brings the settings and preview together in [one print window](docs/EDITING.md#preview-and-print).

### Beta 37 — page navigation

- The current-page indicator in Paged Editing is clickable.
- Enter a page number to move the caret to the first mapped text position and bring it into view.
- Navigation uses the cached page map and does not edit or rebuild the document.
- The Windows build, self-contained publish, responsive launch and existing functional self-test passed. The [Beta 37 prerelease](https://github.com/martynwalker/CtrlZed/releases/tag/v0.37.0-beta.37) is available for user review.

### Beta 39 — named profile images for macros

- **Tools → Profile Images** stores named PNG, JPEG, BMP or GIF images in the current Windows user's CtrlZed profile.
- Upload an image, name it (for example `signature`), replace it later, or remove it.
- Safe macros can use `INSERT_PROFILE_IMAGE {signature} 40 IN_FRONT`; widths are in millimetres and placement can be `INLINE`, `BEHIND` or `IN_FRONT`.
- Trusted compiled VB.NET/C# macros can call `ProfileImageMacro.Insert(Editor, "signature", 40, PicturePlacementMode.InFrontOfText)`.
- Portable `.czprofile` export/import includes the named image collection.

### Beta 38 — floating image placement

- Right-click a picture to choose **Inline**, **Behind Text** or **In Front of Text**.
- Floating pictures can be dragged; drag the lower-right handle to resize while keeping the aspect ratio.
- Macro signatures inserted through a zero-size Canvas are recognised and can be moved, resized or converted to Inline.
- Native `.czd` files retain the placement; page preview and printing respect the selected layer.
- Ordinary picture insertion remains Inline by default.

## Feature set

The current feature set includes:
### DOCX interchange

DOCX support uses the MIT-licensed Open XML SDK 3.5.1. It remains deliberately conservative.

The implemented interchange path covers:

- paragraphs and text; font family, size and colour; bold, italic and underline
- built-in and custom named paragraph styles, stable custom style identities and following-style definitions
- paragraph alignment, spacing, left/right and first-line or hanging indentation, automatic or explicit line height, outline level and paragraph/page-break controls
- tables and supported inline images, including paragraph alignment
- retention of unrelated imported style definitions when saving a document

Custom style and paragraph-layout round trips are checked by the Beta 45 regression suite, including a styled paragraph inside a table. This is support for the implemented subset, not a claim of complete Word fidelity.

Not yet claimed as preserved in DOCX:

- CtrlZed custom fields or header/footer field templates
- every advanced Word style/theme feature
- tracked changes or Word comments
- footnotes/endnotes
- complex lists/numbering definitions
- floating objects and Word-specific publishing layout

Use `.czd` as the canonical working format and DOCX as an interchange format.

### Functional release gate

A release must pass:

1. generation and validation of the pinned static Google Fonts catalogue, compilation on GitHub-hosted Windows and self-contained Windows publication
2. executable launch with a responsive main window
3. `--self-test`, including RTF/DOCX round trips, tables, inline images, Open XML schema validation, language-intelligence checks and filename-suggestion cases
4. `--following-style-test`, exercising actual keyboard input after headings, captions and quotes, repeated Return, soft breaks and Undo/Redo
5. `--menu-performance-test`, exercising repeated menu opening on a 600-paragraph document, preserving commands and resuming deferred maintenance after edits
6. `--style45-test`, covering legacy style data, custom style identities and aliases, paragraph controls, shared Return/macro behaviour and native/DOCX persistence
7. `--plain-text-paste-test`, covering physical Ctrl+V/Ctrl+Shift+V with RTF, CtrlZed/WPF and browser HTML; retained or removed source formatting; selected UTF-8 fragments and inherited styles; paragraphs/soft breaks; Undo/Redo; unchanged clipboard; and empty/image-only/read-only cases
8. `--paged-editing-test`, covering distinct paper geometry, canonical document/Undo preservation, physical page clicks, cross-page keyboard input and caret visibility, macro insertion, image page offsets and pixel-checked picture/print agreement
9. `--sentence-completion-test`, covering response/context contracts, complete-source summaries, preferences, real asynchronous previews, precise rich insertion/Undo, stale mode/source results and macro preview access with a deterministic provider
10. `--vector-signature-test`, covering tracing and SVG fidelity, live preview/threshold interaction, atomic Undo/Redo, named-image macros, native/profile/recovery persistence, compatibility fallbacks and vector print sources
11. `--font-finder-test`, covering installed/local search, strict response contracts, privacy, real asynchronous previews, stale guards, rich font application/Undo and style persistence with a deterministic provider
12. `--online-font-test`, covering pinned catalogue/licences, real font downloads and private previews, explicit UI consent, stale results, per-user installation, collisions, rollback and cleanup
13. `--text-colour-test`, covering Format/toolbar routing, cancellation, foreground-only formatting/Undo, caret typing, pending-font composition and native/protected/DOCX persistence
14. packaging and prerelease publication

The filename automation checks the naming rules. The native Save dialogue's suggested name, editing and cancellation are manual acceptance checks. Automated verification is recorded separately from user acceptance.

## Macros

Profile images are managed under **Tools → Profile Images**. For the reusable signature example, save the image under the name `signature`, then use this safe macro command:

```text
INSERT_PROFILE_IMAGE {signature} 40 IN_FRONT
```

This inserts the stored picture at the caret, at 40 mm wide with its aspect ratio retained, in front of text. Use `BEHIND` or `INLINE` for the other placement modes. Profile images travel with `.czprofile` exports.

Executable `.czm` macros use CtrlZed's approved command language. Extended mode can additionally allow interactive prompts and locally generated document images such as QR codes.

A `.czm` macro may declare:

```text
# SHORTCUT: Ctrl+Alt+M
MENU_NAME="Snowflake..."
MENU_PATH="Writing/Plotting Methods"
MENU_PATH_POSITIONS="7/2"
MENU_POSITION=1
```

Omit `MENU_PATH` to place the macro in the document's right-click **Macros** submenu. Paths can also target existing CtrlZed menus such as `Insert` or `Tools`. `MENU_OPTION` remains supported as a legacy alias for `MENU_POSITION`.

VB.NET and C# macro source can also be stored in the Macro Library. CtrlZed recognises language-native friendly-name constants for display:

```vbnet
Public Const MENU_NAME As String = "Clipboard to Two Columns"
Public Const MENU_POSITION As Integer = 1
```

```csharp
public const string MENU_NAME = "Clipboard to Two Columns";
public const int MENU_POSITION = 1;
```

VB.NET and C# macros can be compiled and run in memory when **Allow compiled VB/C# macros (full trust)** is enabled in Macro Manager. They use a public static/shared `Run(RichTextBox)` entry point. Because compiled macros run with the same Windows permissions as CtrlZed, only run source you trust.

## AI workflows

The AI Manager can return generated material directly into CtrlZed when a direct provider connection is configured.

Document workflow:

- send the instruction plus selected text / document context to the chosen provider
- preview the returned material
- Insert at Cursor or Replace Selection
- recognised CTRLZED_CHART blocks are rendered as document charts

Macro workflow:

- Ask AI from the Macro Manager
- generated `.czm` source returns directly into the macro editing field for review
- nothing is saved or run automatically
- in extended mode, AI is explicitly informed that implemented commands such as `PROMPT` and `INSERT_QR` are available

Safe macros also support:

- `AI_REWRITE instruction` — sends the current selection to the configured default AI and replaces it
- `AI_INSERT instruction` — asks the configured AI for new material and inserts the result

Direct API credentials are encrypted with Windows DPAPI for the current Windows user and never stored inside `.czd` files. ChatGPT/OpenAI, Claude and Gemini support direct mode. Copilot Chat remains a browser handoff because Microsoft does not expose a general consumer Copilot Chat API.

Browser/free and signed-in handoff remain available for all four providers, with Paste Browser Result available as a manual return route.

## Development principles

- lightweight
- predictable menus and keystrokes
- local-first
- open source
- no commercial document-engine dependency
- AI-authored implementation, open to inspection
- stable behaviour preferred over fashionable rearrangement
- suggestions must remain subordinate to the writer's judgement

## Licence

MIT. See [LICENSE](LICENSE) and [third-party notices](docs/THIRD-PARTY-NOTICES.md).

## Beta 27 highlights

Beta 26.1 adds **Ask AI to Modify…** for the selected macro. CtrlZed sends the current source and language to the existing AI Macro Assistant and loads the proposed revision into the editor for review; saving remains explicit.

Beta 27 adds Ask AI to Modify for selected macros, keyboard-profile shortcut help, non-printing comments, reusable image signatures, named style sets and style-set portability in `.czprofile` archives. Signature tracing and SVG-native masters were subsequently delivered in Beta 47.

## Beta 28 highlights

Beta 28 adds a dropdown style selector and RGB/hex colour picker in Styles, whole-document reformatting via Format > Reformat Document (F9 in the Microsoft Word profile), remembered keyboard profiles with profile-aware menu shortcut labels, and user-assignable macro shortcuts with reserved-key and duplicate-assignment checks across Safe, VB.NET and C# macros.

## Beta 29 highlights

Beta 29 carries the selected keyboard profile and active style set in portable `.czprofile` export/import, restoring both immediately when a profile is imported. It builds directly on the corrected Beta 28 baseline.

## Beta 30 highlights

Beta 30 adds Roslyn-backed completion for C# and VB.NET macros, copyable compile-only diagnostics, and a reusable status/message area in the AI Assistant, including explicit confirmation when a result is copied.

## Beta 31 highlights

Beta 31 establishes CtrlZed's language-intelligence foundation:

- restores VB.NET syntax colourisation in Macro Manager;
- adds a top-level Review menu;
- uses British English (`en-GB`) for spelling by default;
- provides red spelling marks, right-click correction choices, Ignore All and Add to Personal Dictionary;
- adds a persistent British-English personal dictionary and manager;
- adds Next Spelling Error on F7 in the Microsoft Word keyboard profile while preserving WordPerfect's F7 behaviour;
- adds selectable writing modes for letters, email, business, technical, academic, legal, journalism, speeches, fiction, novels, novellas, short stories, screenplays, poetry and custom use;
- adds an optional, conservative sentence-completion spelling correction, off by default and immediately undoable;
- optionally uses a configured direct AI provider to disambiguate a completed sentence, but only with explicit permission, only when local confidence is insufficient, and only by choosing from the local spelling candidates;
- exports/imports language settings and personal dictionary words with `.czprofile`.

## Beta 32 highlights

Beta 32 adds the first grammar and style review system:

- thin blue suggestion marks, independent of red spelling marks;
- local rules for clear grammar, punctuation, British usage, repetition, sentence length and selected formal-writing preferences;
- writing-mode-aware tolerance so fiction, dialogue and poetry are not normalised into office prose;
- right-click explanations and replacement choices;
- Review Document with a modeless review pane;
- Apply, Ignore and Ignore Rule controls;
- optional paragraph-scoped AI review, run only on explicit request;
- no automatic grammar or style rewriting;
- Help text explaining why an unintelligible word remains red-underlined rather than being guessed;
- corrected single ampersands in dynamically generated menu captions.

At the Beta 32 milestone, contextual thesaurus and poetry rhyme assistance were queued for the next language-intelligence release; they were subsequently delivered in Beta 33. Later language-intelligence improvements remain tracked in [issue #17](https://github.com/martynwalker/CtrlZed/issues/17).

## Building the online font catalogue

Before building a fresh source checkout, run `python scripts/build-online-font-catalog.py --output OnlineFontCatalogue.json`. Python 3 and Git are required for this source preparation step; the distributed Windows application needs neither. The script uses a sparse, blob-filtered checkout of the pinned official repository and downloads metadata/licences, not the full font collection. The Windows workflow also prepares an independently verified test font in its temporary fixture directory; that fixture is not distributed in the portable ZIP.

## CtrlZed Web

[First integration plan](docs/CTRLZED-WEB.md) for an embeddable editor, starting with TDF Ideas notes and comments.
