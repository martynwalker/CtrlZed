# Character Voice — Beta 60.1

Select prose and choose **Review → Character Voice…**, or use the text right-click menu. The original passage appears in a separate preview. You can also open the window with an empty caret and paste text into Original.

To keep your own voice and adjust the tone for your audience, choose **Review → [Sentiment Rephraser](LANGUAGE-ASSISTANCE.md#sentiment-rephraser)…**. It starts with the current Writing Mode.

## The author’s own voice

In **Author**, type `Willie Rushton` and select his name. The search also recognises `Willie Rushden`. **Himself** appears first under **In the voice of** and is selected automatically when it is the only local choice. Leave **Delivery** on **Spoken** for a conversational reading or choose **Written** for prose. Adjust the voice notes if you wish, then choose **Rewrite** to preview the result. You can skip **Find voices with AI**.

**Himself** is also available for Patrick O'Brian and Arthur Conan Doyle. Jane Austen has **Herself**. Select an author suggested by **Find author with AI** to see **Author’s own voice**. You can find that option by typing `Himself`, `Herself` or `author`. An exact search selects it locally. If a character lookup returns no matches, the author’s own voice remains available.

This option guides the rewrite using the author's rhythm, diction and delivery. The preview is newly written, so use quotation marks only for words you have checked against a source.

## A character’s voice

Select an author, then type part of the character’s name under **In the voice of**. For Patrick O'Brian, `Jack` finds Captain Jack Aubrey and `Maturin` finds Dr Stephen Maturin. The catalogue also includes Arthur Conan Doyle's Holmes and Watson, and Jane Austen's Elizabeth Bennet and Darcy.

Since Beta 52, **Story Workshop → Characters → Use in Character Voice…** also opens your own document character with its workshop Writing Mode. CtrlZed prepares the stored personality notes locally and leaves out plot, clues and future arc milestones. Workshop edits or a document switch close that character preview to prevent using stale notes. Temporary edits in this rewrite preview do not change the saved workshop profile.

The voice notes describe outlook, knowledge, limitations, humour and contrasting traits. Review or edit them to guide the interpretation. Choose Spoken, Written, Reflection or Addressing crew, and optionally explain your intended meaning or audience. The current Writing Mode supplies the purpose and register.

## Reviewing and applying a rewrite

Choose **Rewrite** to request a preview. The request asks for fresh wording that preserves the passage's meaning, setting, facts and intent. Review the result and edit it before applying or copying. The AI's literary interpretation and factual fidelity still need your judgement.

**Replace selection** changes the original captured passage. **Insert at caret** inserts at the captured caret. Merely moving the document selection does not move that destination. **Use current selection / caret** explicitly captures a new destination. A selection also replaces the Original text, while an empty caret retains pasted Original text. The destination description shows what Apply will do.

Apply uses the destination's opening font, size, colour and emphasis, and retains paragraph layout. Selected boundary spaces and paragraph breaks are retained so that untouched neighbours remain separate. A passage with mixed character formatting becomes one opening character format. Ctrl+Z restores the original rich passage in one operation. Ordinary prose within one table cell is supported. Keep the selection clear of cell boundaries, pictures, fields and embedded objects. Source passages are limited to 16,000 characters and rewrites to 24,000. For pasted text, place the caret between words and include any desired spaces at its edges in the edited preview.

If the document changes, the old destination and result are invalidated. Capture the intended selection/caret and generate again. Changing the passage, author, character, notes, delivery, hint, provider or Writing Mode also invalidates a pending or completed rewrite. Cancel request and Close cancel work. A late response cannot be applied to another document. A read-only document can still be used alongside pasted-text previews and Copy, but cannot receive a rewrite.

## Privacy and settings

Search boxes filter locally without AI calls. **Find author with AI** and **Find voices with AI** request further suggestions from your configured provider. An exact search for the author’s own voice stays local even if you click **Find voices with AI**. Character discovery is bound to the selected author, and generated interpretations are labelled as AI suggestions for review. They are not verified literary reference entries. Suggestions remain in memory while this window is open.

Rewriting and AI discovery require AI language services to be enabled in Language settings and a configured direct ChatGPT, Claude or Gemini provider. Discovery sends the search and selected author only. Rewrite sends Original, the selected author, voice and notes, Writing Mode, delivery and optional hint. The surrounding document stays private. Opening, selecting and editing previews do not send text or change the document. This feature does not save passages, generated results or voice profiles to preferences, native files or portable profiles.

The Windows checks use simulated provider responses. They cover author and character selection, editable notes, privacy, cancellation, applying previews and Undo in both editing views. A live provider’s prose quality and configuration remain for you to assess.

The [original Beta 51 Windows checks](https://github.com/martynwalker/CtrlZed/actions/runs/45439998902) passed on source `da6f33cbb2ba01b11a894e48d972e949a139aadc` on 24 November 2026, including packaging and publication. The final dialogue screenshot was inspected. Martyn confirmed Beta 51 and Character Voice as a pass on 24 November 2026.
