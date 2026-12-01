# Language Assistance

Part of the [CtrlZed User Guide](USER-GUIDE.md). Updated for Beta 55, 1 December 2026.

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
| Red spelling underline | The local spelling checker does not recognise the word | Right-click for a correction, ignore it in the document, or add it to your personal dictionary |
| Thin blue underline | An optional grammar, style or consistency suggestion | Right-click for the reason and proposed wording, or open the review window |
| Thin green underline | An optional rhyme opportunity from a requested poetry analysis | Review it in Poetry Rhyme Assistant; it is not an error |

These are document marks. Blue, green and red status messages in the workshops separately indicate activity, success and errors.

## Spelling and the personal dictionary

Ordinary spelling checks run locally and do not need an AI account or an internet connection. Right-click a red-marked word to choose one of the conventional spelling suggestions. **Ignore All in Document** leaves the wording in place without continuing to flag it in that document.

Use **Add … to Personal Dictionary** for a name or specialist word you want CtrlZed to recognise in future. Choose **Review → Personal Dictionary…** to see the saved list, add a word or remove a selected entry. Removing an entry allows the spelling checker to flag it again when appropriate.

**Review → Next Spelling Error** selects the next marked word, wrapping to the beginning when necessary. With the Microsoft Word keyboard profile, **F7** runs this command. **Review → Show Spelling Marks** turns the red marks on or off. The current keyboard profile's commands are listed under **Help → Keyboard Shortcuts…**.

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
