# Theme integration

Universal Steam Player Count shows its number inside the theme by default. A
theme supports it by adding one placeholder element to its game views. Without
that placeholder nothing is shown, and the user has to turn on the top panel
fallback in the extension settings.

Status: the markup below follows the same pattern Playnite themes use for other
extensions, and the worked example mirrors markup that exists in the Laylu
theme today. It has not yet been run in a theme with this extension installed.

## Names

| What | Value | Used in |
|---|---|---|
| Element host name | `SteamPlayerCount_PlayerCountControl` | `x:Name` of the `ContentControl` |
| Settings source | `SteamPlayerCount` | `{PluginSettings Plugin=...}` |
| Add-on id | `UniversalSteamPlayerCount_aa33d12d-49ed-42b6-86eb-d96efe1ccbb3` | `{PluginStatus Plugin=...}` |

## Minimal integration

Add this where the count should appear, in `Views/DetailsViewGameOverview.xaml`
and, if the theme has a Grid view side panel, `Views/GridViewGameOverview.xaml`:

```xml
<ContentControl x:Name="SteamPlayerCount_PlayerCountControl" Focusable="False" />
```

That is enough. The element collapses itself when there is no count, so it
takes no space for games that are not on Steam.

## What the element is

- A `Button`. Its content is the current player count, formatted with the
  user's thousands separator (for example `495,050`).
- In Desktop mode, clicking it opens the page the user chose in the extension
  settings: `https://steamdb.info/app/<appid>/graphs/` (the default) or
  `https://store.steampowered.com/app/<appid>/`. In Fullscreen mode it only shows the number; see
  [Fullscreen themes](#fullscreen-themes).
- Its tooltip names the Steam game the count belongs to, for example
  `495,050 playing on Steam: Dota 2`.
- It sets no colors, fonts or sizes. It picks up the theme's own `Button` style
  and inherits font properties from the `ContentControl` that hosts it.
- It is collapsed while a count is loading and whenever there is none: the game
  has no Steam match, Steam has no data for it, the network failed, or the user
  turned the theme element off.
- It updates about 0.7 seconds after the selected game changes, and then about
  every two minutes while the same game stays selected. The number is replaced
  in place; the element does not collapse in between. Nothing is refreshed
  while Playnite is minimized.

## Hiding a caption or container with it

A label or box around the element should disappear together with it. Bind the
container's visibility to the extension's `PlayerCountAvailable` flag:

```xml
<StackPanel>
    <StackPanel.Style>
        <Style TargetType="StackPanel">
            <Setter Property="Visibility" Value="Collapsed" />
            <Style.Triggers>
                <DataTrigger Binding="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountAvailable, FallbackValue=False}" Value="True">
                    <Setter Property="Visibility" Value="Visible" />
                </DataTrigger>
            </Style.Triggers>
        </Style>
    </StackPanel.Style>
    <ContentControl x:Name="SteamPlayerCount_PlayerCountControl" Focusable="False" />
    <TextBlock Text="Playing Now" />
</StackPanel>
```

`FallbackValue=False` keeps the container hidden when the extension is not
installed, so the theme works with or without it.

## Settings a theme can bind to

All through `{PluginSettings Plugin=SteamPlayerCount, Path=<name>}`:

| Path | Type | Meaning |
|---|---|---|
| `PlayerCountAvailable` | bool | A count is being shown for the selected game. Changes at runtime. |
| `PlayerCount` | int | The count as a number, `0` when there is none. Changes at runtime. |
| `PlayerCountText` | string | The count with the user's thousands separator, for example `495,050`. Empty when there is none. |
| `PlayerCountCompactText` | string | The count in short form, for example `495K` or `1.2M`. Empty when there is none. |
| `SteamName` | string | The name of the matched Steam game. Empty when the game is not matched. |
| `SteamAppId` | int | The matched Steam app id, `0` when the game is not matched. |
| `PlayerCountStatus` | string | Why there is or is not a count: `None`, `Loading`, `Available`, `NoMatch`, `NoData` or `Unavailable`. See below. |
| `PlayerCountStatusText` | string | The same as one translated sentence, for a tooltip. Empty for `None`. |
| `PlayerCountLoading` | bool | A request for the selected game is on its way. |
| `EnableThemeControl` | bool | User setting: show the count inside the theme. Default on. |
| `ShowTopPanelItem` | bool | User setting: also show the count in the top panel. Default off. |
| `EnableNonSteamMatching` | bool | User setting: match games from other libraries to Steam. Default on. |

## Showing why there is no count

The element itself stays collapsed without a count. A theme that wants to say
why can use `PlayerCountStatus`:

| Value | Meaning |
|---|---|
| `None` | No game is selected, or the theme element is turned off. |
| `Loading` | The count has been asked for and is not here yet. |
| `Available` | A count is shown. `PlayerCountAvailable` is `True`. |
| `NoMatch` | The game is not matched to a Steam game. |
| `NoData` | The game is on Steam, but Steam reports no player count for it. |
| `Unavailable` | Steam could not be reached or asked for fewer requests. |

For example, a small note when Steam could not be reached:

```xml
<TextBlock Text="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountStatusText}">
    <TextBlock.Style>
        <Style TargetType="TextBlock">
            <Setter Property="Visibility" Value="Collapsed" />
            <Style.Triggers>
                <DataTrigger Binding="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountStatus, FallbackValue=None}" Value="Unavailable">
                    <Setter Property="Visibility" Value="Visible" />
                </DataTrigger>
            </Style.Triggers>
        </Style>
    </TextBlock.Style>
</TextBlock>
```

Like the other values, the status is filled in by the element, so the element
has to be in the view. This markup has not yet been run in a theme.

## Drawing the number yourself

The element is a `Button`. A theme that wants plain text, the short form, or
the Steam name next to the number can bind to the values instead of showing the
button. The values are filled in by the element, so it still has to be in the
view; keep it collapsed:

```xml
<StackPanel>
    <StackPanel.Style>
        <Style TargetType="StackPanel">
            <Setter Property="Visibility" Value="Collapsed" />
            <Style.Triggers>
                <DataTrigger Binding="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountAvailable, FallbackValue=False}" Value="True">
                    <Setter Property="Visibility" Value="Visible" />
                </DataTrigger>
            </Style.Triggers>
        </Style>
    </StackPanel.Style>
    <!-- Fetches the count and fills the values below; not shown -->
    <ContentControl x:Name="SteamPlayerCount_PlayerCountControl" Focusable="False" Visibility="Collapsed" />
    <TextBlock Text="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountCompactText}"
               ToolTip="{PluginSettings Plugin=SteamPlayerCount, Path=SteamName}" />
    <TextBlock Text="Playing Now" />
</StackPanel>
```

This has not yet been run in a theme. It relies on the same behaviour as the
caption example above: Playnite gives a collapsed element its game.

To show something only when the extension is installed:

```xml
Visibility="{PluginStatus Plugin=UniversalSteamPlayerCount_aa33d12d-49ed-42b6-86eb-d96efe1ccbb3, Status=Installed}"
```

## Coming from "Steam News and Players Viewer"

This extension replaces the player-count half of that one. A theme that already
supports it needs two renames:

| NewsViewer | Universal Steam Player Count |
|---|---|
| `x:Name="NewsViewer_PlayersInGameViewerControl"` | `x:Name="SteamPlayerCount_PlayerCountControl"` |
| `{PluginSettings Plugin=NewsViewer, Path=PlayersCountAvailable}` | `{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountAvailable}` |

Note the flag name: `PlayersCountAvailable` there, `PlayerCountAvailable` here.

The element behaves the same way (a button that shows the number and opens
SteamDB), so no layout change is needed. The difference users see is that games
from GOG, Epic and other libraries now get a count too.

Renaming alone drops the count for anyone who has News Viewer but not this
extension. To keep them covered, support both: see the next section.

## Supporting both extensions (backwards compatible)

Keep the News Viewer block, add this extension's block next to it, and make the
News Viewer block step aside when this extension is in charge. No change to
either extension is needed; the theme decides with one extra trigger condition.

The condition reads this extension's `EnableThemeControl` setting with
`FallbackValue=False`. It is `False` when the extension is not installed and
when the user has unticked "Show the player count inside the theme". In both
cases News Viewer's count should show, so that setting doubles as the user's
toggle between the two.

| News Viewer | This extension | "Show inside the theme" | Count shown by |
|---|---|---|---|
| installed | not installed | n/a | News Viewer |
| not installed | installed | on | this extension |
| installed | installed | on | this extension |
| installed | installed | off | News Viewer |
| not installed | not installed | n/a | nothing |

News Viewer's News tab is a separate element and is unaffected in every row.

With both installed, News Viewer still requests its own count in the background
even though the theme hides it. A user who wants to avoid that can untick the
players option in News Viewer's settings; its News tab keeps working.

## Worked example: Laylu

Laylu shows a row of statistics under the game title (score, time to beat,
achievements, players). The players entry is in two files, with identical
markup:

- `theme/Views/DetailsViewGameOverview.xaml`, the block starting at the comment
  `Players online right now (News Viewer)`
- `theme/Views/GridViewGameOverview.xaml`, the same block

Keep that block and change its trigger so it steps aside when this extension
is in charge, then add this extension's block directly after it. In both files,
the players entry becomes:

```xml
<!-- Players online right now (News Viewer). Hidden when Universal Steam Player Count is in charge. -->
<StackPanel Margin="14,0,14,0">
    <StackPanel.Style>
        <Style TargetType="StackPanel">
            <Setter Property="Visibility" Value="Collapsed" />
            <Style.Triggers>
                <MultiDataTrigger>
                    <MultiDataTrigger.Conditions>
                        <Condition Binding="{PluginSettings Plugin=NewsViewer, Path=PlayersCountAvailable, FallbackValue=False}" Value="True" />
                        <!-- False when the other extension is missing or its theme element is turned off -->
                        <Condition Binding="{PluginSettings Plugin=SteamPlayerCount, Path=EnableThemeControl, FallbackValue=False}" Value="False" />
                    </MultiDataTrigger.Conditions>
                    <Setter Property="Visibility" Value="Visible" />
                </MultiDataTrigger>
            </Style.Triggers>
        </Style>
    </StackPanel.Style>
    <ContentControl x:Name="NewsViewer_PlayersInGameViewerControl" Focusable="False"
                    HorizontalAlignment="Center"
                    FontSize="{DynamicResource FontSizeLarger}" />
    <TextBlock Text="Playing Now" Style="{StaticResource LayluStatCaption}" />
</StackPanel>
<!-- Players online right now (Universal Steam Player Count); the extension draws the number -->
<StackPanel Margin="14,0,14,0">
    <StackPanel.Style>
        <Style TargetType="StackPanel">
            <Setter Property="Visibility" Value="Collapsed" />
            <Style.Triggers>
                <DataTrigger Binding="{PluginSettings Plugin=SteamPlayerCount, Path=PlayerCountAvailable, FallbackValue=False}" Value="True">
                    <Setter Property="Visibility" Value="Visible" />
                </DataTrigger>
            </Style.Triggers>
        </Style>
    </StackPanel.Style>
    <ContentControl x:Name="SteamPlayerCount_PlayerCountControl" Focusable="False"
                    HorizontalAlignment="Center"
                    FontSize="{DynamicResource FontSizeLarger}" />
    <TextBlock Text="Playing Now" Style="{StaticResource LayluStatCaption}" />
</StackPanel>
```

In the first block only the trigger changed: the single `DataTrigger` became a
`MultiDataTrigger` with one added condition. The second block is new.
`LayluStatCaption` and `FontSizeLarger` are Laylu's own resources. Laylu already
uses this `MultiDataTrigger` shape with `PluginSettings` conditions for its
trailer panel.

Then restart Playnite (themes load at startup) and check each setup:

1. **Only News Viewer installed:** a Steam game shows one "Playing Now" entry,
   as before this change.
2. **Only this extension installed:** a Steam game shows one entry; a GOG or
   Epic game that is also on Steam shows one too.
3. **Both installed:** exactly one entry, never two. A GOG or Epic game gets a
   count, which shows it comes from this extension.
4. **Both installed, "Show the player count inside the theme" unticked here:**
   still one entry for Steam games, now from News Viewer.
5. A game that is not on Steam shows no entry and leaves no gap.
6. The same holds in the Grid view side panel.
7. With both extensions disabled, the stat row has no "Playing Now" entry and
   `playnite.log` has no XAML error.

## Fullscreen themes

A Fullscreen theme hosts the element with the same name and the same bindings
as a Desktop theme:

```xml
<ContentControl x:Name="SteamPlayerCount_PlayerCountControl" Focusable="False" />
```

Put it in `Views/GameDetails.xaml`, and in `Views/Main.xaml` if the theme shows
details of the selected game on the main view.

What is different from Desktop mode:

- **Display only.** In Fullscreen the button cannot take focus and cannot be
  clicked or activated. The D-pad skips it, so it never becomes a focus stop
  whose only action opens a desktop browser. The theme does not need a focus
  style for it. `Focusable="False"` on the `ContentControl` is still worth
  keeping, so the host is not a stop either.
- **No tooltip.** Nothing hovers in Fullscreen, so the tooltip naming the Steam
  game is never seen. To show the name, bind a visible `TextBlock` to
  `SteamName` (see [Drawing the number yourself](#drawing-the-number-yourself)).
  The same goes for `PlayerCountStatusText`.
- **No top panel fallback.** Playnite has no top panel in Fullscreen, so a
  Fullscreen theme without the element shows no count at all, whatever the
  user's settings.
- **Readable at a distance.** The element inherits its font size from the
  `ContentControl`. Set it from the theme's own size resources so it matches
  the rest of the view at TV distance, for example
  `FontSize="{DynamicResource FontSize}"` if the theme defines that key.

Every copy of the element updates in Fullscreen mode; the Desktop rule about
the active view does not apply there.

This has been checked against the extension's code, not yet run in a
Fullscreen theme.

## Things to know

- The stat container starts collapsed and is made visible by the flag, while
  the element that sets the flag sits inside it. This works because Playnite
  gives the element its game even while its parent is collapsed. Laylu relies on
  exactly this with NewsViewer.
- `PlayerCountAvailable` and the other runtime values are shared by every copy
  of the element. A theme that hosts the element in several views sees the same
  values in all of them.
- In Desktop mode each copy of the element only updates while the view it was
  created in is the active one, so a hidden view does not make requests.
- Fullscreen themes host the element with the same `x:Name`; see
  [Fullscreen themes](#fullscreen-themes).
- The element is a `Button`, so it follows the theme's button style. A theme
  that wants the number to look like plain text should style buttons inside
  that `ContentControl` accordingly, or draw the number itself (see above).
