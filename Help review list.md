# Help: list for review (29 Nov 2026)

The Tools Reference pages are in `K:\andrew\Development\RowlandSoftware\Website\ClipX2` (help<tag>.html, 75 of them). Where I wasn't sure of something, the page has a `<!-- REVIEW: … -->` comment (search for REVIEW).

## 1. Long texts in ClipX that could move into Help

Each one's detail is already in the help page named; the proposed text is what would stay in ClipX.

| Where in ClipX | Now | Proposed text in ClipX | Detail now in |
|---|---|---|---|
| Settings › General, under Import/Export (`labelExportNote`, 523 characters) | Export…, Export PowerButtons…, Import…, .pref from ClipX 1…, LanguageTool key… | "Export saves your settings in a file; Import replaces them with a file's. A LanguageTool key must be entered again on another computer." | about.php#settings |
| Alphabetic sort panel note (`labelNote`, 144) | Sorts the selected lines… indents and runs of spaces don't count; blank lines go. | "Sorts the selected lines, or all. Blank lines go." | helpsoALP |
| Numeric sort panel note (`labelNote`, 162) | By the number each line starts with; lines without one go after… | "Lines without a number go after, alphabetically. Blank lines go." | helpsoNUM |
| Indent panel note (`labelNote`, 133) | Works on the selected lines… Unindent takes one level off… | "Blank lines aren't indented." | helpfoIND |
| Remove extra lines panel note (`labelNote`, 120) | A blank line is empty or only white space… | "Blank lines may hold spaces or tabs." | helpfoREM |
| Alphabetic sort, Chicago tooltip (200) | …A word alone first, then followed by a parenthesis, a comma, a number, letters… | "Letters up to the first comma or parenthesis, then again: New, Thomas before Newark" | helpsoALP |
| Smart sort, Stop at a comma tooltip (208) | …Unless text in brackets is ignored, an opening parenthesis does too… | "Inverted headings: Bath; Bath, Order of the; Bath bun" | helpsoSMA |
| Smart sort, Initialisms tooltip (223) | …ClipX judges by whether the letters can be said as syllables | "BBC before Bach; NATO, NASA sort as words" | helpsoSMA |
| Smart sort, Ignore text in brackets tooltip (136) | …Off: its words count as any others (NISO) | "high (light-headed) sorts as high" | helpsoSMA |
| Both sorts, Case sensitive tooltip (137/139) | …Off: case is ignored (Apple before apple only when otherwise the same) | "Capitals first, as two alphabets: Zebra before apple" | helpsoALP, helpsoSMA |
| Both sorts, Delete duplicates tooltip (109) | …(indents and runs of spaces aside; capitals count): the first stays | "Repeated lines go; the first stays" | helpsoALP, helpsoSMA |
| Personal dictionary page tooltips (114–136) | Show only known words / Count in every language / other forms | Leave for now | Not yet: needs a Personal dictionary section in about.html |

Keep: Find and Replace's own Help button (the box beside the panel). The web page has the same tables, but the box works without the internet, so it's the local fallback.

Done 29 Nov: all but the Personal dictionary row. The Settings label keeps its designed size (580 × 112), so there's now space under it to close up in the designer.

## 2. Tooltip mistakes I noticed (fixed 29 Nov)

- Spelling (chSPE): "(Ctrl-H)". Spelling's key is F7; Ctrl+H is Find and Replace.
- List sort (soKEY): "comma-sepated".
- Check Punctuation (chPNC): "umatched".
- UPPER CASE (ccUPP): "Upper Case - all letters to capitals" doesn't match the others' style ("To lower case").

## 3. Pages to check

These were written from ClipX 1's Tools Reference, and I couldn't confirm the details in ClipX2:
- Initial Caps (ccINC): capitals after Mc and o'.
- Sentence case (ccSEN): the rules for where a sentence starts.
- Spaces to tabs (foS2T): two or more spaces, or every space?
- Remove extra lines (foREM): the option names ("Single", "Multiple").
- Paragraph (foPAR): which lines it won't join.
- Punctuation (chPNC): what ClipX2 shows for unmatched brackets, and where the file extensions and web domains settings now are.
- Curly quotes (edCRL): ClipX 1 had a topic "The s' Problem" (plural possessives). Bring it back?

Pages that are long on purpose, for you to extend: Smart sort (your summary of Hart's would fit), Punctuation, Find and Replace, Spelling and Grammar.

Pages that are stubs: most Styles tools, Style advice (chStyle), Plain or rich text (clipxMOD).

## 4. Notes

- Search (edSRC) and Spelling & Grammar (chGRA) have no pages of their own: help.php shows Find and Replace's and Spelling's. If you write helpedSRC.html or helpchGRA.html, that page is used instead.
- about.php / about.html: a stub for general help (Getting started, the window, tools, plain and rich text, PowerButtons, Settings, keys). Getting started and Settings › Export and import have text; the rest says "To be written".
- The left column is `leftnav.html`, shown on every page (and across the top on narrow screens).
- `help0.html`, `home.html` and `index.php` are still the GoggleboxTech copies.
