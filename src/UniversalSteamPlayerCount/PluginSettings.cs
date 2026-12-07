using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Playnite.SDK;
using Playnite.SDK.Data;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    // ObservableObject lives in System.Collections.Generic in Playnite.SDK 6.17.
    public class PluginSettings : ObservableObject
    {
        private bool enableNonSteamMatching = true;
        // The theme element is the default surface; the top panel item is an opt-in for themes without support.
        private bool showTopPanelItem = false;
        private bool enableThemeControl = true;
        // Off by default: it makes requests to Steam that the user did not ask for by selecting a game.
        private bool autoMatchNewGames = false;
        // SteamDB charts by default: what clicking the count opened before this setting existed.
        private SteamPage clickPage = SteamPage.SteamDbCharts;
        private bool playerCountAvailable;
        private int playerCount;
        private string playerCountText = string.Empty;
        private string playerCountCompactText = string.Empty;
        private string steamName = string.Empty;
        private int steamAppId;
        private string playerCountStatus = nameof(SteamPlayerCount.Core.PlayerCountStatus.None);
        private string playerCountStatusText = string.Empty;
        private bool playerCountLoading;

        public bool EnableNonSteamMatching
        {
            get { return enableNonSteamMatching; }
            set
            {
                enableNonSteamMatching = value;
                OnPropertyChanged(nameof(EnableNonSteamMatching));
            }
        }

        public bool ShowTopPanelItem
        {
            get { return showTopPanelItem; }
            set
            {
                showTopPanelItem = value;
                OnPropertyChanged(nameof(ShowTopPanelItem));
            }
        }

        public bool EnableThemeControl
        {
            get { return enableThemeControl; }
            set
            {
                enableThemeControl = value;
                OnPropertyChanged(nameof(EnableThemeControl));
            }
        }

        public bool AutoMatchNewGames
        {
            get { return autoMatchNewGames; }
            set
            {
                autoMatchNewGames = value;
                OnPropertyChanged(nameof(AutoMatchNewGames));
            }
        }

        // The page clicking the count opens, in the theme and in the top panel.
        public SteamPage ClickPage
        {
            get { return clickPage; }
            set
            {
                clickPage = value;
                OnPropertyChanged(nameof(ClickPage));
            }
        }

        // Runtime state for theme bindings, set by the theme element; never saved.
        [DontSerialize]
        public bool PlayerCountAvailable
        {
            get { return playerCountAvailable; }
            set
            {
                playerCountAvailable = value;
                OnPropertyChanged(nameof(PlayerCountAvailable));
            }
        }

        [DontSerialize]
        public int PlayerCount
        {
            get { return playerCount; }
            set
            {
                playerCount = value;
                OnPropertyChanged(nameof(PlayerCount));
            }
        }

        [DontSerialize]
        public string PlayerCountText
        {
            get { return playerCountText; }
            set
            {
                playerCountText = value;
                OnPropertyChanged(nameof(PlayerCountText));
            }
        }

        [DontSerialize]
        public string PlayerCountCompactText
        {
            get { return playerCountCompactText; }
            set
            {
                playerCountCompactText = value;
                OnPropertyChanged(nameof(PlayerCountCompactText));
            }
        }

        [DontSerialize]
        public string SteamName
        {
            get { return steamName; }
            set
            {
                steamName = value;
                OnPropertyChanged(nameof(SteamName));
            }
        }

        [DontSerialize]
        public int SteamAppId
        {
            get { return steamAppId; }
            set
            {
                steamAppId = value;
                OnPropertyChanged(nameof(SteamAppId));
            }
        }

        // The PlayerCountStatus name: None, Loading, Available, NoMatch, NoData or Unavailable.
        [DontSerialize]
        public string PlayerCountStatus
        {
            get { return playerCountStatus; }
            set
            {
                playerCountStatus = value;
                OnPropertyChanged(nameof(PlayerCountStatus));
            }
        }

        [DontSerialize]
        public string PlayerCountStatusText
        {
            get { return playerCountStatusText; }
            set
            {
                playerCountStatusText = value;
                OnPropertyChanged(nameof(PlayerCountStatusText));
            }
        }

        [DontSerialize]
        public bool PlayerCountLoading
        {
            get { return playerCountLoading; }
            set
            {
                playerCountLoading = value;
                OnPropertyChanged(nameof(PlayerCountLoading));
            }
        }

        // The flag goes last, so a theme that reacts to it finds the other values already set.
        public void ShowCount(PlayerCountResult result, string statusText)
        {
            var culture = CultureInfo.CurrentCulture;
            PlayerCount = result.HasCount ? result.PlayerCount : 0;
            PlayerCountText = result.HasCount ? CountFormatter.Full(result.PlayerCount, culture) : string.Empty;
            PlayerCountCompactText = result.HasCount ? CountFormatter.Compact(result.PlayerCount, culture) : string.Empty;
            // Known whenever the game is matched, also when Steam has no count for it.
            SteamName = result.AppId > 0 ? result.SteamName ?? string.Empty : string.Empty;
            SteamAppId = result.AppId;
            PlayerCountStatus = result.Status.ToString();
            PlayerCountStatusText = statusText ?? string.Empty;
            PlayerCountLoading = result.Status == SteamPlayerCount.Core.PlayerCountStatus.Loading;
            PlayerCountAvailable = result.HasCount;
        }

        public void CopyRuntimeStateFrom(PluginSettings other)
        {
            PlayerCountStatus = other.PlayerCountStatus;
            PlayerCountStatusText = other.PlayerCountStatusText;
            PlayerCountLoading = other.PlayerCountLoading;
            PlayerCount = other.PlayerCount;
            PlayerCountText = other.PlayerCountText;
            PlayerCountCompactText = other.PlayerCountCompactText;
            SteamName = other.SteamName;
            SteamAppId = other.SteamAppId;
            PlayerCountAvailable = other.PlayerCountAvailable;
        }
    }

    public class PluginSettingsViewModel : ObservableObject, ISettings
    {
        private readonly UniversalSteamPlayerCountPlugin plugin;
        private PluginSettings editingClone;
        private PluginSettings settings;

        public PluginSettingsViewModel(UniversalSteamPlayerCountPlugin plugin)
        {
            this.plugin = plugin;
            // LoadPluginSettings returns null on first run.
            Settings = plugin.LoadPluginSettings<PluginSettings>() ?? new PluginSettings();
            SearchNotFoundAgainCommand = new RelayCommand(plugin.SearchNotFoundAgain);
            OpenMatchesFolderCommand = new RelayCommand(plugin.OpenMatchesFolder);
        }

        // Maintenance buttons on the settings page. They act at once, not on Save.
        public RelayCommand SearchNotFoundAgainCommand { get; }

        public RelayCommand OpenMatchesFolderCommand { get; }

        public PluginSettings Settings
        {
            get { return settings; }
            set
            {
                settings = value;
                OnPropertyChanged(nameof(Settings));
            }
        }

        public void BeginEdit()
        {
            editingClone = Serialization.GetClone(Settings);
            Settings.PropertyChanged += OnEditedSettingChanged;
        }

        public void CancelEdit()
        {
            Settings.PropertyChanged -= OnEditedSettingChanged;
            // The clone has no runtime state; without this, cancelling would hide the count until the next selection.
            editingClone.CopyRuntimeStateFrom(Settings);
            Settings = editingClone;
        }

        public void EndEdit()
        {
            Settings.PropertyChanged -= OnEditedSettingChanged;
            plugin.SavePluginSettings(Settings);
            plugin.OnSettingsSaved();
        }

        // Only while the settings dialog is open, so loading saved settings never changes them.
        private void OnEditedSettingChanged(object sender, PropertyChangedEventArgs e)
        {
            // Without the theme element the count would show nowhere: offer the top panel instead.
            // The user can untick it again, for example when another extension shows the count in the theme.
            if (e.PropertyName == nameof(PluginSettings.EnableThemeControl) && !Settings.EnableThemeControl)
            {
                Settings.ShowTopPanelItem = true;
            }
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}
