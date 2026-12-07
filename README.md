# Universal Steam Player Count

[![downloads](https://img.shields.io/github/downloads/Kyerstorm/Playnite-Universal-Steam-Player-Count/total?label=downloads&color=brightgreen)](https://github.com/Kyerstorm/Playnite-Universal-Steam-Player-Count/releases)
[![release](https://img.shields.io/github/release-date/Kyerstorm/Playnite-Universal-Steam-Player-Count?label=release&color=brightgreen)](https://github.com/Kyerstorm/Playnite-Universal-Steam-Player-Count/releases/latest)
[![last commit](https://img.shields.io/github/last-commit/Kyerstorm/Playnite-Universal-Steam-Player-Count?label=last%20commit&color=brightgreen)](https://github.com/Kyerstorm/Playnite-Universal-Steam-Player-Count/commits/main)
[![license](https://img.shields.io/github/license/Kyerstorm/Playnite-Universal-Steam-Player-Count?label=license&color=brightgreen)](LICENSE)

> [!NOTE]
> **AI disclaimer:** This extension was written with the help of AI, and I am not completely
> confident in it yet. I have reviewed everything, and to my knowledge it is fine. I will keep
> refining it as I find issues or they are reported. You can treat it as human-reviewed.

A Playnite extension that shows how many people are playing the selected game on
Steam right now. It works for Steam games and for games from other libraries
(GOG, Epic and so on) that also exist on Steam.

It is a successor to the player-count part of darklinkpower's
"Steam News and Players Viewer".

## Where the count appears

- **Inside the theme (default):** a theme that supports the extension places
  the count in its game views. Click it to open the game's SteamDB charts, or its Steam store page if
  you choose that in the extension settings.
  A theme without support shows nothing; see
  [docs/theme-integration.md](docs/theme-integration.md) to add it.
- **Top panel (off by default):** turn on "Show the player count in the
  top panel" in the extension settings if your theme does not support the
  extension. It works on any theme. When Steam cannot be reached it shows a
  dash, with the reason in its tooltip.

- **Fullscreen mode:** a Fullscreen theme that supports the extension shows
  the count too. There it is display only: the controller does not stop on it
  and it opens nothing.

Hover over the count to see which Steam game it belongs to. The count is
refreshed about every two minutes while the same game stays selected and
Playnite is not minimized.

## How a non-Steam game is matched

In order, the first that applies:

1. A match you chose by hand.
2. A Steam store or community link in the game's links.
3. A saved earlier search result.
4. A search of the Steam store by name, in the store of the country set in
   Windows (Settings > Time & language > Language & region > Country or
   region), with English names. An exact name match is accepted if
   exactly one Steam game has that name. If no Steam game has the exact name,
   a looser comparison is tried that ignores accents ("Pokémon"), a release
   year in brackets ("Tomb Raider (2013)"), edition suffixes ("Game of the Year
   Edition", "Director's Cut") and roman numerals ("II" and "2"). It is also
   only accepted when exactly one Steam game fits.

Right-click a game and open **Steam Player Count** to:

- **Match to Steam game…** pick the Steam game yourself. With several games
  selected you are asked for each in turn; cancelling stops there.
- **Mark as not on Steam** stop matching this game.
- **Reset Steam match** forget the match and search again.

**Main menu > Extensions > Steam Player Count > Match unmatched games** matches
the whole library in one pass.

**Main menu > Extensions > Steam Player Count > Review Steam matches…** lists
every game from another library with how it was matched (chosen by you, Steam
link, same name, similar name, not found, not searched yet) and the Steam game
it points to. It starts with the games worth a look: those not found, not
searched yet, or matched by a similar name only. Select one or more rows and
use the buttons to match, mark as not on Steam, or reset. Every button and the
filter box have an Alt shortcut (the underlined letter), and screen readers
announce the count with the name of its Steam game.

The extension settings have two maintenance buttons: **Search not-found games
again** forgets every "not found" result and searches those games once more,
and **Open the matches folder** opens the folder with `matches.json`, for
example to copy it to another computer.

A game is normally matched the first time you select it. Turn on "Match newly
added games to Steam in the background" in the extension settings to have new
games matched as they are added, so their count is there on the first click.
It is off by default. It searches one game at a time and stops for the session
if Steam asks for fewer requests or cannot be reached; the remaining games are
matched when you select them.

When a game is removed from the library, its saved match is removed too.

## For theme authors

Full guide, with a worked example: [docs/theme-integration.md](docs/theme-integration.md).

```xml
<ContentControl x:Name="SteamPlayerCount_PlayerCountControl" />
```

The control is a `Button` whose content is the formatted count. It is collapsed
when there is no count. Settings available for bindings:

```xml
{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountAvailable}
{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountText}
{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountCompactText}
{PluginSettings Plugin=SteamPlayerCount, Path=SteamName}
```

`PlayerCountText` is `495,050`, `PlayerCountCompactText` is `495K`. A theme can
use these to draw the number itself instead of showing the button.

## Data

Matches are stored in `matches.json` in the extension's data folder. No Steam
account or API key is used.

## Languages

English, plus Spanish, German and French. The three translations are machine
translations and have not been checked by a native speaker; corrections are
welcome. The files are in `src/UniversalSteamPlayerCount/Localization`.

## Changes

See [CHANGELOG.md](CHANGELOG.md).

## Building

```powershell
dotnet test tests/SteamPlayerCount.Tests
dotnet build UniversalSteamPlayerCount.sln -c Release
```
