using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using Playnite.SDK;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    public partial class PlayerCountControl : PluginUserControl, INotifyPropertyChanged
    {
        private readonly IPlayniteAPI api;
        private readonly PluginSettingsViewModel settings;
        private readonly ILogger logger;
        private readonly CountRequester requester;
        private readonly DesktopView viewAtCreation;
        private int appId;
        private string playerCountText = string.Empty;
        private string statusText = string.Empty;
        private Visibility controlVisibility = Visibility.Collapsed;

        public PlayerCountControl(IPlayniteAPI api, PluginSettingsViewModel settings, Func<PlayerCountService> service, ILogger logger)
        {
            InitializeComponent();
            this.api = api;
            this.settings = settings;
            this.logger = logger;
            if (api.ApplicationInfo.Mode == ApplicationMode.Desktop)
            {
                viewAtCreation = api.MainView.ActiveDesktopView;
            }

            // Fullscreen is driven by a controller: a focus stop whose only action opens a desktop
            // browser would pull the user out of it. There the element only shows the number.
            IsInteractive = api.ApplicationInfo.Mode == ApplicationMode.Desktop;
            Focusable = IsInteractive;

            OpenSteamDbCommand = new RelayCommand(() => SteamLinks.Open(appId, settings.Settings.ClickPage, logger));
            DataContext = this;

            requester = new CountRequester(
                Dispatcher,
                service,
                Show,
                e => logger.Error(e, "Could not get the Steam player count"),
                () => settings.Settings.EnableThemeControl && InActiveView() && CountRequester.AppWindowOnScreen(api));

            // A running refresh timer keeps a control alive after Playnite drops it, and it would
            // go on publishing an old game's count. Only a control on screen asks Steam.
            Unloaded += (s, e) => requester.Stop();
            Loaded += (s, e) =>
            {
                // A first load comes before Playnite sets the game; that is not a reason to clear the count.
                if (GameContext != null)
                {
                    Refresh();
                }
            };
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public RelayCommand OpenSteamDbCommand { get; }

        // False in Fullscreen mode: the button cannot take focus or be clicked.
        public bool IsInteractive { get; }

        public string PlayerCountText
        {
            get { return playerCountText; }
            set
            {
                playerCountText = value;
                RaisePropertyChanged(nameof(PlayerCountText));
            }
        }

        // The button's tooltip: the count with the Steam game's name.
        public string StatusText
        {
            get { return statusText; }
            set
            {
                statusText = value;
                RaisePropertyChanged(nameof(StatusText));
            }
        }

        public Visibility ControlVisibility
        {
            get { return controlVisibility; }
            set
            {
                controlVisibility = value;
                RaisePropertyChanged(nameof(ControlVisibility));
            }
        }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            try
            {
                // GameContextChanged also fires for controls in views that are not on screen.
                if (!InActiveView())
                {
                    requester.Stop();
                    return;
                }

                requester.Show(newContext == null || !settings.Settings.EnableThemeControl ? null : GameInfoFactory.From(newContext));
            }
            catch (Exception e)
            {
                logger.Error(e, "GameContextChanged failed");
            }
        }

        // Re-runs the request for the current game, for example after a manual match or a settings change.
        public void Refresh()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(Refresh));
                return;
            }

            GameContextChanged(GameContext, GameContext);
        }

        // In Desktop mode each view has its own copy of the element; only the active view's copy works.
        private bool InActiveView()
        {
            return api.ApplicationInfo.Mode != ApplicationMode.Desktop || viewAtCreation == api.MainView.ActiveDesktopView;
        }

        private void Show(PlayerCountResult result)
        {
            appId = result.HasCount ? result.AppId : 0;
            PlayerCountText = result.HasCount ? CountFormatter.Full(result.PlayerCount, CultureInfo.CurrentCulture) : string.Empty;
            StatusText = UniversalSteamPlayerCount.StatusText.For(api.Resources, result);
            ControlVisibility = result.HasCount ? Visibility.Visible : Visibility.Collapsed;
            settings.Settings.ShowCount(result, StatusText);
        }

        private void RaisePropertyChanged(string name)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(name));
            }
        }
    }
}
