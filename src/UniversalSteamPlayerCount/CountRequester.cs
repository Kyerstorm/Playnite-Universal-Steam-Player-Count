using System;
using System.Threading;
using System.Windows.Threading;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    // Turns "show this game" into one debounced player-count request. Shared by the top panel
    // item and the theme element. Runs on the UI thread; Show and Refresh may be called from any.
    public sealed class CountRequester
    {
        public static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(700);

        private readonly Dispatcher dispatcher;
        private readonly Func<PlayerCountService> service;
        private readonly Action<PlayerCountResult> publish;
        private readonly Action<Exception> logError;
        private readonly DispatcherTimer timer;
        private CancellationTokenSource pending;
        private GameInfo current;

        public CountRequester(
            Dispatcher dispatcher,
            Func<PlayerCountService> service,
            Action<PlayerCountResult> publish,
            Action<Exception> logError)
        {
            this.dispatcher = dispatcher;
            this.service = service;
            this.publish = publish;
            this.logError = logError;
            timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = Debounce };
            timer.Tick += OnTick;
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

        private async void OnTick(object sender, EventArgs e)
        {
            timer.Stop();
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
