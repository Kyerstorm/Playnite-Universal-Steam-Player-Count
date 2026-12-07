using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    public class UniversalSteamPlayerCountPlugin : GenericPlugin
    {
        public const string SourceName = "SteamPlayerCount";
        public const string PlayerCountControlName = "PlayerCountControl";

        // Shown in the top panel in place of a count that could not be fetched.
        private const string NoCountText = "–";

        private static readonly ILogger logger = LogManager.GetLogger();

        private readonly Lazy<PluginServices> services;
        private readonly List<WeakReference<PlayerCountControl>> themeControls = new List<WeakReference<PlayerCountControl>>();
        private CountRequester watcher;
        private MatchActions actions;
        private TopPanelItem topPanelItem;
        private TextBlock topPanelText;
        private PlayerCountResult lastResult = PlayerCountResult.None;

        public UniversalSteamPlayerCountPlugin(IPlayniteAPI api) : base(api)
        {
            SettingsViewModel = new PluginSettingsViewModel(this);
            Properties = new GenericPluginProperties { HasSettings = true };

            AddCustomElementSupport(new AddCustomElementSupportArgs
            {
                SourceName = SourceName,
                ElementList = new List<string> { PlayerCountControlName },
            });

            AddSettingsSupport(new AddSettingsSupportArgs
            {
                SourceName = SourceName,
                SettingsRoot = nameof(SettingsViewModel) + "." + nameof(PluginSettingsViewModel.Settings),
            });

            services = new Lazy<PluginServices>(() => new PluginServices(
                GetPluginUserDataPath(),
                () => SettingsViewModel.Settings.EnableNonSteamMatching,
                LogError));
        }

        public override Guid Id { get; } = Guid.Parse("aa33d12d-49ed-42b6-86eb-d96efe1ccbb3");

        // The core library reports some problems without an exception.
        private static void LogError(Exception e, string message)
        {
            if (e == null)
            {
                logger.Error(message);
            }
            else
            {
                logger.Error(e, message);
            }
        }

        public PluginSettingsViewModel SettingsViewModel { get; }

        public PluginServices Services
        {
            get { return services.Value; }
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            try
            {
                watcher = new CountRequester(
                    PlayniteApi.MainView.UIDispatcher,
                    () => Services.Counts,
                    Publish,
                    e => logger.Error(e, "Could not get the Steam player count"),
                    // Only the top panel item shows this requester's count.
                    () => SettingsViewModel.Settings.ShowTopPanelItem && CountRequester.AppWindowOnScreen(PlayniteApi));

                PlayniteApi.Database.Games.ItemCollectionChanged += OnGamesChanged;

                // Read matches.json off the UI thread before the first selection needs it.
                Task.Run(() =>
                {
                    try
                    {
                        var warm = Services;
                    }
                    catch (Exception e)
                    {
                        logger.Error(e, "Could not start Steam Player Count services");
                    }
                });
            }
            catch (Exception e)
            {
                logger.Error(e, "OnApplicationStarted failed");
            }
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            try
            {
                PlayniteApi.Database.Games.ItemCollectionChanged -= OnGamesChanged;
                if (watcher != null)
                {
                    watcher.Stop();
                }

                if (services.IsValueCreated)
                {
                    services.Value.Dispose();
                }
            }
            catch (Exception e)
            {
                logger.Error(e, "OnApplicationStopped failed");
            }
        }

        // Fires for games added by a library update or by hand, and for removed games.
        private void OnGamesChanged(object sender, ItemCollectionChangedEventArgs<Game> args)
        {
            try
            {
                var removed = args.RemovedItems == null
                    ? new List<Guid>()
                    : args.RemovedItems.Where(g => g != null).Select(g => g.Id).ToList();
                var added = args.AddedItems == null || !SettingsViewModel.Settings.AutoMatchNewGames
                    ? new List<GameInfo>()
                    : args.AddedItems.Where(g => g != null).Select(GameInfoFactory.From).ToList();
                if (removed.Count == 0 && added.Count == 0)
                {
                    return;
                }

                // Services may still have to read matches.json; keep that off the caller's thread.
                Task.Run(() =>
                {
                    try
                    {
                        // A removed game's match can never be used again.
                        foreach (var id in removed)
                        {
                            Services.Store.Remove(id);
                        }

                        Services.AutoMatcher.Enqueue(added);
                    }
                    catch (Exception e)
                    {
                        logger.Error(e, "Could not handle a library change");
                    }
                });
            }
            catch (Exception e)
            {
                logger.Error(e, "OnGamesChanged failed");
            }
        }

        public override void OnGameSelected(OnGameSelectedEventArgs args)
        {
            try
            {
                ShowInTopPanel(args.NewValue);
            }
            catch (Exception e)
            {
                logger.Error(e, "OnGameSelected failed");
            }
        }

        // Only the top panel item shows this requester's count: with the item off it asks Steam nothing.
        // A count is shown for one game, not for a multi-selection.
        private void ShowInTopPanel(IEnumerable<Game> selection)
        {
            if (watcher == null)
            {
                return;
            }

            var games = selection == null ? new List<Game>() : selection.ToList();
            var single = games.Count == 1 && games[0] != null && SettingsViewModel.Settings.ShowTopPanelItem;
            watcher.Show(single ? GameInfoFactory.From(games[0]) : null);
        }

        public override IEnumerable<TopPanelItem> GetTopPanelItems()
        {
            if (topPanelItem == null)
            {
                topPanelText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
                topPanelItem = new TopPanelItem
                {
                    Icon = topPanelText,
                    Visible = false,
                    Activated = () => SteamLinks.Open(lastResult.AppId, SettingsViewModel.Settings.ClickPage, logger),
                };
                Publish(lastResult);
            }

            yield return topPanelItem;
        }

        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            try
            {
                if (args.Name == PlayerCountControlName)
                {
                    var control = new PlayerCountControl(PlayniteApi, SettingsViewModel, () => Services.Counts, logger);
                    // Weak, so a control Playnite has dropped can be collected.
                    themeControls.Add(new WeakReference<PlayerCountControl>(control));
                    return control;
                }
            }
            catch (Exception e)
            {
                logger.Error(e, "GetGameViewControl failed");
            }

            return null;
        }

        // Menus are built once, on first use, and returned as-is every time a menu opens.
        private MatchActions Actions
        {
            get
            {
                if (actions == null)
                {
                    actions = new MatchActions(PlayniteApi, () => Services, OnMatchesChanged, logger);
                }

                return actions;
            }
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            try
            {
                return Actions.GameMenuItems;
            }
            catch (Exception e)
            {
                logger.Error(e, "GetGameMenuItems failed");
                return new List<GameMenuItem>();
            }
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            try
            {
                return Actions.MainMenuItems;
            }
            catch (Exception e)
            {
                logger.Error(e, "GetMainMenuItems failed");
                return new List<MainMenuItem>();
            }
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return SettingsViewModel;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new PluginSettingsView();
        }

        // From the settings page.
        public void SearchNotFoundAgain()
        {
            try
            {
                Actions.SearchNotFoundAgain();
            }
            catch (Exception e)
            {
                logger.Error(e, "Could not search not-found games again");
            }
        }

        // From the settings page: the folder with matches.json, in Explorer.
        public void OpenMatchesFolder()
        {
            var folder = GetPluginUserDataPath();
            try
            {
                System.IO.Directory.CreateDirectory(folder);
                System.Diagnostics.Process.Start(folder);
            }
            catch (Exception e)
            {
                logger.Error(e, "Could not open " + folder);
            }
        }

        // Called after a match was set, cleared or excluded by the user.
        public void OnMatchesChanged()
        {
            RefreshAll();
        }

        public void OnSettingsSaved()
        {
            // The top panel item may just have been turned on or off.
            try
            {
                ShowInTopPanel(PlayniteApi.MainView.SelectedGames);
            }
            catch (Exception e)
            {
                logger.Error(e, "Could not update the top panel item");
            }

            RefreshAll();
        }

        // The top panel item and every live theme element show the same data, so both re-query.
        private void RefreshAll()
        {
            if (watcher != null)
            {
                watcher.Refresh();
            }

            foreach (var weak in themeControls.ToArray())
            {
                PlayerCountControl control;
                if (weak.TryGetTarget(out control))
                {
                    control.Refresh();
                }
                else
                {
                    themeControls.Remove(weak);
                }
            }
        }

        private void Publish(PlayerCountResult result)
        {
            lastResult = result ?? PlayerCountResult.None;
            if (topPanelItem == null)
            {
                return;
            }

            // Without a count the item only stays for a failure: that is worth knowing, a game
            // that is simply not on Steam is not.
            var failed = lastResult.Status == PlayerCountStatus.Unavailable;
            var show = (lastResult.HasCount || failed) && SettingsViewModel.Settings.ShowTopPanelItem;
            if (show)
            {
                topPanelText.Text = failed
                    ? NoCountText
                    : CountFormatter.Full(lastResult.PlayerCount, CultureInfo.CurrentCulture);
                topPanelItem.Title = StatusText.For(PlayniteApi.Resources, lastResult);
                // The tooltip sentence, so a screen reader says more than a bare number.
                System.Windows.Automation.AutomationProperties.SetName(topPanelText, topPanelItem.Title);
            }

            topPanelItem.Visible = show;
        }
    }
}
