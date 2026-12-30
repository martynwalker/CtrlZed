# Comments and tracked changes

Part of the [CtrlZed User Guide](USER-GUIDE.md). Updated for Beta 62.

To try a review, type “The red boat sailed.” Turn on **Review → Track Changes**, select “red” and replace it with “blue”. Open **Review → Comments and Changes**. Reject both the deletion and the insertion to restore “red”. Press **Ctrl+Z** to undo the last decision or **Ctrl+Y** to redo it.

To compare spellings, names and other variants, open **Review → [Check Consistency](LANGUAGE-ASSISTANCE.md#check-consistency)…**. It uses the same space as Comments and Changes. Switch back with **Review → Comments and Changes** to review tracked edits.

## Reviewing a manuscript

Tracking starts off in a new document. The title shows **[Tracking]** when it is on. Turning it off leaves outstanding changes for review. CZD and DOCX files retain this setting.

Select an entry in the right-hand pane or use **Previous**, **Next** and **Go to text**. The highlight follows the passage as you scroll or zoom in either editing view. Closing the pane clears the highlight. The editor, preview and printed pages show the current wording. The review colours, markers and comments never print.

| Mark | What you can review |
| --- | --- |
| Green | Inserted text or the destination of a move |
| Red vertical bar | The position of a deletion or the source of a move. Read the removed words in the pane. |
| Blue | A change to character formatting. The pane describes what changed. |
| Amber | A comment on a passage or a note at the caret |

**Accept** keeps the current version. **Reject** reverses the selected proposal. A replacement can have separate entries for the old and new wording. Word can also divide a revision at formatting boundaries. Check both sides of a replacement.

**Accept all** and **Reject all** ask for confirmation. They apply to the pending text, moves and formatting together and leave the discussions in place. Use **Undo** or **Redo** in the pane, the Edit menu or the usual shortcuts. One bulk decision is one undo step. The undo history belongs to the current editing session. Save a copy before making decisions you may want to revisit after closing the document.

## Comments

Select a passage or put the caret where you want the note. Choose **Insert → Comment** or **Review → New Comment**. Enter one or more lines and choose **Save comment**. The reviewer name comes from the local Office profile where available, otherwise from the Windows account.

A speech bubble marks the first line of each discussion in **Continuous Editing** and **Paged Editing**. Hover to read the note. Click to open the pane and select the passage. Click again to cycle through notes sharing a marker. Grey marks indicate resolved discussions. Closing the pane leaves the markers in place.

**Review → Comments and Changes** takes you to a comment at the caret or the first comment in the document. Earlier CtrlZed sticky notes appear here, with approximate positions where the older format used layout offsets.

### Replying to a comment

Select the discussion, then the individual message in the yellow box. Choose **Reply…**, enter the reply and choose **Save reply**. You can reply to a reply. Each response identifies the writer and the message it answers. Select a message and press **Ctrl+C** to copy its text.

**Edit…** changes the selected message. **Resolve** closes the whole discussion and **Reopen** allows further replies. Deleting a reply preserves the responses beneath it by attaching them to its parent. Deleting the opening comment removes the whole discussion after confirmation. Undo and Redo also cover these actions.

## Tracked formatting

With tracking on, select text and change its appearance. CtrlZed records the typeface, size, bold, italics, underline, strikethrough, text and background colours, subscript and superscript. Select the blue entry to see what changed. Rejecting the change restores the earlier appearance of each part of the selection. Reverting to the original appearance removes the proposal.

If several people restyle the same characters, CtrlZed shows the combined change against the first version and credits the latest edit on the overlapping portion. A change made with tracking off is final for the properties it alters. Rejecting a deletion restores the supported original character formatting, including a mixture of styles within a passage. Older files without this information can restore only the words.

## Moving a passage

Turn on **Track Changes**. With field codes showing, select ordinary text within one paragraph. Choose **Review → Move Selection**, click the destination and choose **Review → Place Here**. The destination may be in another paragraph. **Cancel Move** clears a selection you have marked for moving.

You can also cut the passage and immediately paste it at an empty caret in the same document. Keep the clipboard unchanged and make no intervening edits. CtrlZed links the two ends when the inserted text exactly matches the cut. The menu operation takes one undo step. Ordinary Cut and Paste remain two editing steps.

The pane shows **Moved from** and **Moved to**. Use **Other end of move** to switch between them. The total counts one move. Choosing **Accept move** or **Reject move** at either end decides both. If you edit the moved wording, the remaining proposals can become independent insertions and deletions.

Keep the selection clear of existing revisions, comments, links, pictures, fields and line or paragraph breaks. For more complex passages, use ordinary editing and inspect the resulting changes individually.

## Exchanging files with Word

Keep a CZD master. Use **File → Save As** to make a DOCX copy. Open returned files with **File → Open** so CtrlZed can read the review information. In Word, choose **Review → All Markup** to inspect the changes.

Supported body comments, replies, resolution, names, dates, insertions, deletions, linked moves and character changes travel with DOCX files. If a reviewer deleted another reviewer's pending insertion, rejecting just that deletion restores the earlier proposal and its author. Rejecting both removes the proposal.

To circulate a clean copy, accept or reject all changes, delete the discussions, switch tracking off and check the saved copy. Hiding the pane or resolving comments leaves review information in the file. Earlier CtrlZed versions may lose newer review data on save. RTF and plain text cannot retain the review history.

## When Word offers more review information

For some unsupported formatting history or tracked picture insertions, CtrlZed offers a **working copy**. Keep the original. The working copy uses supported current formatting and treats inserted pictures as existing content. Review decisions leave those pictures in place. Save the working copy under a different name.

CtrlZed declines some files with broken reply links, incomplete move pairs or structural revisions. Use Word to inspect and resolve those items in a separate copy.

## Scope and limitations

Tracking covers the main manuscript. Paragraph and page layout, table structure, pictures, advanced comment styles, Word account mentions, revisions in headers or footers and moves spanning paragraph marks are outside this release. A link's appearance and its destination are separate. Restoring deleted formatting does not restore a deleted hyperlink address.

Edits affecting several passages at once can appear as one larger replacement. Check paragraph breaks carefully, especially in lists and tables. You can display field values during review. Rejecting a change switches back to field codes for accurate placement.

## Local mentions

In a comment or reply, choose a reviewer or type a name and press **Insert @mention**. You can also type @John or @[Mary Smith]. These are ordinary text and send no notifications. They do not create Word account links.

Choose **Review → Find Comments and Mentions**. Search by message or author, narrow the results by mentioned name and thread status, then double-click a message to go to that comment or reply.

## Formatted comments and reports

Select words in a comment or reply and click **Bold**, **Italic** or **Underline**. Combine styles or use Ctrl+B, Ctrl+I and Ctrl+U. Undo and Redo in the dialogue affect that message. Pasted content comes in as plain text. Select text and use **Strikeout**, **x²** or **x₂** for strikethrough, superscript or subscript. Click **Clear styles** to remove formatting. CtrlZed saves these six styles in CZD and exchanges direct run formatting with Word in DOCX. Underline variants become single underlines. Custom colours and inherited Word styles are outside this support.

Choose **Review → Find Comments and Mentions**, narrow the results and choose **Save printable report**. Open the HTML file in a browser and press Ctrl+P to print or save a PDF. The report contains only matching messages, grouped by thread number, with author, status and available UTC dates. It omits the manuscript. The report is a separate unencrypted file even if the source is password-protected.

## Web links

In a comment or reply, choose **Web link…** or type a full HTTP or HTTPS address. Save the message and click the address in the discussion to review the destination before opening it. Addresses containing login details are excluded. Select words before choosing Web link or fill in Display text. While editing, a labelled link appears as a label in square brackets followed by the address in parentheses. In the review pane, hover to see the destination. Word and HTML reports use the label. Copy web addresses collects the destination.

In **Review → Find Comments and Mentions**, tick **With links**. Narrow the results by author, mention or status. **Copy web addresses** copies each distinct address once, one per line. The printable HTML report retains clickable links. Your browser handles links in that report directly.

## Review pictures

Write a comment or reply and choose **Add picture…** for a PNG or JPEG, or **Paste picture** for a screenshot. Add a caption and save. Each message holds up to eight pictures. Choose a picture by number, then use Earlier, Later, Replace or Remove picture. Click the arrows beside a thumbnail to browse the set. Click a thumbnail to enlarge it or save the review copy as PNG.

Choose **Review → Find Comments and Mentions → With pictures** to filter. Combine this with a mention, keyword or thread status. The printable report embeds only the matching messages' pictures. Treat the HTML file as an unencrypted copy.

The longest edge is reduced to 1,200 pixels when necessary. File input supports up to 20 MB and 32 megapixels. Keep the original for full resolution. CZD retains the review copy. Word exchange supports up to eight embedded PNG or JPEG pictures per message and places them after the message text. Linked pictures are unsupported. Use Beta 71 or later to reopen multiple attachments. Each HTML report embeds every picture in the matching messages.

## Review colours

Select words in a comment or reply. Choose Text colour, Highlight or Font size. Combine seven text colours, three highlight colours and sizes of 9, 10, 11, 12, 14, 16 or 18 points. Highlight → Remove clears shading. Clear styles resets all formatting on the selection. Use Beta 72 or later for these annotations.

CZD, direct Word run formatting in the supported palette and printable HTML reports retain these styles. Theme colours and arbitrary point sizes are outside this palette. Enable background graphics in the browser print dialogue if highlights are missing from paper copies.

## Word revision copies

Choose **Review → Review Word Revisions** and select a saved DOCX file. This reads the file on disk separately from the active manuscript. Search by author, change type, file part or nearby text. Select multiple rows with Ctrl or Shift. Accept keeps the proposed version. Reject restores the previous property set or reverses the picture change. Keep leaves the revision in place.

The tool scans the main body, numbered headers and footers, footnotes and endnotes in conventional Word files. It can decide isolated character, paragraph, section, table, row and cell property changes and individual picture-only insertions or deletions. Other listed changes remain for Word. The detail pane shows the underlying revision XML. The report includes the filtered rows. Saving a DOCX applies all decisions, including hidden rows. Choose a new filename for each output.

This is not a redaction tool. Unused media may remain in the package. Signed documents are excluded. Check layout in Word. Normal editor import remains separate.
