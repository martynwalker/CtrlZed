# CtrlZed Web · Prototype 01

Download **CtrlZed-Web.html** from this folder using Download raw file, or extract it from the successful browser check's artifact. Open the saved file in desktop Chrome. It has no installation step, no server and no external scripts. Use sample data. The two editor panels are separate clients of a single in-memory record.

## Five-minute trial

1. In Editor A, select a phrase, apply bold or italic and change the point size. Select some text before using Link. Try Ctrl+B, Ctrl+I, Ctrl+K and Ctrl+S, or the corresponding Command shortcuts.
2. Attach a sample file and choose Save. In B choose Reload. Check the words, formatting and attachment. Click the file name to download the session copy.
3. Change the note in A and save. Type in B without reloading. Try to save B. The draft stays in place while the conflict panel shows the latest saved text and file names. Reload discards the draft after confirmation. To keep B, first reconcile the changes and file list manually, then choose Use reconciled draft. It replaces the saved record only if its revision still matches.
4. Turn on Simulate save failure. Edit and save. Turn off the simulation and retry. Try Auto to save after a pause. Undo and Redo affect text in one panel only. Attachment changes are independent of text history.
5. Inspect the stored JSON beneath the panels. Export downloads the current editor's draft using the v1 schema. File references are metadata only. There is no reimport yet.

## Limits

Closing or refreshing the page clears both editors and all files. The prototype accepts PDF, DOCX, PNG and JPEG files up to 10 MB each, by extension only. There is no server validation, user authentication, persistent file store, real-time synchronisation or live TDF access. Do not use confidential material. Formatted paste supports a limited subset. Undo saves at most 120 recent text snapshots and restores the caret at the end. The native browser editing commands and local mock adapter are disposable prototype choices. Do not deploy this file as a production editor.

## Engineering handover

The custom element mounts twice on the same page. The host supplies a revision, a document value and a file map. The next step is a separate adapter interface, tested against anonymised examples of the current TDF Ideas rich-text and attachment fields. Compare actual markup and permissions before any staging write. Evaluate the planned schema-driven editor for mobile input, paste and stable selection. Follow the [integration plan](../docs/CTRLZED-WEB.md) for the server controls and rollback criteria.

Run the browser checks from this directory with Python, Playwright and Chrome installed using `python test.py`.
