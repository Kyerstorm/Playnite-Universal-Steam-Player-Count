using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using Playnite.SDK;
using Playnite.SDK.Models;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    // One game in the review window.
    public sealed class MatchRow : ObservableObject
    {
        public MatchRow(Game game)
        {
            Game = game;
            Name = game.Name ?? string.Empty;
            var source = game.Source;
            Library = source == null ? string.Empty : source.Name ?? string.Empty;
        }

        public Game Game { get; }
        public string Name { get; }
        public string Library { get; }
        public string StatusText { get; private set; }
        public string SteamName { get; private set; }
        public string AppIdText { get; private set; }
        public bool NeedsAttention { get; private set; }

        public void Apply(MatchState state, string statusText)
        {
            StatusText = statusText;
            SteamName = state.AppId > 0 ? state.SteamName ?? string.Empty : string.Empty;
            AppIdText = state.AppId > 0 ? state.AppId.ToString(CultureInfo.InvariantCulture) : string.Empty;
            NeedsAttention = state.NeedsAttention;
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(SteamName));
            OnPropertyChanged(nameof(AppIdText));
            OnPropertyChanged(nameof(NeedsAttention));
        }
    }

    // Lists how every game is matched to Steam and lets the user correct it. UI thread only.
    public sealed class MatchReviewViewModel : ObservableObject
    {
        private readonly IPlayniteAPI api;
        private readonly Func<PluginServices> services;
        private readonly ILogger logger;
        private readonly List<MatchRow> rows = new List<MatchRow>();
        private string searchText = string.Empty;
        private bool onlyNeedsAttention = true;
        private string summaryText = string.Empty;

        public MatchReviewViewModel(IPlayniteAPI api, Func<PluginServices> services, MatchActions actions, ILogger logger)
        {
            this.api = api;
            this.services = services;
            this.logger = logger;

            var resolver = services().Resolver;
            foreach (var game in api.Database.Games.Where(g => g != null))
            {
                var state = resolver.Describe(GameInfoFactory.From(game));
                // A Steam library game carries its own app id; there is nothing to review.
                if (state.Kind == MatchKind.SteamLibrary)
                {
                    continue;
                }

                var row = new MatchRow(game);
                row.Apply(state, KindText(state.Kind));
                rows.Add(row);
            }

            rows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            Rows = new ListCollectionView(rows) { Filter = Accepts };

            MatchCommand = new RelayCommand<IList>(selected => Run(selected, actions.MatchManually));
            ExcludeCommand = new RelayCommand<IList>(selected => Run(selected, actions.Exclude));
            ResetCommand = new RelayCommand<IList>(selected => Run(selected, actions.Reset));
            UpdateSummary();
        }

        public ICollectionView Rows { get; }

        public RelayCommand<IList> MatchCommand { get; }

        public RelayCommand<IList> ExcludeCommand { get; }

        public RelayCommand<IList> ResetCommand { get; }

        public string SearchText
        {
            get { return searchText; }
            set
            {
                searchText = value ?? string.Empty;
                OnPropertyChanged(nameof(SearchText));
                RefreshView();
            }
        }

        public bool OnlyNeedsAttention
        {
            get { return onlyNeedsAttention; }
            set
            {
                onlyNeedsAttention = value;
                OnPropertyChanged(nameof(OnlyNeedsAttention));
                RefreshView();
            }
        }

        public string SummaryText
        {
            get { return summaryText; }
            private set
            {
                summaryText = value;
                OnPropertyChanged(nameof(SummaryText));
            }
        }

        private bool Accepts(object item)
        {
            var row = (MatchRow)item;
            if (onlyNeedsAttention && !row.NeedsAttention)
            {
                return false;
            }

            var term = searchText.Trim();
            return term.Length == 0 ||
                Contains(row.Name, term) ||
                Contains(row.SteamName, term) ||
                Contains(row.Library, term);
        }

        private static bool Contains(string text, string term)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void Run(IList selected, Action<List<Game>> action)
        {
            try
            {
                var chosen = selected == null ? new List<MatchRow>() : selected.OfType<MatchRow>().ToList();
                if (chosen.Count == 0)
                {
                    return;
                }

                action(chosen.Select(r => r.Game).ToList());

                var resolver = services().Resolver;
                foreach (var row in chosen)
                {
                    var state = resolver.Describe(GameInfoFactory.From(row.Game));
                    row.Apply(state, KindText(state.Kind));
                }

                RefreshView();
            }
            catch (Exception e)
            {
                logger.Error(e, "Steam match review action failed");
            }
        }

        private void RefreshView()
        {
            Rows.Refresh();
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            SummaryText = string.Format(
                api.Resources.GetString("LOCSteamPlayerCountReviewSummary"),
                Rows.Cast<object>().Count(),
                rows.Count);
        }

        private string KindText(MatchKind kind)
        {
            return api.Resources.GetString("LOCSteamPlayerCountKind" + kind);
        }
    }
}
