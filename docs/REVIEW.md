# Comments and tracked changes

Part of the [CtrlZed User Guide](USER-GUIDE.md). Updated for Beta 56.2.

To try a review, type “The red boat sailed.” Turn on **Review → Track Changes**, select “red” and replace it with “blue”. Open **Review → Comments and Changes**. You can now inspect the deletion of “red” and the insertion of “blue”. Reject both to restore the original wording, or accept both to keep “blue”.

## Reviewing a manuscript

Tracking starts off in a new document. The title shows **[Tracking]** when it is on. Turning it off leaves outstanding changes for review. The setting travels with the document in CZD and DOCX.

The editor, preview and printed pages show the current wording. Select an entry in the right-hand review pane or use **Previous**, **Next** and **Go to text**. The manuscript highlights the selected insertion in green or the commented passage in amber. A red vertical mark shows where deleted text used to be. Read the removed words in the pane. A comment without a text range has an amber position mark.

The highlight remains visible while you work in the pane, including in documents with revisions and no comments. It follows the passage when you scroll or zoom in either editing view. Closing the pane clears the review highlight. It never changes the document’s formatting or appears in saved or printed copies.

**Accept** keeps the current wording and removes the selected revision. **Reject** removes an insertion or puts deleted wording back. A replacement may have separate entries for the old and new wording. Word can also divide a revision at formatting boundaries. Check both sides of a replacement. **Accept all** and **Reject all** ask for confirmation and leave comments alone. Save a copy before making decisions. Ordinary typing supports Undo and Redo, but review decisions and comment edits have no general undo history.

## Comments

Select a passage or put the caret where you want the note. Choose **Insert → Comment** or **Review → New Comment**. Enter one or more lines and choose **Save comment**. The review pane shows the reviewer and date. The reviewer name comes from the local Office profile where available, otherwise from the Windows account.

A speech bubble marks the first line of each comment in **Continuous Editing** and **Paged Editing**. Hover over it to read the note. Click it to open the side pane and select the passage. If several notes share a marker, click again to cycle through them. Grey marks indicate resolved comments. Closing the pane leaves the markers in place. Neither the markers nor the pane prints.

Opening **Review → Comments and Changes** takes you to a comment at the caret or the first comment in the document. Selecting a different entry scrolls to its line. A note made without selecting text has a caret position and no text range to highlight.

Use **Edit comment**, **Resolve**, **Reopen** or **Delete comment**. Resolving keeps the note available to the next reader. Earlier CtrlZed sticky notes appear here, with approximate positions where the older format used layout offsets. Notes stay outside the printed text.

## Exchanging files with Word

Keep a CZD master. Use **File → Save As** to make a DOCX copy. Open returned files with **File → Open** so that CtrlZed can read the review information. In Word, choose **Review → All Markup** to inspect the changes. Use a separate copy when testing an unfamiliar layout.

CZD and supported DOCX files include pending deletions, comments (including resolved ones), reviewer names and dates. Before circulating a clean copy, accept or reject all changes, delete comments, switch tracking off and check the saved copy. Hiding the review pane leaves that information in the file. Earlier versions of CtrlZed cannot preserve the new review data on save.

## When Word offers more review information

If the file includes tracked formatting or inserted pictures, CtrlZed offers to open a **working copy**. Choose **OK** to review the text. Save under a different name and retain the original for its formatting history, picture positioning and header artwork. The copy uses supported current formatting and treats inserted pictures as existing content. Accepting or rejecting all text changes leaves those pictures in place.

If one reviewer deleted another reviewer’s pending insertion, rejecting just that deletion restores the earlier proposal with its original author. Rejecting both removes the proposal. These nested text edits can travel back to Word.

## Scope and limitations

Tracking covers manuscript text. It does not record formatting, picture edits, table structure or page layout. Restoring a deletion recovers wording in the surrounding style and may lose its former formatting. Edits affecting several passages at once can appear as one larger replacement. Review ordinary paragraph breaks carefully, especially in lists and tables. Field values can be displayed during review. Rejecting a change switches back to field codes for accurate placement.

Word exchange covers ordinary body comments, their ranges and resolution, and text insertions and deletions. Rich comment formatting, replies, mentions, moves, changes outside the main body and advanced revision types are outside this version. CtrlZed declines some unsupported documents to protect their review history. Use Word for those originals. RTF and plain text cannot retain the review history.
