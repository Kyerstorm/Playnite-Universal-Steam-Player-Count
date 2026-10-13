using System.Collections.Generic;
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
        private bool playerCountAvailable;
        private int playerCount;
        private string playerCountText = string.Empty;
        private string playerCountCompactText = string.Empty;
        private string steamName = string.Empty;
        private int steamAppId;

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

        // The flag goes last, so a theme that reacts to it finds the other values already set.
        public void ShowCount(PlayerCountResult result)
        {
            var culture = CultureInfo.CurrentCulture;
            PlayerCount = result.HasCount ? result.PlayerCount : 0;
            PlayerCountText = result.HasCount ? CountFormatter.Full(result.PlayerCount, culture) : string.Empty;
            PlayerCountCompactText = result.HasCount ? CountFormatter.Compact(result.PlayerCount, culture) : string.Empty;
            SteamName = result.HasCount ? result.SteamName ?? string.Empty : string.Empty;
            SteamAppId = result.HasCount ? result.AppId : 0;
            PlayerCountAvailable = result.HasCount;
        }

        public void CopyRuntimeStateFrom(PluginSettings other)
        {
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
        }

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
        }

        public void CancelEdit()
        {
            // The clone has no runtime state; without this, cancelling would hide the count until the next selection.
            editingClone.CopyRuntimeStateFrom(Settings);
            Settings = editingClone;
        }

        public void EndEdit()
        {
            plugin.SavePluginSettings(Settings);
            plugin.OnSettingsSaved();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}
