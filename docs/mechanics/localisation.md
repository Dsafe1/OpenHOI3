# The localisation tables

Read from `reversing/findings/FINDINGS-localisation.md` (2026-11-19, and section 5 on 2026-11-30). Figures marked [exe]
are hard-coded in the original; [install] come from the install's files. Built in `Content/CLocalisation` and
`Content/CTableBuffer`. Until 2026-11-30 the tables were read in English alone, line by line, and the settings'
language was read and used by nothing.

## 1. The language

**The settings' `gui` `language` chooses it, once a run** [exe]: `l_english`, `l_french`, `l_german`, `l_polish`,
`l_spanish`, `l_italian`, `l_swedish`, `l_czech`, `l_hungarian`, `l_dutch`, `l_portugese` - so spelled -,
`l_russian` and `l_finnish`, numbered 1 to 13. **Any other word is English**, the original's reader leaving its
default; a word is matched as written, small letters and all (`CLocalisation.LanguageOf`).

- The tables are read as the run starts and kept (`Main._language`, from the settings the run began with): a
  settings file changed while the engine runs is a new language at the next start, as in the original, which reads
  its tables once in its `WinMain`.
- **No screen chooses a language.** The original's settings window has none either; `has_set_language` is read and
  written back as it stood (`settings.md`, section 1).
- **What there is to read** [install]: the base game's and Their Finest Hour's tables are near whole in French, German
  and Spanish, half in Italian, a few hundred lines in Polish, Swedish, Czech, Dutch and Finnish, none to speak of in
  the rest. BlackICE's are in English alone, so in any other language its keys have no text (section 3).
- The engine's own words - a line of ours in the chat, a report in the log - stay English; a control of ours takes its
  words from the mod's tables like the original's (`interface.md`).

## 2. How a table is read

**Every table is read as one text** [exe]: the files in the order they are listed - every name over all the layers
once, sorted by byte with case - each followed by a line break where it does not end in one; an enhanced game's own
tables in `localisation/openhoi/` after them. Then the text is cut as the original's parser cuts it:

- **A key is everything from a line's start to the first semicolon after it** - wherever that is, on a later line
  too - and is never trimmed.
- **The language's text is the line's field of its number**, the key's being nought: from after the semicolon before
  it to the next semicolon, **wherever that is**.
- **Keys and texts are two lists, paired by their places.** A line that has no semicolon, or that ends before its
  language's field, makes a key and no text, so **every key after it takes the text of a line before**, to the end of
  all the tables.
- A line whose key begins with `#` is a comment: no key, though it takes its place in the pairing like any line.
- The reading stops after the line whose last semicolon is the text's last.
- A table writes a line break as a backslash and an `n`; it becomes one as the text is copied.

## 3. Which text stands

**The first non-empty text a key is given stands** [exe]; a later line of a key that already has one is dropped,
which the original logs as a duplicate and this engine reports with both places. A line that gives its key no text
leaves it to a later one, which the original logs as an empty key; in English each is reported, in another language
one line says how many - a table filled in English alone is the ordinary case there. **Keys are matched case and
all.** **A key no table gives text shows as itself** - its name, as the original shows it (the user's word,
2026-11-30); so BlackICE in another language shows its keys.

## 4. A game whose text is Chinese

**A table of such a game is read as any game's** (sections 1 to 3): its texts are held as their bytes, a character a
byte, as the original holds them, and nothing here knows them for Chinese. A unit named from `DIVISION_NAME` has that
text's bytes for its name, a save writes them as they are and the install's Lua is handed them: the game of a
Chinese translation is, byte for byte, the game the original would hold. **Only what draws a text reads two of its
bytes as one character** (`interface.md`, section 6, *Text of another character set*; `docs/compatibility.md`, entry
47).

Built 2026-12-05 for a translation of BlackICE 12 - 130 tables, 82,000 lines, its Chinese in the English column
alone. It was built three ways that day. First a table's texts were made their characters as they were read, which
carried characters into the game's state: into a save, into the game sent between machines, into the names two
games are set beside each other by - each of which then wanted its own way back to bytes, and one of which was found
only by a check that happened to look. Then, on the user's word - "we are only saving the bytes exactly as is, then
we apply the font to the bytes" - as it is now.

What holding bytes means in a table:

- No byte of a Chinese character is a semicolon, so a table is cut into its fields as ever.
- **A written line break**, a backslash and an n, is looked for among the bytes, and a Chinese character whose second
  byte is a backslash would give one where an n follows it. GB2312's characters have no second byte below 0xA1, and
  the translation read has no such character among 1,083,000; a table of GBK's rarer characters might.
- **A table saved as UTF-8** is read as bytes, as the original reads it, and its texts show as rows of accented
  letters: one of the translation's 130 is so, here as in the original.

**Over the mod it translates** (2026-12-05: BlackICE 12.0.3 with the translation in front of it, as its
`dependencies` line asks). The translation names every table of the mod's again with `A_` before it - 129 of its 130
are names the mod has not - so that by section 3's rule, each table's name once in byte order and a key's first text
standing, its tables are read before the mod's: the same reading of the original's rule as ours, from the other
side. Of the 61,032 keys it has in Chinese, **60,565 have its Chinese text**; 438 have an earlier, untranslated row
of the translation's own, and 29 the English of the mod's `00_historia_events.csv`, the one table whose name sorts
before `A_`. Which row stands was worked out apart from the loader for every key and is the loader's. The mod's 6,668
keys the translation does not give are in English.

## What looks wrong and is built so

- **A language's field not closed on its line runs on into the next**, its line break and the next line's key with
  it. Their Finest Hour's own tables have 128 such lines in Spanish, 129 in Italian and more in each language after;
  none in English, French, German or Polish. Reported for each line. `docs/enhanced.md`.
- **A line with no semicolon, or one ending before its language's field, shifts every text after it** onto the key
  before. A blank line is one. No line of Their Finest Hour's or BlackICE's tables has none and none is blank, but a
  mod's table may, and the original then shows every later key with its neighbour's text. Reported for each line, and
  counted (`CLocalisation.Shifts`). `docs/enhanced.md`.

## Not established

- ~~**What a key with no text shows.**~~ Its name, in the original as here - the user's word, 2026-11-30, from the
  running original. The reading had pointed to nothing; where the name comes from was not read.
- **How the original draws a language not written in Windows-1252** - Polish, Czech, Hungarian and Russian are read
  as bytes like the others, and drawn here as Windows-1252. Chinese is drawn since 2026-12-05 (section 4;
  `interface.md`, section 6), by what a translation's files hold and not by a reading of the executable that plays
  it.
- **How a patched original pairs bytes, and where it breaks a line**: `interface.md`'s walk and its breaks are ours.

## Checked

- **English reads as it did, key for key**: the whole of Their Finest Hour's tables and BlackICE's, set beside the
  reader before (2026-11-30); German the same for Their Finest Hour. In Spanish the 128 run-on lines differ, as the
  original's reading has them.
- The lobby in German on a screenshot of the client (`l_german` in a scratch player folder): "Der Weg in den Krieg",
  "Österreich", "Türkei", "Zurück".
- `LocalisationTests`: the field by its number, the run-on, the shift, the settings' words.
