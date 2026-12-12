# Fields, profile images and macros — Beta 61

[User Guide](USER-GUIDE.md) · [Editing and documents](EDITING.md) · [AI Settings](AI-SETTINGS.md)

Use fields for information that belongs in several places, profile images for reusable artwork such as a signature, and macros for a repeatable sequence of actions. These are separate features: a field does not execute a macro, and typing an image's name does not insert the image.

## Contents

- [Create and use fields](#create-and-use-fields)
- [Show field codes or values](#show-field-codes-or-values)
- [Store and insert a profile image](#store-and-insert-a-profile-image)
- [Create, edit and run a macro](#create-edit-and-run-a-macro)
- [Put a macro on a menu or shortcut](#put-a-macro-on-a-menu-or-shortcut)
- [Safe macro command reference](#safe-macro-command-reference)
- [VB.NET and C# macros](#vbnet-and-c-macros)
- [Ask AI to write or revise a macro](#ask-ai-to-write-or-revise-a-macro)
- [Manage macro secrets](#manage-macro-secrets)
- [Move your working profile](#move-your-working-profile)

## Create and use fields

Choose **Tools → Fields…** to see the available system and user fields.

| Kind | Where its value comes from | Example |
| --- | --- | --- |
| Document and built-in values | The current document's properties, filename, current date/time or printed page | `{title}`, `{filename}`, `{date}` |
| System field | A read-only template supplied with CtrlZed | `{system:today}` |
| User field | A template saved in your Windows user profile and available to other documents | `{user:address}` |

For a reusable address:

1. Choose **New user field**.
2. Enter `address` as its name and type the address in **Template**. The template can contain several lines.
3. Choose **Save user field**, then close the dialogue.
4. Type `{user:address}` at the required position in the document.
5. Use the toolbar's **Fields** button to display its value.

Names may contain letters, numbers, hyphens and underscores. Select an existing user field to edit it and choose **Save user field** again. **Delete** removes the selected user field from the profile. System fields can be inspected but not edited in this dialogue. Entering a different name and saving creates or updates that name; it does not remove the old name.

Templates may themselves contain field codes. For example, a user field called `letter-heading` could contain `{user:address}` followed by `{date}`. Avoid fields that refer back to themselves or form a circular chain.

Set document-specific title, author, subject, keywords and version under **File → Document Properties…**. The built-in codes available for text and header/footer templates are `{title}`, `{version}`, `{filename}`, `{date}`, `{time}`, `{page}`, `{pages}`, `{moonphase}` and `{moonicon}`. The supplied system templates include `today`, `now`, `documentTitle`, `documentVersion`, `fileName`, `moonPhase` and `moon`.

Use `Page {page} of {pages}` in the body, a table, a header or a footer. **Values** uses the editor’s current page map. For example, on the second of three pages it shows “Page 2 of 3”. After changing the layout, give CtrlZed time to recalculate. Preview and print calculate these fields again for their own paper and repeated headings, so the numbers can differ from the editor.

If a page number keeps shifting across a page break as the text changes width, leave more room around the field or insert an explicit page break. If a displayed field cannot be matched to the print copy, switch to **Fields** and reopen the preview.

Older `{name}`, `{field:name}` and `{field.name}` spellings remain recognised. An unqualified name resolves to a user field before a legacy document field or system template with the same name. Explicit `{user:name}` and `{system:name}` codes make the intended scope clear. Older documents can carry legacy custom fields, which CtrlZed migrates into persistent user fields without replacing an existing user value. The current Fields dialogue creates user-profile fields rather than a separate set of new document-only fields.

## Show field codes or values

The toolbar button alternates between **Fields** and **Values**. Its tooltip describes the action: **Show field values** or **Show field codes**.

When values are shown, CtrlZed retains the recognised code behind each displayed value. Switch back to codes before editing a field expression. A missing field remains as its original code, and CtrlZed identifies the unresolved names so that you can create the field or correct the spelling. Saving or deleting a user field refreshes displayed values. To refresh a date, time or another changed value while editing, switch to codes and back to values.

Printing and preview expand recognised field codes. Headers and footers also expand their built-in codes for each printed page. Keep a native `.czd` working copy when reusable field behaviour matters; another file format may not preserve CtrlZed's field semantics. User-field definitions belong to your profile, so also transfer the profile when another computer must resolve the same codes.

The safe macro command `INSERT_FIELD address` inserts the **resolved value at the time the macro runs**. It does not insert a continuing field reference. To keep the code in the document, type `{user:address}` or use `INSERT_TEXT {user:address}` in the macro instead.

## Store and insert a profile image

Open **Tools → Profile Images…** to maintain named reusable images.

1. Choose **Upload Image…** and select an SVG, PNG, JPEG, BMP or GIF file.
2. Review the image and enter a name, for example `signature`.
3. Choose **Save Image**. Uploading or tracing alone does not save it in the store.

Select a stored name to see its preview. To replace it, upload a new image and save under the same name. **Delete** asks for confirmation. Profile images remain available after CtrlZed restarts and are included in profile exports. The image store accepts files up to 10 MB.

**Trace Signature…** can turn a selected or newly uploaded raster signature into outlined SVG. Review the tracing controls and save the result. **Export SVG…** exports an existing vector image or a traced result; a plain untraced bitmap cannot be exported as SVG through that action. Supported SVG artwork is deliberately limited; see [pictures and signatures](EDITING.md).

To insert the named signature at a width of 40 mm, keeping its proportions and placing it in front of text, create this Safe macro:

```text
# NAME: Insert Signature
MENU_NAME="Insert Signature…"
MENU_POSITION=1
MENU_PATH="Actions"
INSERT_PROFILE_IMAGE {signature} 40 IN_FRONT
```

Save it, place the caret at the destination, and run **Actions → Insert Signature…**. `INLINE` and `BEHIND` are the other placement choices. Widths are in millimetres and must be greater than zero and no more than 500. The image must already have been saved under that profile name; `{signature}` here identifies an image, not an ordinary text field.

The inserted image is copied into the document. Moving or deleting its profile original does not remove a copy already inserted into a native document. Use the picture's right-click menu and sizing controls to adjust that copy. For the dedicated **Insert → Signature…** action, configure the signature under **File → Settings → General…**; see [Editing and documents](EDITING.md).

## Create, edit and run a macro

Choose **Tools → Macro Library…** to open Macro Manager. Its list distinguishes central-library files from macros embedded in the current document.

| Language | File extension | How it runs |
| --- | --- | --- |
| Safe | `.czm` | A restricted sequence of CtrlZed commands |
| VB.NET | `.vb` | Compiled and run with your Windows permissions when compiled macros are enabled |
| C# | `.cs` | Compiled and run with your Windows permissions when compiled macros are enabled |

For a first macro:

1. Choose **Safe** in the language selector and choose **New**.
2. Replace the starter text with your commands.
3. Choose **Save source** or **Save & Exit**.
4. Place the caret or make the selection that the macro requires, then run it from Macro Manager, its assigned menu or its shortcut.

**Run macro** or **Compile & Run** saves the source currently in the editor before executing it. **Exit** closes the manager; use a Save action when you want to keep edits. Choose **Rename** to change a central file's stem while retaining its extension. **Delete** removes a central file or an embedded macro after confirmation and cannot be undone through CtrlZed.

The extension determines the language. Choosing a language selects the starter for a new macro; it does not convert existing source from one language to another. A `.czm` file must contain Safe commands, not VB.NET or C# source. A Word VBA macro needs rewriting for CtrlZed's WPF editor.

To bring in a macro file, choose **Tools → Open Macro Folder…**, copy a `.czm`, `.vb` or `.cs` file into that folder and reopen Macro Manager. The manager displays its central folder path.

**Embed** copies a central `.czm` macro into the current document; save the document as `.czd` to retain it. **Extract** copies an embedded macro into the central library. It does not remove the embedded copy. A compiled macro's Embed button is disabled. Opening a document does not execute its macros: execution is an explicit Run, menu or shortcut action.

The editor supports syntax highlighting and line numbers. In VB.NET and C#, type a dot or press **Ctrl+Space** for available completion suggestions. **Tab/Shift+Tab** indent or outdent, **Ctrl+/** toggles comments, and **Ctrl+F** opens Find in Macro. The manager remembers its window size and position. For compiled source, **Check** shows compiler diagnostics without running the macro; its diagnostics window provides **Copy**.

## Put a macro on a menu or shortcut

Menu metadata gives a macro a readable command name and position. For a Safe macro, the signature example above creates an **Actions** menu entry. Set `MENU_PATH` to an existing menu name or to a slash-separated hierarchy such as `Writing/Plotting Methods`. `MENU_POSITION` controls ordering within the target menu. Optional `MENU_PATH_POSITIONS="7/2"` supplies ordering hints for the path levels. Saving the source refreshes generated menus.

If `MENU_NAME` and a positive `MENU_POSITION` are present but `MENU_PATH` is omitted, the macro appears in the editor's right-click **Macros** submenu. `MENU_PARENT="right-click"` explicitly selects the same location. `MENU_OPTION` is an older alias for `MENU_POSITION`. VB.NET and C# use the corresponding string and integer constants in their source.

To assign a key combination, select the macro and choose **Shortcut…**. Press the combination, then choose **Assign**. **Clear** removes the assignment. CtrlZed rejects keys reserved by the selected keyboard profile and combinations already assigned to another macro. If you later change keyboard profile, an assignment that conflicts with a reserved command will not replace that command. **Ctrl+Shift+V**, for example, remains Paste Unformatted Text.

Use **Help → Keyboard Shortcuts…** for the current keyboard profile. The [editing guide](EDITING.md) explains the Word, WordPerfect and WordStar choices. Macro assignments are saved as source comments: `# SHORTCUT:` for Safe, `' SHORTCUT:` for VB.NET, or `// SHORTCUT:` for C#.

## Safe macro command reference

Safe macros use one command per line. Blank lines and lines beginning with `#` are ignored. `INSERT_TEXT` accepts `\n` for a line break. The example below keeps an address as a field code but inserts the current date as a fixed value:

```text
# NAME: Letter start
INSERT_TEXT {user:address}
NEW_PARAGRAPH
INSERT_FIELD date
NEW_PARAGRAPH
APPLY_STYLE Normal
```

| Command | Effect |
| --- | --- |
| `INSERT_TEXT text` | Insert the supplied text at the caret. |
| `INSERT_FIELD name` | Insert a field's resolved value at run time. |
| `NEW_PARAGRAPH` | Insert a paragraph using the current style's following-style rule. |
| `PAGE_BREAK` | Insert a page break. |
| `APPLY_STYLE style name` | Apply Normal, a heading, Quote, Caption or another style in the active set. |
| `ALIGN LEFT` | Set alignment; `CENTRE`, `RIGHT` and `JUSTIFY` are also supported. |
| `BULLETS` / `NUMBERING` | Toggle the corresponding list format. |
| `SELECT_ALL` | Select the document text. |
| `FIND_REPLACE old text || new text` | Replace matching text throughout the document. |
| `INSERT_TABLE rows columns` | Insert a table: 1–50 rows and 1–20 columns. |
| `INSERT_PROFILE_IMAGE {name} width-mm INLINE` | Insert a stored image; placement may also be `BEHIND` or `IN_FRONT`. |
| `SET_HEADER text` / `SET_FOOTER text` | Set the header or footer template; for example `SET_FOOTER Page {page} of {pages}`. |
| `SET_PROPERTY TITLE value` | Set a document property; `AUTHOR`, `SUBJECT` and `KEYWORDS` are also supported. |
| `FINISH_SENTENCE Cynical` | Open the Finish Sentence preview with an optional built-in or saved custom inflection. It neither generates nor inserts automatically. |
| `AI_REWRITE instruction` | Send selected text for a rewrite and replace it with the result. A selection is required. |
| `AI_INSERT instruction` | Request and insert an AI result, using the document as context and live search when available. |

Safe macros are limited to 200 executable commands per run. They cannot issue arbitrary file, process, credential or network operations. The two `AI_` commands use CtrlZed's configured direct provider without exposing the key to the macro. They perform the requested change when run, unlike tools that first open a preview: review your selection and instructions before executing them. See [AI Settings](AI-SETTINGS.md) for the application default and credentials.

**Allow extended macros** in Macro Manager enables `PROMPT variable question` and `INSERT_QR text-or-URL`. A later command can use the answer as `{variable}`. For example:

```text
PROMPT LINK Enter the link or text for the QR code:
INSERT_QR {LINK}
```

Cancelling a prompt stops the remaining commands; it does not reverse actions that have already run. A macro may perform several separate edits, so do not assume that one Undo will reverse every action in a multi-command macro.

## VB.NET and C# macros

Enable **Allow compiled VB/C# macros (full trust)** in Macro Manager only for source you intend to run. Compiled macros execute as your Windows user and can access files, networking and other system resources. The restricted Safe-command rules do not apply to them.

CtrlZed supplies a WPF `RichTextBox` named `Editor`, rather than Microsoft Word's `Application` or `Selection` objects. A minimal VB.NET entry point is:

```vb
Imports System.Windows.Controls

Public Module CtrlZedMacro
    Public Sub Run(Editor As RichTextBox)
        Editor.CaretPosition.InsertTextInRun("Hello from CtrlZed")
    End Sub
End Module
```

The C# equivalent is a public static `Run(RichTextBox Editor)` method. An asynchronous entry point may return a `Task`. Use **Check** to resolve compiler errors before **Compile & Run**. If execution fails, Macro Debugger shows the source beside the diagnostic. **Copy Details** copies the diagnostic, **Ask AI to Fix…** requests a revision using that source and diagnostic, and **Save Fixed Source** saves the reviewed correction. The debugger does not rerun a repair automatically.

Available helpers include `CtrlZedAi.GetModel("ChatGPT")` for the centrally configured model, `CtrlZedSecrets.Get("ChatGPTKey")` for a named macro credential, `ProfileImageMacro.Insert(Editor, "signature", 40, PicturePlacementMode.InFrontOfText)` for a profile image, and `SentenceCompletionMacro.Show(Editor, "Cynical")` for a sentence preview. The preview helper makes no AI request until the writer chooses Generate. A compiled macro remains responsible for the behaviour of any other .NET or external-service code it contains.

## Ask AI to write or revise a macro

In Macro Manager, select the target language and choose **Ask AI…** for a new macro, or select existing source and choose **Ask AI to Modify…**. Describe the action, expected selection or caret position, formatting, prompts and desired menu name. For revision, the existing macro is supplied with the request. The assistant's target selector distinguishes Safe, VB.NET and C#.

**Generate Direct** uses the selected provider and its direct configuration. **AI settings…** opens the dedicated [AI Settings](AI-SETTINGS.md) screen. The Macro Assistant also offers browser handoffs: **Open Free / Private** or **Open Signed-in** opens the provider and copies the prepared prompt to the clipboard. Submit it there, copy the returned source, then use **Paste Browser Result**. Copilot is available through this browser route.

**Use in Macro Editor** transfers the response into Macro Manager; it does not run the macro. Review it, use **Check** for compiled languages, save it and then run it explicitly. When modifying a selected macro, retain its original target language; that revision action will not silently change the file's language. The assistant can preserve the authoring instruction in comments so that a later revision has useful context.

## Manage macro secrets

Choose **Secrets…** in Macro Manager to save a named credential. The provider buttons select the conventional names `ChatGPTKey`, `ClaudeKey` and `GeminiKey`. Enter the value and choose **Save / Replace**. Selecting an existing name shows that it is configured but does not reveal its value. Enter a new value to replace it; **Delete** removes the selected secret after confirmation.

Named macro secrets and the direct API keys in **Tools → AI Settings…** are separate stores. Setting one does not copy it into the other. Built-in writing tools and the assistant's Generate Direct action use the direct keys; compiled macro code can request a named macro secret through `CtrlZedSecrets`. Both stores protect saved keys with Windows DPAPI for the current Windows user. Trusted compiled code that retrieves a secret is responsible for where it sends it. Put credential names in source, not secret values.

## Move your working profile

Under **File → Settings… → Portable workspace**, choose **Export Profile…** to create a `.czprofile` archive. It includes user fields, central `.czm`/`.vb`/`.cs` files, style sets, stored profile images, language settings, the personal dictionary and supported portable preferences such as keyboard profile, view mode and active style set. It is a profile transfer, not a backup of your manuscript documents.

On the destination computer, use **Import Profile…** and choose:

- **Merge** to keep existing user fields, macros and style sets when names clash.
- **Replace** to replace those portable collections with the imported ones.
- **Cancel** to leave the profile alone.

Profile image imports are limited to 10 MB per image. Merge keeps existing images with matching names; Replace allows imported images to replace matching ones. Language settings and supported preferences are applied from the archive, so review them after importing. A profile is not a complete clone of every application preference: direct AI provider configuration and keys are excluded, and some newer writing-tool preferences have their own local stores. Macro secret values are also excluded. Configure the required keys separately on the destination Windows account.

For a document with user-field codes or a macro that calls `{signature}`, transfer the relevant profile definitions or images as well as the `.czd` document. Images already inserted into a native document are stored with that document; the profile is needed to insert them again by name.
