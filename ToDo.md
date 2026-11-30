# ClipX2: to do

The open items from `ClipX2 checklist.md` (done items left out). Items for later that cover the whole program, not one tool. Tool-specific lists are separate
(e.g. `Spelling UI checklist.md`).

## Text for translation

- [ ] Move every tool's name (now the button's Text) and description (now its ToolTipText) into
  string resource files, one per language (`Strings.resx`, `Strings.fr.resx`, `Strings.de.resx`…:
  separate files are easiest to hand to translators). Look them up by the tool's Tag (ClipX 1's
  token, e.g. `ccUPP`) and the current language: `ccUPP.Name`, `ccUPP.Description`. The hover help
  (`SidePanelHost`) and PowerButtons then read from there. Do this once the tooltip texts are
  written; until then keep entering them in the designer
- [ ] Other UI text (panel labels, messages) to the same files
- [ ] Tags so far: ccUPP ccLOW ccREV ccINC ccTIT ccSEN ccCAP chSPE chPNC (from ClipX 1's
  `MainToolHandler`). Untagged: toolStripButton3–7 (placeholders), Done

## Tools and options

- [ ] Tools with options show them in the side panel; **right-click on a tool skips the options and
  runs it with the last-used settings** (as ClipX 1)
- [ ] Each tool's last-used options are kept in its own section of `AppSettings`

## Settings

- [ ] Settings/Options dialog
- [ ] Download dictionaries (placeholder now: "More languages…" in the spelling panel explains how to
  add Hunspell files by hand to `%AppData%\ClipX2\Dictionaries`, and opens that folder)

## International

- [ ] After ClipX 1 parity: make Check Punctuation's rules settings per language (French space before
  ! ? ; :, national quotation marks, Spanish ¡ ¿ pairing, etc.)
  

## Conversion
  
- [ ] Rich text's font for converted plain text: the proportional display font (Options, Display); a separate setting?

### Word-processor round trip (styles)

- [ ] ClipX shows its own Heading N look, not the source's: show the source style's look when a level is set?
- [ ] Separator's outline level: Sample.odt gives it outline level 2, but Writer's RTF doesn't say so (no \outlinelevel), so ClipX shows "Normal"
- [ ] Style box shows only heading levels (the Separator shows "Normal"): show the source's style names instead?
- [ ] Test the styled HTML from the app in Word: new document and The Picnic
- [ ] Help / tips for Word users: keep Word open until ClipX has read the text (closing Word drops its RTF from the clipboard); paste with Keep Source Formatting (the option can be made the default); styles come through even in a new document
- [ ] Word: character shading (\chcbpat, e.g. "Kate") comes back as a highlight
- [ ] Heading level with no style at that level in the source (Word's RTF has only the styles used): Heading 4 became Text body + Strong Emphasis + outline level. Name Word's / Writer's built-in "heading N" anyway? (The HTML now does: a plain hN.) Do the same in the RTF?
- [ ] Word RTF with tables or pictures: ClipX's reader turns tables into tabs and leaves pictures out (RichEdit kept them). Use RichEdit's reader when there are tables/pictures?
- [ ] Comments (Writer's annotations) and bookmarks: lost; carry them?
- [ ] Does the code for export to RTF & HTML do specific fixes e.g. to 'Body Text' because of testing with The Picnic?

## Grammar (LanguageTool)

- [ ] Grammar: Change All for grammar issues? Undo of Ignore Rule (a list of ignored rules in Options)
- [ ] Grammar re-check of a paragraph after the user's own edits in the editor (now: re-sent at the next F7, only changed paragraphs)
- [ ] Ignored rules: show each rule's message or description, not just its id
- [ ] Ellipsis rule: no space before a trailing-off ellipsis, spaces round an omission — check LanguageTool's rule id when it next appears; possibly a ClipX punctuation rule (Check Punctuation, parametrised)

## Options dialog (ClipX 1's dlgPreferences)

- [ ] Options button image (text for now)
- [ ] Not carried over: Extensions page (file extensions, TLD list), Updates page, tips at startup, sounds, Help button
- [ ] Dictionary downloads: check a downloaded dictionary loads before listing it; perhaps an -ize English (SCOWL) as a second source
- [ ] Import/Export - ClipX 1 import compatibility; import from registry on first use (?)

## Lists

- [ ] Typed lists in rich text: hanging indent so wrapped lines line up
- [ ] Settings: import of ClipX 1's .pref (XML) — keys already match for lists

## Format
- [ ] Rich text: indenting by paragraph indents rather than typed tabs/spaces
- [ ] Tab key: RichTextBox doesn't accept it (AcceptsTab?); ClipX 1 used Ctrl+I for a tab, now italics; choose a key

## Find & Replace (edREP, Ctrl+H or Alt+F; side panel)
- [ ] User to try it in ClipX (layout, the help beside the panel, all three modes: not yet seen on screen)
- [ ] Wildcard: a selection within a line fills Find with its wildcard characters escaped (\? \*), so it is found as it is; check in use
- [ ] Perhaps: a list of Find All's results (ClipX 1's Search Results); a toolbar button for edREP

## Edit
- [ ] User to try Ctrl+W in ClipX
- [ ] User to try mouse selection: drag past the start of a line and out of the window; drag to the very end; the option on and off
- [ ] User to try Export PowerButtons, then import it both ways (Settings: replaces; right-click beside the buttons: adds)
- [ ] User to try the editor's Undo with option changes (e.g. Find and Replace), and Undo delete
- [ ] Icons for the combined buttons: icons\fvTSS.svg, icons\fvRML.svg (until then they show "Tr 1sp" and "No •#")
- [ ] Clear %AppData%\ClipX2\usage.json before real use (testing counts would take Favourites places)

## Statistics (chSTAT)
- [ ] Hyphenation for word wrap (patterns are there: `Hyphenator.Breaks(word, forPrint: true)`)

## Tool handling (ClipX 1's MainToolHandler)
- [ ] Usage upload (ask first, like grammar); a view of the statistics

## Styles (new in ClipX2)
- [ ] Icons for the Styles buttons (text and drawn stand-ins for now)

## Pasting
- [ ] Should not embed files, but extract text if possible
- [ ] Vet pastes to block images etc.

## What do you want to do?
- [ ] Synonyms in other languages, with the translations
- [ ] Perhaps: note searches that find nothing (locally, or with usage statistics if the user agrees) to improve the synonyms
- [ ] Perhaps: suggest help topics as well as tools, once there is help

## PowerButtons (23 Nov 2026)
- [ ] User to try it on screen: dragging (palette → timeline, re-order, off), the panel's left edge, the icon editor's mouse drawing, Alt+1…9
- [ ] Check Punctuation's options (PunctuationOptions) in PowerButtons once they are shown anywhere
- [ ] Translation: the editor's and icon editor's texts to the string resources with the rest

### First fixes after trying it (23 Nov 2026)
- [ ] User to try on screen: the Go button, the close questions, the icon editor's greyed tools
- [ ] Changing tool (another toolbar button) while an Ask waits still stops the run without asking

### More requests (23 Nov 2026)
- [ ] ClipX 1 can read the tool settings and fonts of a .pref from ClipX2, but not its PowerButtons (ClipX2 keeps them in its own form)

## To Do
- [ ] Help
- [ ] Updates
- [ ] About...
- [ ] Style tool
- [ ] Upload usage
- [ ] SVG icons
- [ ] Resize toolbars and switch from single to 2-tier mode and vv.
- [ ] Control Icons
- [ ] Favourites
- [ ] Install Segoe Fluent Icons font
- [ ] Code signing

### Icon editor layout (24 Nov 2026)
- [ ] Note: the editor, icon editor and character picker are built in code, so they can't be adjusted in the Visual Studio designer; new forms should be designer forms where possible

### Deeper bullets all • after rich text from the clipboard (26 Nov 2026)
- [ ] Also lost by the editor's RTF reader, not put back (the source's own characters are gone by then): a custom first-level bullet (– comes back •), a nested lettered level's ")" (a) comes back a.)

### Undo and Redo (26 Nov 2026)
- [ ] Known limit: the finer history from before a switch isn't kept (Undo goes back to just before the switch, then to just before the one before), and Redo over a switch gives the text as it was just after it (edits undone after the switch can't be redone)

### Sorting: design notes (26 Nov 2026, nothing built yet; Andrew to summarise Hart's)
- [ ] One Sort with an options side panel and presets (Index, Name list, Bibliography…) rather than separate Alphabetic and Smart; right-click = last settings. Oracle Style Guide (word by word, NISO TR03-1999) as one preset: space first; hyphen, dash, slash as a space; . , ; : ( ) [ ] < > { } ' " ! ? ignored; symbols, then numerals by value, then letters; case equal
- [ ] Options so far: word by word / letter by letter; numbers by value / as decimals (after a point, digit by digit: Dewey) / as text; case: ignore (capitals first in an exact tie) or case-sensitive (capitals before all small letters: Zebra before apple); runs of spaces count as one (in the comparison only); ignore bracketed text in the comparison (Henry · Henry (of France), archbishop of Reims · Henry, chaplain); Mc = Mac, St = Saint (order only)
- [ ] Text-changing conversions for indexes (reverse names: Andrew Rowland → Rowland, Andrew; articles after: Beatles, The) possibly a separate tool from sorting. Hard cases to decide: particles (de la Mare, van Gogh), suffixes (Jr, III), titles, compound surnames, lines already reversed, single names

### Letter by letter: Strict and Chicago (27 Nov 2026)
- [ ] On screen: try Strict and Chicago in the panel and from a PowerButton

### Smart sort (27 Nov 2026)
- [ ] Known differences from TR03's examples, needing a person's judgement: 007 James Bond (TR03 puts it before 1; ClipX reads 007 as 7); 5.000 kilomètres as five thousand (ClipX: a decimal point; waits for internationalisation: the language's decimal and thousands marks); Roman numerals by value; cross-references ("see …") not part of the heading; Hart's titles ignored in names (Meynell, Dr A. before Meynell, Alice)
- [ ] On screen: try the styles on a real index; check the panel fits your window

### Typed lists: initials aren't letters (27 Nov 2026)
- [ ] Known limit: names that do count on (A. Smith, B. Jones, C. Brown) still become a list

### Smart sort: initialisms said as letters (27 Nov 2026)
- [ ] Known limits: JPEG (jay-peg) and others said partly as letters come out as letters; ASAP and SQL are said both ways (ASAP as a word, SQL as letters). An exceptions list the user can edit, like the personal dictionary, would settle such cases

### Options: Personal dictionary page (27 Nov 2026)
- [ ] On screen: try it, and decide whether to prune the words the dictionary now has

### Icons from SVG (28 Nov 2026)
- [ ] Not yet: clpREF.svg isn't in icons (Refresh keeps its text ↻); Undo, Redo tagged clpUndo, clpRedo (their SVGs will be used once they show pictures); stCLR, stIIN, stDIN and clpHelp have SVGs but their buttons show text (DisplayStyle Text): switch them to Image to use the SVGs
- [ ] Close_active and Close_inactive draw their crosses with a font glyph (Segoe Fluent Icons, U+EF2C), which Windows 10 lacks: in Inkscape, Path > Object to Path makes them shapes that need no font

### Icon quality (28 Nov 2026)
- [ ] On a 200 % display the window is still enlarged by Windows as a picture (ApplicationHighDpiMode DpiUnaware in ClipX2.csproj), which softens icons and text alike. Sharp at 200 % needs PerMonitorV2, with ApplyIcons(DeviceDpi / 96) at start and on DpiChanged, and a check of every form's layout at 125 %, 150 %, 175 % and 200 % (the in-between ones show rounding problems that 200 % hides). Deferred by Andrew, 28 Nov
