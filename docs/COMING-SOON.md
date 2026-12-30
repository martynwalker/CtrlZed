# Coming Soon

Part of the [CtrlZed User Guide](USER-GUIDE.md). Reviewed against the current code for Beta 73, 30 December 2026.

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

## Accepted in Beta 63

[Fit View to Margins and the permanent Actions menu](EDITING.md#fit-view-to-margins) passed Windows acceptance.

## Beta 73 candidate

[Word revision decisions](REVIEW.md#word-revision-copies) are in testing.

## Accepted in Beta 72

[Review colour, highlights and sizes](REVIEW.md#review-colours) passed acceptance.

## Accepted in Beta 71

[Multiple pictures and labelled web links](REVIEW.md#review-pictures) passed acceptance.

## Accepted in Beta 70

[Pictures in comments and replies](REVIEW.md#review-pictures) passed acceptance.

## Accepted in Beta 69

[Review links](REVIEW.md#web-links) and percentage-based SVG gradients passed acceptance.

## Accepted in Beta 68 and 68.1

[Illustrated sheets, SVG and review formatting](USER-GUIDE.md#beta-68) passed acceptance.

## Accepted in Beta 67

[Formatted comments, replies and printable reports](REVIEW.md#formatted-comments-and-reports) passed acceptance.

## Accepted in Beta 66

[Comment search and local mentions](REVIEW.md#local-mentions), repeated headings across row groups and embedded PNG/JPEG artwork passed acceptance.

## Accepted in Beta 65

[Decorative alphabets, multi-line lettering and gradient artwork](USER-GUIDE.md#beta-65) passed acceptance.

## Accepted in Beta 64

[SVG lettering and complex print headings](EDITING.md#beta-64) passed acceptance.

## Page editing and publishing fidelity

Beta 61 adds [paper and print controls](EDITING.md#preview-and-print), page-aware fields and improved picture and table fitting. Further work includes repeating headings in nested tables, and closer agreement between the editing view and final pagination when headings repeat.

The reported floating-picture display behaviour in Page Editing remains a separate, explicitly deferred low-priority [issue #30](https://github.com/martynwalker/CtrlZed/issues/30). It should not be described as resolved by unrelated writing-tool work.

## Broader fonts and generated fonts

The installed Font Finder and supported static Google Fonts workflow are available. Remaining ideas include broader online catalogues, variable-font support beyond the present supported selection, and experimental AI-generated fonts or animal-shaped glyphs beyond the illustrated badges.

Natural-language font requests no longer belong to an entirely unimplemented Font Finder proposal. Their usefulness now depends on the supplied installed catalogue or supported online source and the distinction between local search and an explicitly requested AI ranking.

## Further SVG artwork support

Supported outlined vector signatures and raster-to-vector tracing are available. Richer SVG artwork still needs work for flowing or nested text spans, filters/effects and other embedded formats. These unsupported elements must currently be converted into supported outlined artwork before import; a successful simple signature does not imply support for every SVG document.

## Password-manager integration

Native document password protection is available. Bitwarden integration to generate document passwords and store them as named vault entries remains planned. It is separate from the encrypted direct AI keys configured in AI Settings and from named macro secrets.

## Further DOCX exchange and advanced review

Remaining work includes additional Word theme styles, Word identity-linked mentions, moves across paragraph breaks, nested property revisions, mixed picture changes and full in-editor support for non-body revisions, and advanced publishing layouts.

## Keeping this page current

When a capability ships, its instructions belong in the User Guide and the appropriate feature guide. Only its remaining limitations should stay here. Release verification and a writer's acceptance are recorded separately in [NEXT-RELEASE.md](NEXT-RELEASE.md).
