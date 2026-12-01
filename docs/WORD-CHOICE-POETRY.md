# Word Choice & Poetry

Part of the [CtrlZed User Guide](USER-GUIDE.md). Updated for Beta 55, 1 December 2026.

Use the contextual thesaurus for a more suitable word, Poetry Rhyme Assistant for meaning-preserving rhyme opportunities, and the newer writing tools for sentence endings, voices, story planning or associations. All are available now; the [Coming Soon](COMING-SOON.md) page records work that remains.

## Before requesting AI suggestions

Configure ChatGPT, Claude or Gemini and the saved default under **Tools → AI Settings…**. Enable **Allow AI language services** under **File → Settings → Language & Writing Mode…** or **Grammar & Style…**. See [AI Settings](AI-SETTINGS.md) for keys, models and defaults.

Choose the Writing Mode appropriate to the work through **Review → Writing Mode**. It guides the tone and tolerance of the suggestions without changing paragraph formatting or rewriting existing text.

Thesaurus and rhyme analysis run when you request their commands, not continuously as you type. Opening either assistant with a valid selection or stanza starts its first AI request. Their **Refresh** or **Analyse Again** buttons request another result.

## Contextual Thesaurus

1. Select a word or short phrase within one paragraph, or place the caret inside the word. A selected phrase can contain up to 80 characters.
2. Choose **Review → Contextual Thesaurus…**. With the Microsoft Word keyboard profile, **Shift+F7** is the shortcut.
3. Select an alternative to read its nuance, register and explanation of why it fits this particular context. Where supplied, a syllable count helps with rhythm.
4. Choose **Apply** to replace the captured wording. **Ctrl+Z** restores it. Choose **Close** to leave the original unchanged.

The assistant considers the marked wording, paragraph context and Writing Mode. A word meaning a financial bank should therefore receive different alternatives from a bank beside a river. Alternatives may be formal, technical, literary, comic, stronger or gentler. An empty list means no sufficiently useful alternative was found; CtrlZed does not substitute a merely related word to fill the space.

The request includes the marked wording and up to the first 6,000 characters of its paragraph, not the surrounding document. Use a shorter paragraph for a focused review when necessary. This command is intended for word choice rather than rewriting whole sentences.

**Refresh** asks again for alternatives to the captured source. If the source wording has changed, close the window and request fresh alternatives from the revised document. After applying a choice, the old list is disabled so that the same result cannot be applied twice.

If the command is disabled in your preferences, enable **File → Settings → Word Choice & Poetry… → Enable the contextual thesaurus command**. Keyboard commands for the selected profile are listed under **Help → Keyboard Shortcuts…**.

## Poetry Rhyme Assistant

### Prepare the stanza

Enter each poetry line as a separate paragraph using **Return**, and separate stanzas with an empty paragraph. Put the caret in the stanza you want to consider. A visual line break created with Shift+Return is not a separate paragraph for this stanza collector.

Choose **Review → Poetry Rhyme Assistant…**. If another Writing Mode is selected, CtrlZed offers to switch to Poetry before continuing. The assistant needs at least two non-empty lines and reviews up to twelve at a time. For longer work, divide it into smaller stanzas. A very long stanza may also need shortening to fit the request limit.

The request sends the collected stanza and Poetry mode. It does not send the whole poem or manuscript.

### Review the result

The window reports a likely rhyme scheme, which may be uncertain or free verse, and lists any strong opportunities. Select one to see:

- The line and exact original wording.
- A proposed replacement.
- The partner line or sound, with an exact, near or slant rhyme label.
- The reason, including meaning and rhythm, and a syllable count when available.

Thin **green marks** identify these optional opportunities in the document. They are not spelling or grammar errors. **Show green marks** controls their visibility; hiding the marks leaves the suggestions in the review window. Green rhyme marks are available only in Poetry mode.

Choose **Apply** to make the selected replacement, or **Ignore** to dismiss that opportunity for this analysis. Every replacement is explicit and can be undone with **Ctrl+Z**. Applying a rhyme choice changes the stanza, so CtrlZed clears the earlier opportunities; analyse again before making another rhyme change.

If you edit the poem, earlier green marks are cleared because they may no longer match the text. To collect a different stanza, close the assistant, move the caret and open it again. **Analyse Again** requests another analysis of the stanza captured by the current window.

Rhyme suggestions are sparse by design. A result with no opportunities can be the appropriate response when a rhyme would damage meaning, tone, metre or grammar. The assistant does not need to make every line rhyme.

The visibility preference is also available under **File → Settings → Word Choice & Poetry…**. The saved green-mark preference applies only in Poetry mode.

## Choose another writing tool

| What you want to do | Tool and procedure |
| --- | --- |
| Complete a sentence at the caret with a chosen inflection | [Finish Sentence](SENTENCE-COMPLETION.md): choose a built-in or custom inflection, context scope and strength; review three alternatives before insertion |
| Rewrite selected or pasted prose through an author/character interpretation | [Character Voice](CHARACTER-VOICE.md): choose an author and character, review voice notes and delivery, then edit and explicitly apply the preview |
| Develop your own cast, character traits, arcs and plot | [Story Workshop](STORY-WORKSHOP.md): converse with the assistant, review proposed planning notes and edit the cast or storyboard saved in the document |
| Explore associations, fresh phrases, humour or wordplay from a pile of words and images | [Wordplay Workshop](WORDPLAY-WORKSHOP.md): combine form, style, comic flavour and devices, then explore connections and keep favourite examples |
| Review correctness, clarity and consistency before changing words | [Language Assistance](LANGUAGE-ASSISTANCE.md): use local marks, the review list or explicit paragraph AI review |

Story Workshop can open one of your own characters in Character Voice. Its personality and voice notes guide the rewrite; future plot outcomes and clues are not automatically supplied as the character's knowledge. Wordplay and Story Workshops also provide local provider selectors. Their activity bars, elapsed time and coloured status messages distinguish active requests, completed results and errors.

Each tool's linked guide explains its source scope, saved data, captured destination and Undo behaviour. Wordplay and Story planning are saved in native `.czd` documents; a temporary thesaurus or rhyme result is not a permanent planning record.

## If a suggestion is missing or unsuitable

Check the selected Writing Mode, the marked word or stanza, AI permission, and the default provider's key and model. A configured key indicates that a value is saved; an API error can still require a corrected key or an available model. Request another result explicitly after correcting the settings.

Keep wording that serves the poem or story. An explanation and preview are there to help you judge the suggestion, not to transfer the writing decision to the software.
