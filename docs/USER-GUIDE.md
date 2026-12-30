# CtrlZed User Guide

This manual covers the features available in **Beta 73**, including the editing and writing tools introduced in earlier releases. Check **Help → About CtrlZed** for your installed version. The [release record](NEXT-RELEASE.md) distinguishes released work, automated checks and user acceptance; the [Coming Soon page](COMING-SOON.md) covers remaining work.

**Help → User Guide…** opens this page in your default browser. **Language Assistance…**, **Coming Soon…** and **Word Choice & Poetry…** open their own chapters. These pages need an internet connection. **Keyboard Shortcuts…** remains inside CtrlZed and reflects the selected keyboard profile. Use the GitHub document outline to jump between headings and your browser's Find command to find words within a page. Follow a chapter link below for detailed procedures.

## Start here

1. Download the Windows ZIP from [CtrlZed releases](https://github.com/martynwalker/CtrlZed/releases), extract it to a folder and run `CtrlZed.exe` from that folder. Keep the accompanying files together.
2. Choose **File → New**, or **File → Open…** for an existing document. **Import…** inserts another file into the current document; it is a different operation from Open.
3. Type normally, then use the toolbar or **Format** menu for paragraph styles, fonts, colour and alignment. A heading's **Following style** controls the paragraph created when Return is pressed at its end.
4. Save as **CtrlZed Document (`.czd`)** to keep the document's native features, pictures and workshop notes. The first save suggests a filename from a heading or first sentence; you can change it.
5. Use **View** to choose Paged Editing or Continuous Editing and to navigate by pages or headings. Use **File → Print…** to review the pages before sending them to a printer.
6. For optional AI tools, configure **Tools → AI Settings…**, then enable the relevant assistance under **File → Settings → Language & Writing Mode…**. Ordinary editing does not require an AI account.

## Documents, editing and page layout

The [Editing guide](EDITING.md) explains these tasks in detail.

| Task | Where to begin |
| --- | --- |
| Create, open or insert another document | File → New, Open or Import |
| Save, choose another filename or export a body copy | File → Save or Save As |
| Set title, author, subject and version | File → Document Properties |
| Protect a native document with a password | File → Password Protection |
| Recover work after an interrupted session | Recovery offered when CtrlZed next starts |
| Cut, copy, rich paste, plain-text paste and Undo/Redo | Edit menu; Ctrl+V retains supported source formatting, Ctrl+Shift+V uses destination formatting |
| Find and replace text | Edit → Find / Replace |
| Apply character emphasis, alignment, lists or text colour | Toolbar and Format menu |
| Define styles, paragraph settings and style sets | Format → Styles → Edit Styles |
| Reformat with a chosen style set | Format → Styles → Reformat Document |
| [Size and position tables, edit rows and columns, and align decimals](EDITING.md#tables) | Insert → Table, then the Table menu |
| [Calculate totals, averages, minima and maxima](EDITING.md#column-calculations) | Table → Column Calculation or Update Calculations |
| [Reply to comments, review edits or undo a decision](REVIEW.md) | Insert → Comment, Review → Track Changes and Review → Comments and Changes |
| Insert, resize and layer a picture | Insert → Picture, then the picture's right-click menu |
| Set up or insert a reusable signature | File → Settings → General; Insert → Signature |
| Change paper size, orientation, margins and headers/footers | File → Page Setup; Insert → Header and Footer |
| [Move a passage with tracking on](REVIEW.md#moving-a-passage) | Review → Move Selection, then Review → Place Here |
| [Fit the page to a narrow window](EDITING.md#fit-view-to-margins) | View → Fit View to Margins |
| Manage macros on a new installation | Actions → Manage Macros |
| Switch editing views, change zoom, navigate and preview | View menu |
| [Check page size, zoom and jump to a page](EDITING.md#preview-and-print) | View → Page Preview |
| [Preview while choosing a printer, paper, orientation, copies and pages](EDITING.md#preview-and-print) | File → Print |
| [Display the current page and page count in text](MACROS-AND-FIELDS.md#show-field-codes-or-values) | Type `{page}` and `{pages}`, then choose Values |
| Move a portable profile between installations | File → Settings → General → Export Profile / Import Profile |
| Choose familiar keyboard commands | Keyboard menu; Help → Keyboard Shortcuts |

Native `.czd` is the working format. DOCX and RTF are interchange formats with a supported subset of formatting; plain text contains no rich formatting. PDF import extracts text rather than recreating a scanned or typeset page. Planning and wordplay notes belong to the native file, rather than its printed manuscript. The Editing guide explains format choices, body-only exports, recovery and current layout limits.

## Fonts and text colour

| Guide | What it explains |
| --- | --- |
| [Installed Font Finder](FONT-FINDER.md) | Search installed families by name or description, preview your own text, optionally ask AI to rank real installed choices, and apply a family to text, future typing or a named style |
| [Google Fonts](ONLINE-FONTS.md) | Search the supplied static-family catalogue, click a result for a real downloaded preview, read its licence and explicitly install it for the current Windows user |
| [Text colour](TEXT-COLOUR.md) | Use Format → Text Colour or the colour-picker toolbar icon, colour a selection or future typing, and cancel without changing the document |

Font preview and installation are separate actions. Previewing does not install a font or reformat the manuscript. Restart CtrlZed after an installation to refresh its installed-font list, then apply the font through the normal controls. Broader catalogues, variable fonts and generated fonts are [remaining work](COMING-SOON.md), rather than part of the current font finder.

## Fields, reusable content and macros

Use the [Fields and Macros guide](MACROS-AND-FIELDS.md) for profile-wide fields, document properties, system field templates, the Fields display toggle, named profile images, safe macros, compiled VB.NET/C# macros, library management, Actions menus, custom keyboard combinations and named secrets.

Fields provide reusable values without repeatedly typing an address or other common text. Profile images provide a named reusable picture such as a signature. Macros can insert these, perform supported editing operations or open a writing preview. A safe macro and a trusted compiled macro have different capabilities; choose the form appropriate to the task and use the guide's working examples.

The macro authoring assistant helps create or revise code. Review the result in the Macro Manager before saving and running it. Provider keys used for direct writing tools and named secrets used by compiled macros are separate; neither belongs in the manuscript.

## Language and writing tools

Start with [Language Assistance](LANGUAGE-ASSISTANCE.md) for language selection, personal dictionaries, writing modes, red spelling marks, contextual spelling, blue grammar/style suggestions, document review and explicit AI suggestions. [Word Choice & Poetry](WORD-CHOICE-POETRY.md) explains the contextual thesaurus, stanza analysis, green rhyme marks and how these differ from the newer creative tools.

| Tool and guide | Use it when you want to… |
| --- | --- |
| [Check Consistency](LANGUAGE-ASSISTANCE.md#check-consistency) | Compare names, spelling, capitals, hyphenation, measurements, dates, abbreviations and repetition across the manuscript |
| [Document Dictionary](LANGUAGE-ASSISTANCE.md#document-dictionary) | Keep names, terms, preferred forms and exceptions with this document |
| [Finish Sentence](SENTENCE-COMPLETION.md) | Complete a sentence at the caret, or replace a short selected phrase, with a chosen inflection, strength and amount of document context |
| [Character Voice](CHARACTER-VOICE.md) | Preview selected or pasted prose in [the author’s own voice](CHARACTER-VOICE.md#the-authors-own-voice), a fictional character’s voice or the voice of a Story Workshop character |
| [Sentiment Rephraser](LANGUAGE-ASSISTANCE.md#sentiment-rephraser) | Rephrase selected or pasted text in the active Writing Mode and adjust the tone before applying |
| [Story Workshop](STORY-WORKSHOP.md) | Develop cast, traits, contrasting behaviour, character arcs, plot logic, events, clues and continuity questions through a guided planning conversation |
| [Wordplay Workshop](WORDPLAY-WORKSHOP.md) | Explore associations between a supplied pile of words and fragments, with independent form/style/comic choices, editable examples and favourites |
| [AI Settings](AI-SETTINGS.md) | Configure direct provider models and keys, save an application default, and understand local provider choices in the two workshops |

Grammar, thesaurus, rhyme, sentence and voice tools let you review proposed text before applying it. High-confidence spelling autocorrection is separately optional. Finish Sentence and Character Voice retain a captured manuscript destination; if the source changes, capture or generate again rather than forcing a stale result into the document. Story and Wordplay store separate planning/idea records inside `.czd`; they do not insert those records into manuscript text or printing. Save the document to keep that work.

The workshops show an animated activity bar and elapsed time during a request. Blue means working, green means success, red means an error and grey means a neutral instruction or cancellation. Changing provider or relevant inputs cancels obsolete work. A local workshop provider choice leaves the saved application default unchanged; a newly opened workshop starts with that default again.

## General AI writing and research

**Tools → AI Manager…** opens the separate **AI Writing & Research Assistant**. It can draft material, transform selected text or prepare research content without going through a macro.

1. Select the passage to transform, if any, and place the caret where new material should go. Open AI Manager.
2. Select the provider and replace the example instruction with what you want written. The provider choice in this window is temporary unless you explicitly choose **Make Default**.
3. For a configured direct provider, choose **Generate Direct**. The **Use live web/search when available** option requests supported search tools; actual availability depends on the provider and model. Copilot uses the browser route.
4. Alternatively, choose **Open Free / Private** or **Open Signed-in**. CtrlZed copies the prepared prompt to the clipboard and opens the provider's website. Paste and send it there yourself; copy the resulting answer, return to CtrlZed and choose **Paste Browser Result**. The private route requests an Edge InPrivate window when available; check the browser window's actual mode.
5. Review or edit the result. **Copy Result** leaves the manuscript alone. **Insert at Cursor** inserts new material; **Replace Selection** replaces the selected passage. These actions close the assistant.

This general assistant can include both the selected text and up to 30,000 characters of whole-document context in its prepared prompt. That is broader context than the Wordplay Workshop's supplied pile or an ordinary contextual spelling decision. Consider the material before requesting a result or copying its prepared prompt to a website. The specialist guides describe what each of their tools sends.

Ordinary returned wording is inserted as text, not as a general Markdown document. A recognised CtrlZed comparison-chart block can become a chart picture. Check factual claims, dates and any comparison figures before using them.

## Common questions

**A new paragraph is still a heading.** Check that heading's Following style in Edit Styles. The transition applies at the end of a paragraph; a soft line break or a split inside existing text retains the style.

**Pasted text lost its formatting.** Ctrl+Shift+V deliberately pastes plain text. Use ordinary Ctrl+V for supported rich clipboard content. The source application must supply that rich content; a plain-text-only clipboard has no source formatting to retain.

**An AI tool is unavailable.** Check its Language settings where applicable, the provider selected in that window, and its direct model/key settings. A configured key means a key is stored, rather than a successful live connection test. An API error may identify an unavailable model, account limitation or provider failure. Existing saved workshop notes remain available when AI is offline.

**A font is installed but missing from CtrlZed.** Save your work and restart CtrlZed, then use the installed Font Finder. A downloaded private preview alone is not an installation.

**The page view differs from an imported Word document.** Review the file in CtrlZed's own Page Preview before printing. DOCX interchange and Paged Editing have stated limits; the [Editing guide](EDITING.md) and [Coming Soon page](COMING-SOON.md) distinguish supported behaviour from remaining work.

**The online help will not open.** Check the internet connection and Windows default browser. CtrlZed reports the destination URL in its status bar if it cannot launch the browser. Local keyboard help and ordinary editing remain available offline.

## Keeping the help current

The GitHub pages are the maintained manual. Corrections to a page can be published without replacing the application; a new or changed menu command still needs an application release. Links to a particular release's source provide a historical snapshot, while these Help menu links use the current manual. The [Coming Soon page](COMING-SOON.md) records outstanding work; the [release record](NEXT-RELEASE.md) preserves delivery and acceptance history.

[Export lettering, import SVG labels and repeat complex headings](EDITING.md#beta-64)

## Beta 65

Place the caret in your preferred typeface, then choose **Tools → Decorative Alphabet**. Choose roundels, enamel plates or shields. Preview capitals, lower-case letters, digits or capitals with digits. Save the sheet as SVG. In a vector editor, ungroup the sheet as needed to arrange the individual character groups. These are outlined graphics. The command does not install a font.

**File → Export Selection as SVG** now accepts multiple lines in a single style, up to 2,048 characters without tabs. Explicit breaks carry through with standard line spacing. Page layout, soft wrapping and paragraph alignment are omitted.

SVG signature import accepts local linear and radial gradients for fills and strokes. Define each gradient in a top-level defs element with a unique ID and objectBoundingBox coordinates. Use explicit stop-color and optional stop-opacity attributes on up to 64 stops. External references and external style sheets are unsupported.

## Beta 66

[Find comments and mentions](REVIEW.md#local-mentions) or [check repeating table headings](EDITING.md#beta-64).

SVG signature import accepts base64 PNG and JPEG data in image elements, centred or stretched. Up to 16 images may share eight million pixels within the existing SVG size limit. Each dimension is limited to 4,096 pixels. Linked files and remote images remain unsupported.

[Format comments and replies or print a filtered review report](REVIEW.md#formatted-comments-and-reports)

## Beta 68

Under **Tools → Decorative Alphabet**, try Woodland owls, Tuxedo cats or Red foxes. Enter a custom sequence of up to 36 letters and digits to override the preset sheet. Spaces and punctuation are omitted. Repeated letters are separate groups. Clear the field to restore the preset. The SVG badges use the selected typeface and are not installable fonts.

SVG import supports separately positioned tspan lines with an x position on the parent or line, and y or dy on each line. Use an explicit font-size. Mixed free text and nested spans remain unsupported. Gradients support gradientTransform, pad, repeat and reflect. Beta 69 supports both numeric and percentage coordinates for userSpaceOnUse, including defaults for omitted coordinates. Gradient stops can use inline stop-color and stop-opacity declarations.

[Format selected comment text with strikethrough, subscript or superscript](REVIEW.md#formatted-comments-and-reports). These styles also appear in printable review reports.

## Beta 68.1

Select manuscript text and choose **Format → Strikeout** or the crossed-out S beside Underline. Repeat to remove. The comment editor has its own Strikeout button.

For a children's chapter opener, put the caret on a blank centred line. Choose **Tools → Decorative Alphabet**, select Woodland owls and enter OWLS. Choose **Insert into document**. The four badges form one inline picture. Resize it as a unit. On the next line type “The midnight meeting”. Save as CZD to retain the vector master.

Tick **Black and white** for a single black shape per badge with transparent cut-outs. Save SVG to take these paths to a slicer. Check the size and separate islands in the slicer's preview before printing. A backing plate can hold detached details together.

[Add web links to comments and collect sources from review results](REVIEW.md#web-links)

[Attach, find and save pictures in comments and replies](REVIEW.md#review-pictures)

[Arrange multiple review pictures](REVIEW.md#review-pictures) and [create labelled links](REVIEW.md#web-links).

[Colour, highlight and resize comment text](REVIEW.md#review-colours)

[Inspect Word revisions and save a reviewed copy](REVIEW.md#word-revision-copies)
