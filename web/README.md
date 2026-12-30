# CtrlZed Web · Prototype 02

Extract the ZIP and open **CtrlZed-Web.html** in desktop Chrome. The HTML is self-contained. The two other editor files are for embedding in a development project.

Use sample material only. Saving writes a document, revision and attachment bytes in one IndexedDB transaction. Keep the same browser profile and file location. Browser storage can be cleared and is not encrypted by CtrlZed. Reset this sample replaces the current record and removes its saved attachments. Export saves JSON references, not file contents. Download each file from its name. There is no remote backup.

## Five-minute test

1. Edit Notes and links in A, attach a small PDF, save and reopen the page. Check the file downloads. Toggle Auto to save after a pause.
2. Edit and save in A. Save a conflicting change in B. Compare the saved text and file list before reloading or explicitly replacing the saved revision with a reconciled draft.
3. Simulate a failure, save, then disable the simulation and retry. Check the read-only B view and switch to the separate comment sample.
4. On a phone serve the static HTML from an authorised test origin and use the same origin for repeat visits. A phone and desktop have separate local stores. File preview apps need not execute HTML.

## Embedding contract

Load ctrlzed-editor.css and ctrlzed-editor.js. Create a ctrlzed-editor element, set its adapter before mounting and give each instance its own record binding.

```js
const editor = document.createElement('ctrlzed-editor')
editor.dataset.name = 'Idea notes'
editor.adapter = {
  readOnly: !canEdit,
  load: () => store.load(recordId),
  save: (baseRevision, value, files) => store.save(recordId, baseRevision, value, files)
}
container.append(editor)
```

Both methods return promises for {revision, value, files}. A conflict returns the latest snapshot with conflict set to true. Throw on failure. Files are a Map of attachment IDs to File objects. The v1 value contains schema ctrlzed.richtext, version 1, paragraphs of styled text runs and an attachments metadata array. Use the sample in the repository. Host adapters must check revisions and authorise every request. The read-only toggle is a simulation, not a server permission. No TDF data or credentials are included.

The sample fields model distinct Ideas notes and comment bodies. Before TDF staging, map anonymised existing records and links, verify upload limits and file permissions, and demonstrate rollback. Native browser editing and snapshot undo are provisional. The prototype does not yet offer live collaboration or persistent unsaved drafts.
