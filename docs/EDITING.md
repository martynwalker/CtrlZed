# Editing and documents — Beta 65

[User guide](USER-GUIDE.md) · [Macros, fields and profile images](MACROS-AND-FIELDS.md) · [Language assistance](LANGUAGE-ASSISTANCE.md)

This chapter covers the document editor and the settings used to prepare, save and print work. The specialist writing tools have their own guides, linked from the [user guide](USER-GUIDE.md).

## Start CtrlZed

Download the Windows ZIP from the [GitHub releases](https://github.com/martynwalker/CtrlZed/releases), extract the complete ZIP into a folder, then run `CtrlZed.exe` from that folder. Keep the accompanying files together. The portable Windows build includes its .NET runtime; Python, Git and the source-build tools are not needed to use it.

Choose **File → New** for a blank document. Click in the page and begin typing. The small toolbar provides character formatting, paragraph alignment, lists, text colour, field display, the active style set, paragraph style, font family and point size. The status bar shows document counts, zoom and, in Paged Editing, page information.

The application has one current document. New or Open asks what to do with unsaved changes. Save work before changing documents when you want to keep it.

## Choose the right file format

Use **`.czd`** as the working master when you use CtrlZed-specific features. It retains the manuscript and document settings, including native styles, fields, embedded macros, comments, picture placement/vector masters, and Story/Wordplay Workshop data.

| Format | Use in CtrlZed |
| --- | --- |
| `.czd` | Native working document; also supports password protection and workshop metadata. |
| `.docx` | Open, import or save supported Word content, styles, pictures, tables and layout. Check complex documents after conversion. |
| `.rtf` | Open, import or save rich manuscript text and supported objects. It does not carry the full CtrlZed native record. |
| `.txt` | Open, import or save plain text; formatting and pictures are omitted. |
| `.md`, `.markdown` | Import simple Markdown headings, lists and text. This is a basic conversion, not a complete Markdown renderer. |
| `.html`, `.htm` | Import text with basic paragraph/line separation. File import strips HTML formatting and embedded media. This differs from formatted browser clipboard paste. |
| `.pdf` | Import extractable text, with a page break between source pages. It does not reproduce the original page artwork or perform OCR on scans. |

**File → Open…** replaces the current document after the normal save prompt. Its main choices are CZD, DOCX, RTF and text. **File → Import…** inserts supported file content at the current selection or caret in the document you are editing. Select text first if you intend the import to replace that selection.

DOCX supports [threaded comments, character changes and text moves](REVIEW.md). Picture revisions and advanced publishing layouts remain [later work](COMING-SOON.md). For an important interchange document, keep the CZD master, export a separate copy and inspect that copy in its intended reader.

### Save and Save As

Choose **File → Save** to save the current file. On the first save, CtrlZed suggests the first non-empty recognised heading as the filename, or otherwise the first sentence. The suggestion is shortened and cleaned for Windows filenames; you can edit it. Empty documents receive a fallback name. Subsequent saves retain the existing filename.

Use **File → Save As…** to choose another filename or supported output format. In the Microsoft Word keyboard profile, the usual shortcuts are **Ctrl+S** and **Ctrl+Shift+S**. Other profiles show their own assignments in the menus and **Help → Keyboard Shortcuts…**.

Story and Wordplay Workshop records require CZD. With workshop data present, ordinary Save uses the native format. An explicit non-native Save As is a manuscript-body export: CtrlZed explains what will be omitted and keeps the working document and its plan available. Save the native master to retain those notes.

### Recent files and document properties

**File → Recent Files** lists recent saved/opened documents. **Clear Recent Files** clears that list, not the documents on disk.

Use **File → Document Properties…** to set Title, Author, Subject, Keywords and Version, then choose **Apply**. These values are distinct from the filename. Title and Version have built-in field codes for text, headers and footers; standard descriptive properties also map to supported DOCX properties.

### Recovery after an interruption

CtrlZed checks for unsaved work periodically, normally at roughly 30-second intervals when it can do so without interrupting menu interaction. After an interruption, the next launch may offer to recover the previous session. Choose **Yes** to recover it, inspect the result, then Save it. Recovery is a working snapshot, not a substitute for saving or keeping backups.

Protected recovery requires the document password. Cancelling the password prompt does not provide access to the protected text.

## Edit text

Select text by dragging or by using the keyboard. **Edit → Cut**, **Copy**, **Paste**, **Undo** and **Redo** provide the normal editing operations. For the Microsoft Word profile, the common shortcuts are Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+Z and Ctrl+Y. The active keyboard profile determines the other displayed assignments.

**Return** starts a new paragraph. **Shift+Return** makes a line break within the paragraph. This distinction matters for paragraph spacing, following styles, lists and poetry stanzas.

### Rich paste and unformatted paste

Use **Ctrl+V** or **Edit → Paste** to retain supported source formatting. CtrlZed accepts its native/rich clipboard content and supported HTML from browsers or ChatGPT, including fonts, emphasis, colours, links, headings and paragraph/line-break structure. It does not reproduce every webpage layout feature.

Use **Ctrl+Shift+V** or **Edit → Paste Unformatted Text** to discard source rich formatting, images and link behaviour. The pasted text adopts the destination typing format. Line breaks and visible text are retained. This shortcut is reserved in all three keyboard profiles.

### Find and replace

1. Choose **Edit → Find / Replace…**.
2. Enter the text to find and, if needed, its replacement. Select **Match case** when capitals must match.
3. Choose **Find Next** to select a match. Searching wraps through the document.
4. **Replace** changes a matching current selection and finds the next occurrence. **Replace All** replaces matching text throughout the document and reports the count.

Search is literal text search within paragraphs. Review broad replacements before saving the result.

## Format characters and paragraphs

Select text before choosing bold, italic, underline, a font or a point size. With an empty selection, character choices set the typing format at the caret. Use the toolbar or the corresponding **Format** commands. Paragraph alignment, bullets and numbering apply to the current or selected paragraphs.

Choose **Format → Text Colour…**, or the coloured picker icon immediately before **Fields**, to use the standard Windows colour palette. A selection changes colour; an empty selection sets the colour for future typing. Other character and paragraph settings are retained. See [Text Colour](TEXT-COLOUR.md).

For font discovery, open **Format → Find a Font…**. Search installed families by name or description, preview your own text, then explicitly apply to the captured selection/caret or a named style. **Google Fonts…** opens the supported online catalogue, with a real font preview and licence review before optional per-user installation. See [Find a Font](FONT-FINDER.md) and [Google Fonts](ONLINE-FONTS.md). Preview size does not alter the document's point size.

### Styles and style sets

A paragraph style is a named collection of character and paragraph settings. A style set groups those styles into an overall design. The built-ins are **Normal**, **Heading 1**, **Heading 2**, **Heading 3**, **Quote** and **Caption**. You can add your own styles to each set.

To apply a style, place the caret in a paragraph, or select the paragraphs, then choose the paragraph style in the toolbar. The standard styles are also available on **Format**. Heading styles give navigation a reliable outline; changing only font size is less precise than assigning a heading style.

To edit definitions:

1. Select the required style set in the toolbar.
2. Open **Format → Styles → Edit Styles…**.
3. Select a style in the list. Set its font, point size, colour, emphasis, alignment, following style and outline level.
4. Set paragraph indents and spacing in points. A negative first-line indent gives a hanging indent. Choose automatic line spacing or an exact line height, and any keep/page-break options.
5. Choose **Save Set** to store the complete set of edits.

**New Style** copies the selected style as a starting point. **Rename Style** preserves its identity and old-name references used by existing macros. **Delete Style** is unavailable for the six built-ins; a custom style already used in the current document must first be replaced on those paragraphs.

**New Set…** copies the complete working set, including edits, under another name. **Rename Set…** changes its name. **Delete Set** removes a custom set and returns to Default; the Default set is protected.

The **Following style** controls what happens when Return is pressed at the end of a paragraph. For example, set Heading 1 to be followed by Normal so that ordinary body text begins after the heading. Splitting existing text in the middle of a paragraph, or adding a soft line break, retains the current style.

An **Outline level** of Body text excludes that style from the heading outline; heading levels make it available for navigation and the first-save filename suggestion. **Keep lines together**, **Keep with next paragraph** and **Start on a new page** control pagination. Prefer automatic line spacing unless an exact height is required, as an unsuitable exact height can make text or objects difficult to read.

Changing the toolbar's style set changes the active definitions and current font choice. To apply the set consistently across existing named paragraphs, use **Format → Styles → Reformat Document…**, choose a set and **Reformat**. The Microsoft Word profile assigns this command to **F9**; the menus and shortcut help show the selected profile's assignment. Reformat maps recognised paragraph styles; it is not a command to turn every paragraph into Normal.

Native documents retain their style definitions and paragraph layout. Supported custom styles and paragraph settings also round-trip through DOCX. Saved style-set definitions are application settings, so document Undo should not be used as a way to restore a deleted or edited saved set.

## Tables

Place the caret where the table should follow, then choose **Insert → Table…**. Enter between 1 and 50 rows and between 1 and 20 columns, and choose **Insert**. Click a cell to type and format its paragraphs.

Place the caret in a cell and open **Table**. Add a row above or below it, or a column to its left or right. To remove several rows or columns, select across them before choosing **Delete Row** or **Delete Column**. These commands remove the contents too. Use **Undo** to restore them. Keep at least one row and one column.

**Table width and position.** New tables fill the width between the page margins and start with equal columns. Click in the table and choose **Table → Table Width and Alignment…**. Enter a percentage or choose a preset. Select **Left**, **Centre** or **Right**. The dialogue shows the resulting width and the space on each side in millimetres.

For example, with 160 mm between the page margins, **80%** and **Centre** give a 128 mm table with 16 mm on each side. **100%** fills the space between the margins. Changing the paper size or margins scales the columns in proportion.

**Sizing columns.** Point at the vertical line between two columns. When the double arrow appears, drag the divider. A guide follows the pointer and the status bar shows both widths. Release to apply or press Esc to cancel. The overall width stays the same.

For a measured width, select one or more columns and choose **Table → Column Width…**. Enter the width of each selected column in millimetres. The remaining columns share the available space. If you select every column, their combined width sets the table width. Allow at least 4 mm per column. **Table → Distribute Columns Evenly** makes all columns the same width.

**Sizing rows.** Drag the lower edge of a row when the double arrow appears. The status bar shows the height in millimetres. Release to apply it or press Esc to cancel. For a measured height, select one or more rows, choose **Table → Row Height…** and enter the measurement in millimetres. A row grows if its contents need more space. **Automatic Row Height** removes the minimum.

**Aligning figures.** Click anywhere in the column and choose **Table → Column Type → Number**. Enter one figure per cell, using a full stop as the decimal point. For example, the points in `1,234.50`, `−7.2` and `0.005` line up. The final digit of `42` sits in the units position. You can still type a heading such as Amount. Widen the column if long figures wrap.

Choose **Text** for ordinary prose, references or codes. Switching types preserves what you typed, including leading and trailing zeroes. Number controls alignment only. It does no calculations or rounding.

**Column margins.** Select the columns and choose **Table → Column Margins…**. Enter the space between the text and each cell edge in millimetres. Leave any box blank to preserve its existing settings. Wider margins leave less room for text within the same column width.

**Borders and shading.** Select a cell or a rectangular group. **Cell Borders…** sets the line arrangement, weight in points and colour. Choose **No borders** to remove lines. **Cell Shading…** opens the colour picker. **Clear Shading** removes the fill.

**Merging and splitting.** Select adjacent cells in a rectangle and choose **Merge Cells**. CtrlZed keeps their contents in reading order. To reverse the merge, click inside it and choose **Split Merged Cell**. CtrlZed redistributes the original paragraphs when it still knows their positions. If the paragraph count has changed or the original positions are unavailable, the text stays in the first cell. Undo is the simplest way to reverse an accidental merge. Split existing merges before adding or deleting whole columns.

**Repeating headings.** Click in the last of the consecutive heading rows at the top of the table, then choose **Repeat Heading Rows**. The headings appear once in the editor. **Page Preview** shows them again on continuation pages. This works with a top-level table containing one row group and ordinary paragraphs in the heading cells. Merged heading cells must end within the headings. **Stop Repeating Heading Rows** cancels the setting.

Preview and print fit wide tables to the available width, including tables inside cells. CtrlZed checks each cell in a row and keeps rows linked by vertical merges together where space permits. If a row is taller than a sheet, its contents can continue on the next page. Headings resume at the next suitable row break.

### Column calculations

Click an empty cell below the figures and choose **Table → Column Calculation → Sum**, **Average**, **Minimum** or **Maximum**. If you start in an occupied ordinary cell, CtrlZed adds a result row at the foot of the table. Choosing a different operation in a calculated cell replaces its calculation.

Each result uses the figures above it in the same column. Blank cells, text labels, designated heading rows, cells spanning several columns and previous calculated results are excluded. This lets a total and an average share a column. Enter one figure per cell. Use a full stop for decimals and optional commas for thousands. Parentheses indicate a negative amount. For example, `£1,250.50`, `(£50.50)` and `£300.00` give a sum of **£1,500.00** and an average of **£500.00**.

Use one currency per column. Mark every percentage with a percent sign. Currency results retain at least two decimal places. Ordinary averages can display up to six decimal places, or more if the inputs already have greater precision.

After changing figures, choose **Table → Update Calculations** to refresh the document. Saving and opening Print Preview also refresh results. Review any result beginning with `#` before distributing the document. **Keep as Text** removes the calculation and leaves its displayed value, which can then count as an ordinary figure in later calculations.

Save as **.czd** to keep editable calculations, split information and table settings. DOCX exports calculated values as ordinary text and supports table width, alignment, merges, borders, shading, margins and repeating headings. Check the result in Word, particularly decimal alignment and row heights. RTF may lose table settings.

## Hyperlinks

Select the words to link and choose **Insert → Hyperlink…**. Press **Ctrl+K** in the Word or WordPerfect profile. In WordStar press **Ctrl+K**, release it and press **H**. The WordPerfect and WordStar assignments are CtrlZed extensions.

Enter a web or email address and press **Return**. With no selection you can supply display text or leave it blank to show the address. **Ctrl+click** opens the link. To change or remove it, place the caret inside the link and use the same command. **Remove Link** keeps the words. Select text within a single paragraph.

## Pictures, captions and signatures

Paste a picture with **Ctrl+V**. CtrlZed reduces oversized pictures to fit the page margins, keeping their proportions. Smaller pictures retain their size. Click an inline picture to show four handles and drag any corner. The picture stays anchored in the text. Floating pictures retain their lower-right handle.

A change of paper, margins or cell width can temporarily reduce an inline picture. Make room again and it returns to its requested size. Dragging a handle sets a new requested size. **.czd** keeps both sizes, so this also works after reopening the file. Older files can only restore the dimensions they contain. Check pictures in automatically sized table columns in **Page Preview**, as the editor estimates how much space each column will take.

For a picture on disk or an exact width, follow these steps.

1. Put the caret at the required anchor position and choose **Insert → Picture…**.
2. Choose a PNG, JPEG, BMP or GIF file. New ordinary pictures are inline.
3. Double-click the picture, or right-click it and choose **Resize…**, to open Picture Properties.
4. Set the width, keep aspect ratio, alignment and placement, then choose **Apply**. The width field is labelled in pixels, not millimetres.

The placement choices are:

| Placement | Behaviour |
| --- | --- |
| Inline | The picture participates in the paragraph's text flow. Left/Centre/Right alignment uses its containing paragraph. |
| Behind Text | The picture floats behind the text, anchored to its insertion position. |
| In Front of Text | The picture floats above the text, anchored to its insertion position. |

Drag a floating picture to move it. Use its lower-right resize handle to change its size. Placement and size are also available through its right-click menu and properties. Floating placement is an overlay, not a full set of text-wrapping contours.

The **Caption** field in Picture Properties adds a separate paragraph beneath the picture. It is not a live caption-numbering system. Add or edit that paragraph as ordinary text afterwards.

**Insert → Signature…** uses the signature configured under **File → Settings → General… → Configure Signature…**. The configuration accepts supported outlined SVG artwork or can trace a raster signature. Review the original and result, adjust the tracing options and ink colour, and accept the result before inserting it. The standard Insert Signature action inserts an inline signature 40 mm wide; use its picture controls to change size or placement afterwards. A vector master stays sharp when resized in native editing and printing. Current RTF, clipboard and DOCX interchange use a bitmap fallback.

For a reusable named image such as `{signature}`, use **Tools → Profile Images…**. The profile image store and macro insertion procedures are described in [Macros, fields and profile images](MACROS-AND-FIELDS.md).

Supported SVG scope includes outlined paths/basic shapes, groups and solid paints. SVG text, gradients, effects and embedded/linked images need conversion to supported outlines or a suitable raster image. A separately reported floating-picture display issue in Paged Editing remains recorded in [Coming Soon](COMING-SOON.md); Continuous Editing is available while that work is pending.

## Comments

Select a passage and choose **Insert → Comment…**. Click the margin marker in either editing view, or open **Review → Comments and Changes** to reply to comments, resolve discussions and review changes to wording or formatting. See [Comments and tracked changes](REVIEW.md) for Word exchange and printing.

## Pages, navigation and printing

### Choose an editing view

**View → Paged Editing** displays separate paper pages, margins and page gaps. Click a page to edit it. Text remains part of one document, so selection, Undo and editing continue across page boundaries.

**View → Continuous Editing** provides continuous scrolling for drafting. Switching views does not convert the document or alter the paper setup. CtrlZed remembers the chosen view locally and includes it in portable profile preferences.

The page map updates after edits. Page counts and thumbnails can briefly show that they are updating, especially after changes involving pictures. For the final position of repeated table headings and printed page numbers, use **Page Preview**. See [remaining layout work](COMING-SOON.md).

### Headings and page navigation

Open **View → Navigation Pane**. In **Headings**, select a heading to move to that part of the document. Use heading styles or a custom style with an outline level to build the outline. **Refresh** rebuilds the heading list.

In **Pages**, click a thumbnail to navigate to that page. Thumbnails update after text and picture changes. In Paged Editing, **Edit → Go to Page…** or the clickable current-page indicator lets you enter a page number. The Microsoft Word profile also uses **Ctrl+G**. If the page map is still updating, allow it to finish before using the number dialogue.

## Fit View to Margins

Choose **View → Fit View to Margins** to keep both margins visible as you narrow the window or open a side pane. The status bar shows the effective percentage and “Fit”. A zoom command sets the largest size to use. Widen the window to regain that size automatically, or untick Fit to use it immediately. CtrlZed remembers the setting.

**Actions → Manage Macros** opens the Macro Library even on a new PC. Macros assigned to Actions appear in the same menu. Removing the last assignment leaves Manage Macros available.

The **View → Zoom** choices range from 50% to 150%. Zoom changes the screen view, not the document's font sizes or printed dimensions.

### Paper, margins and page breaks

Open **File → Page Setup…** to see the current paper, orientation and margins. Choose A3, A4, A5, US Letter, US Legal or a custom size. Use **Portrait** or **Landscape** and enter dimensions in millimetres. The diagram shows the space left for text as you adjust the margins. **Apply** becomes available when the settings leave enough space. **Cancel** leaves the page untouched.

Use **Insert → Page Break** for an intentional new page, rather than adding repeated blank paragraphs. A style's **Start on a new page** option is useful for chapter headings. Paragraph keep options can keep short units together; **File → Settings → General…** also has the document-flow preference for paragraphs occupying no more than half a page.

### Headers and footers

Choose **Insert → Header and Footer…**. Enter the header/footer wording or choose a template. Tab-separated sections give left, centre and right positions. Available fields include `{title}`, `{page}`, `{pages}`, `{date}`, `{time}`, `{filename}`, `{version}`, `{moonphase}` and `{moonicon}`; custom fields use `{field:name}`. The dialogue shows an example before you apply it.

For a common header, choose a title/page-count template, set the document title under Document Properties and apply the header. For a footer, choose **Page n of n**. Use the blank footer template to remove it. See [Fields](MACROS-AND-FIELDS.md) for managing values.

### Preview and print

**View → Page Preview…** shows the document on its own paper. Use **Fit page** for the whole sheet or **Fit width** for easier reading. Fixed magnifications range from 50% to 200%. Enter a page number and press **Enter**, or use **Page Up**, **Page Down**, **Home** and **End**. **Esc** closes the preview.

**File → Print…** opens a single window with printer settings on the left and the document on the right. You can also use your usual print shortcut. The first view uses the document’s paper while Windows locates the printers. CtrlZed selects your Windows default where available. If there is no default, select a printer from the list.

![The CtrlZed Print window showing an example two-page journal in landscape next to the printer settings](images/print-preview-61-1.png)

Choose a printer, paper size and orientation. CtrlZed starts with the document’s size and orientation where the printer supports them. The preview updates when the available space changes. Check the dimensions at the foot of the preview, especially if you switch between A4 and US Letter. A message explains any changes to the printable margins. The document’s Page Setup stays unchanged.

Set the number of **Copies**. The **Sides** and **Colour** choices depend on the printer. **Printer preferences…** opens further options supplied by its driver. The preview shows the document pages in their original colours. The printer applies greyscale, ink settings, scaling and multiple pages per sheet to the output.

Under **Pages**, choose **All pages**, **Current preview page** or **Custom range**. For example, `2, 4–6` prints pages 2, 4, 5 and 6. Overlapping ranges print each selected page once per copy, in document order. The preview remains navigable across the whole document. Headers, footers and page fields keep the original page numbers. Check the summary above the buttons, then choose **Print** to send the job. **Cancel** or **Esc** closes the window without printing.

If a printer is missing, choose **Add or manage printers**, install it in Windows and return to **Refresh list**. You can still see the document without a printer. Printing becomes available once CtrlZed has usable printer settings and a valid page selection. If the driver supplies no printable area, check the edges carefully.

For a PDF, select **Microsoft Print to PDF** if it is installed, check the preview and choose **Print**. Windows asks where to save the file.

## Password protection

Choose **File → Password Protection…**, choose a CZD filename if necessary, then enter and confirm the password. **Protect and Save** saves the protected native document. You will need the password to reopen it and to recover protected unsaved work. Run the command again to choose a new password for the current document.

Password-protected documents save as CZD. Protecting a previously unprotected file may ask permission to remove older unprotected CtrlZed backup files; other copies you have made elsewhere remain separate files. The application does not provide a forgotten-password recovery service or an integrated password-manager vault.

## Settings and portable profiles

**File → Settings → General…** contains document-flow preferences, access to AI settings and font discovery, signature configuration, and profile import/export. **Tools → AI Settings…** is the dedicated place for the default provider, models and direct API keys; see [AI Settings](AI-SETTINGS.md).

To transfer reusable CtrlZed material to another Windows installation:

1. Open **File → Settings → General…** and choose **Export Profile…**.
2. Save the `.czprofile` file and transfer it to the other installation.
3. Choose **Import Profile…** there. **Merge** retains existing named fields, macros, styles and images where names clash; **Replace** replaces the portable records covered by the import. Imported language settings and portable preferences can still change those settings during a merge.
4. Check the restored settings and configure any API keys on that Windows account.

Profiles include user fields, central macros, style sets, named profile images, language settings, personal dictionary words and the supported portable preferences such as keyboard profile, active style set, view and zoom. API keys and named secrets are excluded. Profile export is not a backup of your CZD documents, and it does not install the fonts referenced by a style.

## Choose a keyboard profile

The **Keyboard** menu offers Microsoft Word, WordPerfect 5.1 and WordStar 4.0 command profiles. These provide supported command mappings; they do not turn CtrlZed into a complete emulator of the original application.

After choosing a profile, open **Help → Keyboard Shortcuts…** for the current catalogue. Menu gesture labels follow the selected profile. WordStar multi-key sequences are shown as sequences, for example `Ctrl+K, S`. Use the Macro Library's **Shortcut…** command for your own macro assignments; built-in/reserved combinations take precedence. See [Macros and shortcuts](MACROS-AND-FIELDS.md).

## Beta 64

From Beta 65, select one or more lines of up to 2,048 characters in one font, size, style and colour. Choose **File → Export Selection as SVG**. The resulting outlines can be scaled without installing the font on the receiving computer. This is for left-to-right lettering. Decorations and paragraph layout are omitted.

SVG signature import now accepts plain single-line text elements with explicit x, y and font-size. Use an installed family (Arial by default), regular or bold, upright or italic. Set text-anchor to start, middle or end. Convert complex typography to paths before import.

For a long table, mark the first rows as repeating headings and check Print Preview. Lists and tables within those headings can now repeat. From Beta 66 the outer table may contain multiple row groups. Keep merged cells within their own group. Keep vertical merges inside the heading.

[Decorative alphabet sheets and gradient support](USER-GUIDE.md#beta-65)
