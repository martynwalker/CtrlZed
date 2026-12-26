# Coming Soon

Part of the [CtrlZed User Guide](USER-GUIDE.md). Reviewed against the current code for Beta 62, 17 December 2026.

This page records remaining work. It is not a release schedule. The [release record and queue](NEXT-RELEASE.md) gives the fuller development and acceptance history; the User Guide explains what can be used now.

## Available now

These capabilities have moved beyond their earlier Coming Soon descriptions:

| Capability | Current use |
| --- | --- |
| Document-wide review | [Check Consistency](LANGUAGE-ASSISTANCE.md#check-consistency) and the [Document Dictionary](LANGUAGE-ASSISTANCE.md#document-dictionary) compare forms and keep manuscript-specific choices |
| Rephrasing in the current Writing Mode | [Sentiment Rephraser](LANGUAGE-ASSISTANCE.md#sentiment-rephraser) offers an editable preview and optional tone choices |
| Table editing | [Tables](EDITING.md#tables) covers inserting and deleting rows and columns, table width and position, row and column sizing, decimal alignment, margins, merging and splitting, borders, shading, repeating headings and column calculations |
| Comments and tracked changes | [Review](REVIEW.md) covers threaded replies, text moves, character formatting, styled deletions, Undo and Redo, native storage and Word exchange |
| Finding installed fonts by name or description, with optional AI ranking | [Find a Font](FONT-FINDER.md) provides installed-family discovery and real previews |
| Online font discovery, preview downloads and Windows-user installation | [Google Fonts](ONLINE-FONTS.md) supplies a supported static-family catalogue with licence information, verified previews and optional installation |
| Named styles and paragraph settings | [Editing and formatting](EDITING.md) covers style sets, custom styles, following styles and document reformatting |
| Text colour | [Text Colour](TEXT-COLOUR.md) is available through Format and the toolbar palette icon |
| Vector signatures | [Pictures and signatures](EDITING.md) covers supported SVG import and raster tracing, resizing, placement and native retention |
| Sentence endings with stylistic inflections | [Finish Sentence](SENTENCE-COMPLETION.md) supplies editable alternatives in the selected Writing Mode |
| Author/character voice previews | [Character Voice](CHARACTER-VOICE.md) offers the author’s own voice, supplied characters, explicit AI discovery and your own Story Workshop characters |
| Character traits, arcs and a planning storyboard | [Story Workshop](STORY-WORKSHOP.md) stores a document's planning notes and conversation |
| Associations, phrases, comic flavours and wordplay devices | [Wordplay Workshop](WORDPLAY-WORKSHOP.md) saves the word pile, connections and favourites |
| Central AI configuration and workshop provider choices | [AI Settings](AI-SETTINGS.md) manages direct keys, models and the saved default; each workshop can choose its own provider locally |

Ordinary spelling, local grammar/style review, contextual thesaurus and rhyme assistance are also already implemented. See [Language Assistance](LANGUAGE-ASSISTANCE.md) and [Word Choice & Poetry](WORD-CHOICE-POETRY.md).

## View > Fit View to Margins

When enabled, automatically reduce the zoom so the full width of text between the left and right margins stays visible without horizontal scrolling. As the window widens, restore the previous zoom as space allows. Font sizes, margins, line breaks and printed output stay unchanged.

## Actions menu on a clean installation

The Actions menu was missing on first launch on a new PC. Check whether CtrlZed creates it only when a macro supplies a menu entry. Make Actions a built-in top-level menu that is visible even with no macros configured.

Verify that the menu appears on first launch with a fresh profile and remains after a restart. Adding and removing the last macro should change only its entry. Check that existing profiles retain their assigned actions without duplicates.

## Page editing and publishing fidelity

Beta 61 adds [paper and print controls](EDITING.md#preview-and-print), page-aware fields and improved picture and table fitting. Further work includes repeating headings in nested tables and tables with several row groups, headings containing lists or sub-tables, and closer agreement between the editing view and final pagination when headings repeat.

The reported floating-picture display behaviour in Page Editing remains a separate, explicitly deferred low-priority [issue #30](https://github.com/martynwalker/CtrlZed/issues/30). It should not be described as resolved by unrelated writing-tool work.

## Broader fonts and generated fonts

The installed Font Finder and supported static Google Fonts workflow are available. Remaining ideas include broader online catalogues, variable-font support beyond the present supported selection, and experimental AI-generated fonts or decorative alphabets, such as animal-shaped capitals.

Natural-language font requests no longer belong to an entirely unimplemented Font Finder proposal. Their usefulness now depends on the supplied installed catalogue or supported online source and the distinction between local search and an explicitly requested AI ranking.

## Further SVG artwork support

Supported outlined vector signatures and raster-to-vector tracing are available. Richer SVG artwork still needs work for text, gradients, filters/effects and embedded images. These unsupported elements must currently be converted into supported outlined artwork before import; a successful simple signature does not imply support for every SVG document.

## Password-manager integration

Native document password protection is available. Bitwarden integration to generate document passwords and store them as named vault entries remains planned. It is separate from the encrypted direct AI keys configured in AI Settings and from named macro secrets.

## Further DOCX exchange and advanced review

Remaining work includes rich comment content, mentions, moves across paragraph breaks, paragraph and layout revisions, tracked picture decisions, markup outside the main body, and advanced publishing layouts.

## Keeping this page current

When a capability ships, its instructions belong in the User Guide and the appropriate feature guide. Only its remaining limitations should stay here. Release verification and a writer's acceptance are recorded separately in [NEXT-RELEASE.md](NEXT-RELEASE.md).
