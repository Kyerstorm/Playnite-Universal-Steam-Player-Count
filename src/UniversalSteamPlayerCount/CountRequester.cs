using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Playnite.SDK;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    // Turns "show this game" into one debounced player-count request, repeated while the game
    // stays shown. Shared by the top panel item and the theme element. Runs on the UI thread;
    // Show and Refresh may be called from any.
    public sealed class CountRequester
    {
        public static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(700);

        // Just past the cache lifetime, so every refresh gets a new number from Steam.
        public static readonly TimeSpan RefreshInterval = PlayerCountService.CountLifetime + TimeSpan.FromSeconds(5);

        private readonly Dispatcher dispatcher;
        private readonly Func<PlayerCountService> service;
        private readonly Action<PlayerCountResult> publish;
        private readonly Action<Exception> logError;
        private readonly Func<bool> canRefresh;
        private readonly DispatcherTimer timer;
        private readonly DispatcherTimer refreshTimer;
        private CancellationTokenSource pending;
        private GameInfo current;

        public CountRequester(
            Dispatcher dispatcher,
            Func<PlayerCountService> service,
            Action<PlayerCountResult> publish,
            Action<Exception> logError,
            Func<bool> canRefresh)
        {
            this.dispatcher = dispatcher;
            this.service = service;
            this.publish = publish;
            this.logError = logError;
            this.canRefresh = canRefresh;
            timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = Debounce };
            timer.Tick += OnDebounced;
            refreshTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = RefreshInterval };
            refreshTimer.Tick += OnRefreshDue;
        }

        // False while Playnite is minimized or in the tray: nobody is looking at the number.
        public static bool AppWindowOnScreen(IPlayniteAPI api)
        {
            var window = api.Dialogs.GetCurrentAppWindow();
            return window != null && window.IsVisible && window.WindowState != WindowState.Minimized;
        }

        // A null game clears the count.
        public void Show(GameInfo game)
        {
            if (!dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(() => Show(game)));
                return;
            }

            current = game;
            Restart();
        }

        // Re-runs the request for the current game, for example after a manual match.
        public void Refresh()
        {
            if (!dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(Refresh));
                return;
            }

            Restart();
        }

        // Stops any request without publishing anything.
        public void Stop()
        {
            timer.Stop();
            refreshTimer.Stop();
            CancelPending();
        }

        private void Restart()
        {
            Stop();
            if (current == null)
            {
                publish(PlayerCountResult.None);
                return;
            }

            publish(PlayerCountResult.Loading);
            timer.Start();
        }

        private void CancelPending()
        {
            if (pending != null)
            {
                pending.Cancel();
                pending = null;
            }
        }

        private void OnDebounced(object sender, EventArgs e)
        {
            timer.Stop();
            Fetch();
        }

        // The shown count is replaced when the new one arrives; there is no "loading" in between.
        private void OnRefreshDue(object sender, EventArgs e)
        {
            try
            {
                if (canRefresh())
                {
                    Fetch();
                }
            }
            catch (Exception ex)
            {
                logError(ex);
            }
        }

        private async void Fetch()
        {
            var game = current;
            if (game == null)
            {
                return;
            }

            CancelPending();
            var mine = new CancellationTokenSource();
            pending = mine;
            try
            {
                var result = await service().GetAsync(game, mine.Token);
                // The game may have changed while the request was running.
                if (mine.IsCancellationRequested || !ReferenceEquals(game, current))
                {
                    return;
                }

                publish(result);

                // A count goes stale and a failure may pass. The other outcomes do not change by waiting.
                if (result.HasCount || result.Status == PlayerCountStatus.Unavailable)
                {
                    refreshTimer.Start();
                }
                else
                {
                    refreshTimer.Stop();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                logError(ex);
            }
        }
    }
}
