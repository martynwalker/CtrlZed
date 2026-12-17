# Language Assistance

Part of the [CtrlZed User Guide](USER-GUIDE.md). Updated for Beta 62, 17 December 2026.

CtrlZed provides local spelling and grammar checks, optional contextual spelling correction, and explicitly requested AI review. Writing Mode already influences grammar, style and creative assistance; it is not a feature reserved for a future release.

## Set up language assistance

1. Choose **Review → Language & Writing Mode…**, or **File → Settings → Language & Writing Mode…**.
2. Select the spelling and contextual-correction options you want, then choose a Writing Mode and press **Apply**.
3. For local grammar marks, enable **Review → Grammar & Style Suggestions**. The same option is available under **File → Settings → Grammar & Style…**.
4. If you want AI assistance, enable **Allow AI language services** in the language or grammar settings. Configure a direct provider, model and key under **Tools → AI Settings…**.

British English is the language supplied by the current settings screen. Selecting a Writing Mode changes review priorities; it does not change the document's font, paragraph styles or wording.

## What the marks mean

| Mark in the document | Meaning | Your choices |
| --- | --- | --- |
| Red spelling underline | The local spelling checker does not recognise the word | Right-click for a correction, ignore it, or add it to the document or personal dictionary |
| Thin blue underline | An optional grammar, style or consistency suggestion | Right-click for the reason and proposed wording, or open the review window |
| Thin green underline | An optional rhyme opportunity from a requested poetry analysis | Review it in Poetry Rhyme Assistant; it is not an error |

These are document marks. Blue, green and red status messages in the workshops separately indicate activity, success and errors.

## Spelling and the personal dictionary

Ordinary spelling checks run locally and do not need an AI account or an internet connection. Right-click a red-marked word to choose one of the conventional spelling suggestions. **Ignore All in Document** leaves the wording in place without continuing to flag it in that document.

Use **Add … to Personal Dictionary** for a name or specialist word you want CtrlZed to recognise in future. Choose **Review → Personal Dictionary…** to see the saved list, add a word or remove a selected entry. Removing an entry allows the spelling checker to flag it again when appropriate.

**Review → Next Spelling Error** selects the next marked word, wrapping to the beginning when necessary. With the Microsoft Word keyboard profile, **F7** runs this command. **Review → Show Spelling Marks** turns the red marks on or off. The current keyboard profile's commands are listed under **Help → Keyboard Shortcuts…**.

## Document Dictionary

Choose **Review → Document Dictionary…**. Type a character’s name, a place or a specialist term and choose **Add**. You can also right-click a spelling mark and add the word to this document. Use **Entries** and **Remove selected** to undo a dictionary choice.

![Document dictionary with manuscript-specific terms](images/dictionary-62.png)

For example, add *Trelowenna* while working on a novel. CtrlZed accepts the name in this manuscript and can flag a close spelling for review. A multi-word name stays together in the list. The spelling checker accepts its component words individually.

Save the working copy as **.czd** to retain the dictionary, preferred forms and ignored groups. These choices also travel with password-protected CZD files and recovery copies. Exporting text to Word or RTF leaves these CtrlZed settings out. Use the **Personal Dictionary** for words that should be recognised across all your documents.

## Check Consistency

Open **Review → Check Consistency…**. The right-hand pane compares wording throughout the manuscript, including ordinary text in lists and tables. The scan runs locally. Opening it leaves the wording untouched.

![The consistency pane comparing colour and color in a sample manuscript](images/consistency-62.png)

Choose a category or browse all findings. Select a group to see the number of occurrences, the variants and the passages where they appear. Double-click an occurrence or choose **Go to text** to select it in the document. After typing or using Undo, choose **Check again** to refresh the results.

### Choosing a spelling

Suppose *colour* occurs twelve times and *color* occurs twice, once in a quotation you want to keep. Select the spelling group and choose *colour* from the list of forms. Select the quotation and choose **Ignore once**. **Replace all** now shows how many occurrences would actually change. Use it to change the remaining variant, or choose **Replace** for one selected occurrence. **Ctrl+Z** undoes the entire replacement operation.

**Set preferred** records the chosen form for this document. It leaves existing text alone. **Ignore group** remembers that the variation is intentional. Review either choice under **Document Dictionary → Consistency choices** and use **Remove selected** to clear it. An **Ignore once** choice lasts for the current review and resets when you edit the manuscript yourself.

### What the checks cover

| Check | How to interpret it |
| --- | --- |
| Spelling and capitalisation | Compares known British and American spelling pairs and inconsistent use of capitals. A quoted title may legitimately use another spelling. |
| Names | Suggests possible variants of similar names, including names in the document dictionary. Two different characters may have similar names. |
| Hyphenation and abbreviations | Compares forms such as *long-term* and *long term*, or *UK* and *U.K.*. Check the grammatical context before replacing. |
| Dates | Flags mixed date formats. Edit dates yourself, especially when the month and day could be read either way. |
| Units | Compares the way measurements are written. Choosing the spacing in *25 mm* can change *5mm* to *5 mm*. The quantity is preserved. |
| Repeated words and phrases | Shows a selection of repeated words and phrases of two to four words. Review these in context, particularly in dialogue. |

The checks use spelling lists and patterns, so they can miss unusual terms or flag deliberate variations. Dates and repetition are prompts for manual editing. Fields, hyperlinks, pictures and calculated cells are excluded from replacement. Resolve any overlapping tracked changes before replacing the affected wording.

## Sentiment Rephraser

Select a passage and choose **Review → Sentiment Rephraser…**, immediately below **Character Voice…**. You can also open it from the text context menu. The window shows your active **Writing Mode** and its purpose. To work from pasted text, place the caret at the intended insertion point, open the window and paste into **Original**.

![An editable diplomatic rephrasing of a payment condition in Business and investor writing mode, using a simulated reply](images/sentiment-62.png)

Leave **Tone** on **Match Writing Mode** to adapt the phrasing to the current audience. For instance, *Business and investor writing* favours a direct request, while *Personal letter* allows a more conversational approach. You can also choose **Warmer**, **Firmer**, **Diplomatic**, **Calmer**, **More encouraging** or **More neutral**. Use **Audience or intention** for a constraint such as “Ask for the signed copy politely. Keep Friday’s deadline firm.”

Choose **Rephrase** to request an editable preview. Read it alongside the original and check names, figures, conditions, dates and commitments. Edit the result, then choose **Replace selection**, **Insert at caret** or **Copy**. Applying uses the opening format of the selection. **Ctrl+Z** restores the original. **Cancel request** stops waiting for a response.

If you edit the document while the window is open, select the passage again and choose **Use current selection / caret**. Changing the original, tone, note, Writing Mode or provider requires a fresh preview.

### What the rephraser sends

Enable **Allow AI language services** under **Language settings…** and configure the default direct provider in [AI Settings](AI-SETTINGS.md). Only **Rephrase** sends a request. It includes the Original box, active Writing Mode profile, tone and optional note. The tool reads no surrounding manuscript text for the request. The original can contain up to 16,000 characters and the optional note up to 2,000.

## Contextual spelling correction

Automatic contextual correction is optional and is off by default. Enable **Automatically correct only high-confidence spelling after sentence completion** in Language & Writing Mode if you want it. A completed sentence ends with punctuation followed by a space; CtrlZed waits briefly before checking it.

The first check is local and conservative. When the spelling candidates do not establish a clear correction, optional AI assistance can choose from those permitted candidates if contextual spelling suggestions and AI language services are enabled. The AI receives the completed sentence, the marked word, permitted candidates and Writing Mode. It does not receive the entire document for this spelling decision.

Every automatic correction can be undone immediately with **Ctrl+Z**. **Show a brief notice after an automatic correction** controls the status notice; it does not turn correction itself on or off.

An unresolved red mark does not mean the contextual service has failed. A fragment such as `berr` may have several possible meanings. Names, acronyms, invented words, dialect and ambiguous candidates may need your decision. When CtrlZed cannot make a sufficiently clear choice, it leaves the original word in place rather than inventing an intention.

## Local grammar and style review

Enable **Grammar & Style Suggestions** to show thin blue marks. Local checks run after a pause in editing. They cover such matters as repeated words, spacing, common usage, formal contractions, possible passive constructions, long sentences and repetition, according to the selected mode. A stylistic suggestion is advice rather than a declaration that the sentence is wrong.

Choose **Review → Review Document…** to run a local review and open its list. Selecting a row shows the original passage, suggested wording when available, the reason, and whether it came from a local rule or AI. The corresponding document passage is selected for reference.

The review actions are:

| Action | Effect |
| --- | --- |
| **Apply** | Replaces only the selected finding's passage with its proposed wording; Ctrl+Z restores it |
| **Ignore** | Dismisses that finding from the current review; a later analysis can find it again |
| **Ignore Rule** | Suppresses the selected rule for the current CtrlZed session |
| **Refresh** | Runs the local review again against the current text |
| **AI Review Paragraph** | Requests additional contextual findings for the selected finding's paragraph |
| **AI Suggest** | Asks AI to draft replacement wording for the selected finding; review the result before pressing Apply |

Some findings deliberately provide an explanation without a replacement. **Apply** is unavailable for those until suitable wording has been proposed. You can keep the sentence, edit it yourself, or use **AI Suggest**. CtrlZed never automatically applies a grammar or style finding.

Right-clicking a blue mark offers its proposed wording and reason, **Ignore This Suggestion**, **Ignore This Rule for This Session**, and an explicit request to review that paragraph with AI. **Review → Clear Grammar Marks** removes the current marks without changing the text. If local review remains enabled, a later edit and analysis can produce fresh findings.

## Explicit AI grammar review

Place the caret in a paragraph and choose **Review → Review Current Paragraph with AI…**. This is useful when there is no existing local finding to select. The review sends that paragraph and the current Writing Mode to the configured default direct provider. It asks for small, exact suggestions, not a wholesale rewrite.

**AI Suggest** sends the selected finding and its paragraph context, and asks for replacement wording only for the marked passage. Both grammar operations are limited to 12,000 characters of paragraph context. Review a smaller paragraph when that limit is reached.

An empty result is valid: a provider may find no useful change. An API error, missing key or disabled permission should be corrected in [AI Settings](AI-SETTINGS.md) or Language settings before you explicitly request the review again. Ordinary local spelling and grammar remain available without AI.

## Choose the right Writing Mode

Use **Review → Writing Mode** for a quick change, or choose the mode in Language & Writing Mode. The status bar shows the current choice.

The supplied choices cover neutral prose, personal and formal letters, email, business and investor writing, technical documentation, academic and legal writing, journalism, blogs and articles, speeches, fiction, novels, novellas, short stories, dialogue/screenplays and poetry, with a Custom entry. For example, formal modes are more cautious about contractions, while fiction tolerates deliberate fragments and character voice. Poetry gives poetic licence priority over ordinary prose conventions.

These settings are preferences in your Windows profile, and language settings and the personal dictionary are included in CtrlZed's portable profile export. They do not rewrite a document when changed. A Writing Mode is also separate from a named formatting style set such as the document's headings and Normal text.

## Other writing tools

For procedures and the text each tool sends, see [Word Choice & Poetry](WORD-CHOICE-POETRY.md), [Finish Sentence](SENTENCE-COMPLETION.md), [Character Voice](CHARACTER-VOICE.md), [Story Workshop](STORY-WORKSHOP.md) and [Wordplay Workshop](WORDPLAY-WORKSHOP.md).

Thesaurus and rhyme requests use the saved application default provider. Wordplay and Story Workshops have their own per-window provider selectors, initialised from that default. Their selected provider does not change the application default or become document metadata.
