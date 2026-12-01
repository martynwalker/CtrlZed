#!/usr/bin/env python3
"""Check maintained help destinations and local Markdown links without network access."""

from __future__ import annotations

import re
import sys
from pathlib import Path
from urllib.parse import unquote, urlsplit


ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
GUIDES = (
    "EDITING.md", "MACROS-AND-FIELDS.md", "AI-SETTINGS.md",
    "LANGUAGE-ASSISTANCE.md", "WORD-CHOICE-POETRY.md", "COMING-SOON.md",
    "FONT-FINDER.md", "ONLINE-FONTS.md", "TEXT-COLOUR.md",
    "SENTENCE-COMPLETION.md", "CHARACTER-VOICE.md", "STORY-WORKSHOP.md",
    "WORDPLAY-WORKSHOP.md",
)
TOPICS = ("USER-GUIDE.md", "LANGUAGE-ASSISTANCE.md", "COMING-SOON.md", "WORD-CHOICE-POETRY.md")
GITHUB_DOCS = "https://github.com/martynwalker/CtrlZed/blob/main/docs/"


def prose(source: str) -> str:
    """Ignore link-shaped examples in code blocks and HTML comments."""
    lines: list[str] = []
    fence: str | None = None
    for line in re.sub(r"<!--.*?-->", "", source, flags=re.S).splitlines():
        marker = re.match(r"^\s{0,3}(`{3,}|~{3,})", line)
        if marker:
            token = marker.group(1)
            if fence is None:
                fence = token[0]
            elif token[0] == fence:
                fence = None
            lines.append("")
        else:
            lines.append(line if fence is None else "")
    return "\n".join(lines)


def heading_ids(source: str) -> set[str]:
    ids = set(re.findall(r"<(?:a|[hH][1-6])\b[^>]*\bid=[\"']([^\"']+)[\"']", source))
    counts: dict[str, int] = {}
    for line in prose(source).splitlines():
        heading = re.match(r"^\s{0,3}#{1,6}\s+(.+?)(?:\s+#+)?\s*$", line)
        if not heading:
            continue
        text = re.sub(r"!?\[([^\]]+)\]\([^)]*\)", r"\1", heading.group(1))
        text = re.sub(r"<[^>]+>", "", text).replace("`", "").lower()
        slug = re.sub(r"[^\w\- ]", "", text, flags=re.UNICODE).replace(" ", "-")
        count = counts.get(slug, 0)
        counts[slug] = count + 1
        ids.add(slug + (f"-{count}" if count else ""))
    return ids


def destinations(source: str):
    text = prose(source)
    # Ordinary Markdown links/images and reference-style definitions.
    pattern = r"!?\[[^\]\n]*\]\(\s*(<[^>]+>|[^\s)]+)(?:\s+[^)]*)?\)"
    for match in re.finditer(pattern, text):
        yield match.group(1).strip("<>")
    for match in re.finditer(r"^\s{0,3}\[[^\]]+\]:\s*(<[^>]+>|\S+)", text, re.M):
        yield match.group(1).strip("<>")


def main() -> int:
    failures: list[str] = []
    documents = [ROOT / "README.md", *sorted(DOCS.rglob("*.md"))]
    contents = {path: path.read_text(encoding="utf-8") for path in documents}
    checked = 0
    for source, content in contents.items():
        for destination in destinations(content):
            if destination.startswith(GITHUB_DOCS):
                target = DOCS / unquote(urlsplit(destination).path.rsplit("/docs/", 1)[-1])
                fragment = unquote(urlsplit(destination).fragment)
            else:
                parts = urlsplit(destination)
                if parts.scheme or parts.netloc:
                    continue
                target = (source.parent / unquote(parts.path)).resolve() if parts.path else source
                fragment = unquote(parts.fragment)
            checked += 1
            try:
                target.relative_to(ROOT)
            except ValueError:
                failures.append(f"{source.relative_to(ROOT)}: link leaves repository: {destination}")
                continue
            if not target.exists():
                failures.append(f"{source.relative_to(ROOT)}: missing target: {destination}")
            elif fragment and target.suffix.lower() == ".md":
                body = contents.get(target) or target.read_text(encoding="utf-8")
                if fragment not in heading_ids(body):
                    failures.append(f"{source.relative_to(ROOT)}: missing heading: {destination}")

    index = DOCS / "USER-GUIDE.md"
    if not index.exists():
        failures.append("Missing maintained manual index docs/USER-GUIDE.md")
    else:
        indexed = {unquote(urlsplit(link).path).rsplit("/", 1)[-1] for link in destinations(index.read_text(encoding="utf-8"))}
        for guide in GUIDES:
            if guide not in indexed:
                failures.append(f"Manual index does not link directly to {guide}")
    source = (ROOT / "MainWindow.HelpLinks.cs").read_text(encoding="utf-8")
    for topic in TOPICS:
        if not (DOCS / topic).exists() or f'"{topic}"' not in source:
            failures.append(f"Help destination is absent from source or docs: {topic}")
    if GITHUB_DOCS not in source:
        failures.append("The native help topics no longer use the canonical GitHub documentation root")

    if failures:
        print("Help documentation validation failed:", file=sys.stderr)
        for failure in failures:
            print(" - " + failure, file=sys.stderr)
        return 1
    print(f"PASS: {len(documents)} Markdown documents, {checked} local links/anchors, four menu destinations and complete manual index.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
