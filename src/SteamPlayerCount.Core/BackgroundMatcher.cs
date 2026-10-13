using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SteamPlayerCount.Core
{
    // Matches games to Steam one at a time in the background, for games that were just added
    // to the library. Whatever it does not get to is matched as usual when the game is selected.
    public sealed class BackgroundMatcher
    {
        public const int MaxConsecutiveFailures = 3;

        private readonly AppIdResolver resolver;
        private readonly Action<Exception, string> logError;
        private readonly object sync = new object();
        private readonly Queue<GameInfo> queue = new Queue<GameInfo>();
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private Task pump = Task.CompletedTask;
        private bool running;
        private bool stopped;

        public BackgroundMatcher(AppIdResolver resolver, Action<Exception, string> logError = null)
        {
            this.resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            this.logError = logError ?? ((e, m) => { });
        }

        // Completes when the queue has been worked through or given up on.
        public Task Idle
        {
            get
            {
                lock (sync)
                {
                    return pump;
                }
            }
        }

        public void Enqueue(IEnumerable<GameInfo> games)
        {
            if (games == null)
            {
                return;
            }

            lock (sync)
            {
                if (stopped)
                {
                    return;
                }

                foreach (var game in games)
                {
                    if (game != null)
                    {
                        queue.Enqueue(game);
                    }
                }

                if (!running && queue.Count > 0)
                {
                    running = true;
                    pump = Task.Run(PumpAsync);
                }
            }
        }

        public void Stop()
        {
            lock (sync)
            {
                stopped = true;
                queue.Clear();
            }

            stopping.Cancel();
        }

        private async Task PumpAsync()
        {
            var failures = 0;
            while (true)
            {
                GameInfo game;
                lock (sync)
                {
                    if (queue.Count == 0)
                    {
                        running = false;
                        return;
                    }

                    game = queue.Dequeue();
                }

                var giveUp = false;
                try
                {
                    if (!resolver.NeedsSearch(game))
                    {
                        continue;
                    }

                    var result = await resolver.ResolveAsync(game, stopping.Token).ConfigureAwait(false);
                    if (result.Status == ResolveStatus.Failed)
                    {
                        failures++;
                    }
                    else
                    {
                        failures = 0;
                    }

                    giveUp = result.Status == ResolveStatus.RateLimited;
                }
                catch (OperationCanceledException)
                {
                    giveUp = true;
                }
                catch (Exception e)
                {
                    failures++;
                    logError(e, "Steam matching failed for " + game.Name);
                }

                // Steam asked for fewer requests, or it cannot be reached: leave the rest for later.
                if (giveUp || failures >= MaxConsecutiveFailures)
                {
                    lock (sync)
                    {
                        queue.Clear();
                        running = false;
                        return;
                    }
                }
            }
        }
    }
}
