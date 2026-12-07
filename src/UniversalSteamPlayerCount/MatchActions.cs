using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    public sealed class MatchActions
    {
        public const string BulkNotificationId = "SteamPlayerCount-bulk-match";

        // How long the "Match to Steam game" dialog waits for one search.
        private static readonly TimeSpan InteractiveSearchTimeout = TimeSpan.FromSeconds(8);

        private readonly IPlayniteAPI api;
        private readonly Func<PluginServices> services;
        private readonly Action afterChange;
        private readonly ILogger logger;

        public MatchActions(IPlayniteAPI api, Func<PluginServices> services, Action afterChange, ILogger logger)
        {
            this.api = api;
            this.services = services;
            this.afterChange = afterChange;
            this.logger = logger;

            var section = Loc("LOCSteamPlayerCountName");
            GameMenuItems = new List<GameMenuItem>
            {
                new GameMenuItem
                {
                    MenuSection = section,
                    Description = Loc("LOCSteamPlayerCountMenuMatch"),
                    Action = a => Guarded(() => MatchManually(a.Games)),
                },
                new GameMenuItem
                {
                    MenuSection = section,
                    Description = Loc("LOCSteamPlayerCountMenuExclude"),
                    Action = a => Guarded(() => Exclude(a.Games)),
                },
                new GameMenuItem
                {
                    MenuSection = section,
                    Description = Loc("LOCSteamPlayerCountMenuReset"),
                    Action = a => Guarded(() => Reset(a.Games)),
                },
            };

            MainMenuItems = new List<MainMenuItem>
            {
                new MainMenuItem
                {
                    MenuSection = "@" + section,
                    Description = Loc("LOCSteamPlayerCountMenuBulk"),
                    Action = a => Guarded(BulkMatch),
                },
                new MainMenuItem
                {
                    MenuSection = "@" + section,
                    Description = Loc("LOCSteamPlayerCountMenuReview"),
                    Action = a => Guarded(OpenReview),
                },
            };
        }

        public List<GameMenuItem> GameMenuItems { get; }

        public List<MainMenuItem> MainMenuItems { get; }

        private string Loc(string key)
        {
            return api.Resources.GetString(key);
        }

        private void Guarded(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                logger.Error(e, "Steam Player Count menu action failed");
            }
        }

        // Lists how every game is matched and lets the user correct it.
        private void OpenReview()
        {
            var window = api.Dialogs.CreateWindow(new WindowCreationOptions { ShowMinimizeButton = false });
            window.Title = Loc("LOCSteamPlayerCountReviewTitle");
            window.Width = 920;
            window.Height = 600;
            window.Content = new MatchReviewView { DataContext = new MatchReviewViewModel(api, services, this, logger) };
            window.Owner = api.Dialogs.GetCurrentAppWindow();
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.ShowDialog();
        }

        // Asks for each game in turn. Cancelling one leaves the rest as they are.
        public void MatchManually(List<Game> games)
        {
            if (games == null)
            {
                return;
            }

            var changed = false;
            foreach (var game in games.Where(g => g != null))
            {
                if (!ChooseMatch(game))
                {
                    break;
                }

                changed = true;
            }

            if (changed)
            {
                afterChange();
            }
        }

        private bool ChooseMatch(Game game)
        {
            var chosen = api.Dialogs.ChooseItemWithSearch(
                new List<GenericItemOption>(),
                SearchOptions,
                game.Name,
                string.Format(Loc("LOCSteamPlayerCountMatchDialogCaption"), game.Name));

            int appId;
            if (chosen == null ||
                !int.TryParse(chosen.Description, NumberStyles.None, CultureInfo.InvariantCulture, out appId))
            {
                return false;
            }

            var s = services();
            s.Store.Set(game.Id, new MatchEntry
            {
                AppId = appId,
                SteamName = chosen.Name,
                Source = MatchSource.Manual,
                CheckedUtc = s.Clock.UtcNow,
            });
            return true;
        }

        // Called by the dialog, possibly on the UI thread. Task.Run plus ConfigureAwait(false)
        // throughout the core keeps this blocking wait from deadlocking.
        private List<GenericItemOption> SearchOptions(string term)
        {
            var options = new List<GenericItemOption>();
            try
            {
                if (string.IsNullOrWhiteSpace(term))
                {
                    return options;
                }

                // The dialog waits for this, so it gets a deadline; without one a slow Steam could
                // hold Playnite for two full request timeouts.
                var search = services().Search;
                SearchOutcome outcome;
                using (var deadline = new CancellationTokenSource(InteractiveSearchTimeout))
                {
                    outcome = Task.Run(() => search.SearchAsync(term, deadline.Token)).GetAwaiter().GetResult();
                }
                foreach (var candidate in outcome.Candidates)
                {
                    if (string.Equals(candidate.Type, StrictNameMatcher.AppType, StringComparison.OrdinalIgnoreCase))
                    {
                        options.Add(new GenericItemOption(candidate.Name, candidate.AppId.ToString(CultureInfo.InvariantCulture)));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                logger.Warn("Steam search took too long for " + term);
            }
            catch (Exception e)
            {
                logger.Error(e, "Steam search failed for " + term);
            }

            return options;
        }

        public void Exclude(List<Game> games)
        {
            if (games == null)
            {
                return;
            }

            var s = services();
            foreach (var game in games.Where(g => g != null))
            {
                s.Store.Set(game.Id, new MatchEntry
                {
                    AppId = null,
                    SteamName = null,
                    Source = MatchSource.ManualExcluded,
                    CheckedUtc = s.Clock.UtcNow,
                });
            }

            afterChange();
        }

        public void Reset(List<Game> games)
        {
            if (games == null)
            {
                return;
            }

            var s = services();
            foreach (var game in games.Where(g => g != null))
            {
                s.Store.Remove(game.Id);
            }

            afterChange();
        }

        // Forgets every saved "not found" and runs the bulk pass, which searches those games again
        // (and any game not searched yet). Manual choices and exclusions are kept.
        public void SearchNotFoundAgain()
        {
            services().Store.RemoveWhere(e => e.Source == MatchSource.NotFound);
            BulkMatch();
        }

        private void BulkMatch()
        {
            var total = 0;
            var matched = 0;
            var notFound = 0;
            var failed = 0;
            var rateLimited = false;

            // The library is read here, on the caller's thread: a library update could change it
            // while the progress worker enumerates it. Deciding what needs a search never asks Steam.
            var s = services();
            var games = api.Database.Games.ToList().Select(GameInfoFactory.From).Where(s.Resolver.NeedsSearch).ToList();

            var options = new GlobalProgressOptions(Loc("LOCSteamPlayerCountBulkProgress"), true) { IsIndeterminate = false };
            api.Dialogs.ActivateGlobalProgress(async progress =>
            {
                total = games.Count;
                progress.ProgressMaxValue = games.Count;

                foreach (var game in games)
                {
                    if (progress.CancelToken.IsCancellationRequested)
                    {
                        break;
                    }

                    progress.Text = game.Name;
                    try
                    {
                        var result = await s.Resolver.ResolveAsync(game, progress.CancelToken).ConfigureAwait(false);
                        if (result.Status == ResolveStatus.RateLimited)
                        {
                            rateLimited = true;
                            break;
                        }

                        if (result.Status == ResolveStatus.Resolved)
                        {
                            matched++;
                        }
                        else if (result.Status == ResolveStatus.NoMatch)
                        {
                            notFound++;
                        }
                        else
                        {
                            failed++;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception e)
                    {
                        failed++;
                        logger.Error(e, "Steam matching failed for " + game.Name);
                    }

                    progress.CurrentProgressValue = matched + notFound + failed;
                }
            }, options);

            string text;
            if (total == 0)
            {
                text = Loc("LOCSteamPlayerCountBulkNothing");
            }
            else
            {
                var format = Loc(rateLimited ? "LOCSteamPlayerCountBulkRateLimited" : "LOCSteamPlayerCountBulkResult");
                text = string.Format(format, matched, notFound, failed);
            }

            api.Notifications.Add(new NotificationMessage(BulkNotificationId, text, NotificationType.Info));
            afterChange();
        }
    }
}
