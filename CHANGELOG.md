# Changelog

## Unreleased

- Games from other libraries are searched in the Steam store of your Windows
  region instead of always the US store, so games sold only in your region are
  found. Names are still compared in English. Games that were not found before
  are searched once more.
- The settings page is grouped into "Where the count shows" and "Matching",
  with a line of help under each option. Turning off the count inside the theme
  turns on the top panel item, so the count stays visible.
- Two buttons in the settings: "Search not-found games again", and "Open the
  matches folder" to find matches.json, for example to copy it to another
  computer.
- New setting: choose what clicking the count opens, the SteamDB player charts
  (as before) or the game's Steam store page.
- In Fullscreen mode the count is display only: it is no longer a stop for the
  controller and does not open a browser. Theme authors: see the new Fullscreen
  section in [docs/theme-integration.md](docs/theme-integration.md).

## 1.1.0 (2026-10-13)

- More games from other libraries get a count. When no Steam game has the exact
  name, a looser comparison is tried that ignores accents, a release year in
  brackets, edition suffixes and roman numerals. Games that were not found
  before are searched once more.
- New window, Main menu > Extensions > Steam Player Count > Review Steam
  matches, that lists how every game is matched and lets you correct it.
- "Match to Steam game" with several games selected asks for each in turn.
- The count is refreshed about every two minutes while the same game stays
  selected.
- The count has a tooltip naming the Steam game. The top panel item shows a
  dash when Steam cannot be reached.
- New setting, off by default, to match newly added games in the background.
- The saved match of a game is removed when the game is removed from the
  library.
- For theme authors: the count as a number, as text and in short form
  ("495K"), the Steam name and app id, and a status that says why there is no
  count. See [docs/theme-integration.md](docs/theme-integration.md).
- Cancelling the settings dialog no longer hides the count until the next
  selection.
- Spanish, German and French translations. They are machine translations and
  have not been checked by a native speaker.

## 1.0.0 (2026-10-05)

- First release.
