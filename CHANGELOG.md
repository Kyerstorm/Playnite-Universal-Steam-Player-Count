# Changelog

## 2.0.0 (2026-12-07)

- Games from other libraries are searched in the Steam store of the country
  set in Windows ("Country or region") instead of always the US store, so games
  sold only in your country are found. Names are still compared in English.
  Games that were not found before are searched once more.
- New setting: choose what clicking the count opens, the SteamDB player charts
  (as before) or the game's Steam store page.
- The settings page is grouped into "Where the count shows", "Matching" and
  "Maintenance", with a line of help under each option. Turning off the count
  inside the theme turns on the top panel item, so the count stays visible.
- Two buttons in the settings: "Search not-found games again", and "Open the
  matches folder" to find matches.json, for example to copy it to another
  computer.
- In Fullscreen mode the count is display only: it is no longer a stop for the
  controller and does not open a browser. Theme authors: see the new Fullscreen
  section in [docs/theme-integration.md](docs/theme-integration.md).
- Accessibility: screen readers announce the count with its Steam game, in the
  theme and in the top panel. In the review window the filter box and every
  button have an Alt shortcut.
- With the top panel item off, the extension no longer searches Steam for it
  on every selection.
- The "Match to Steam game" dialog waits at most 8 seconds for Steam instead
  of freezing Playnite while Steam is slow.
- matches.json is no longer set aside as damaged when it is only locked for a
  moment (antivirus, a sync tool) or was written by a newer version.
- Fixed a theme element that Playnite had replaced sometimes showing the count
  of a game selected earlier.
- The extension identifies itself to Steam with its real version.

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
