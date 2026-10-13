using System.Threading;
using System.Threading.Tasks;

namespace SteamPlayerCount.Core
{
    public enum CountStatus
    {
        Success,
        NoData,
        Failed,
    }

    public sealed class CountOutcome
    {
        private CountOutcome(CountStatus status, int playerCount)
        {
            Status = status;
            PlayerCount = playerCount;
        }

        public CountStatus Status { get; }
        public int PlayerCount { get; }

        public static CountOutcome Success(int playerCount)
        {
            return new CountOutcome(CountStatus.Success, playerCount);
        }

        public static CountOutcome NoData()
        {
            return new CountOutcome(CountStatus.NoData, 0);
        }

        public static CountOutcome Failed()
        {
            return new CountOutcome(CountStatus.Failed, 0);
        }
    }

    public interface ISteamPlayerCounts
    {
        Task<CountOutcome> GetAsync(int appId, CancellationToken ct);
    }

    public enum PlayerCountStatus
    {
        // No game to show a count for.
        None,
        // A request is on its way. Set by the UI, never returned by the service.
        Loading,
        Available,
        // The game is not matched to a Steam game.
        NoMatch,
        // The game is on Steam, but Steam reports no player count for it.
        NoData,
        // Steam could not be reached or asked for fewer requests.
        Unavailable,
    }

    public sealed class PlayerCountResult
    {
        public static readonly PlayerCountResult None = new PlayerCountResult(PlayerCountStatus.None, 0, null);
        public static readonly PlayerCountResult Loading = new PlayerCountResult(PlayerCountStatus.Loading, 0, null);

        private PlayerCountResult(PlayerCountStatus status, int appId, string steamName)
        {
            Status = status;
            AppId = appId;
            SteamName = steamName;
        }

        public PlayerCountResult(int appId, string steamName, int playerCount)
            : this(PlayerCountStatus.Available, appId, steamName)
        {
            PlayerCount = playerCount;
        }

        public PlayerCountStatus Status { get; }

        public bool HasCount
        {
            get { return Status == PlayerCountStatus.Available; }
        }

        // 0 unless the game is matched to a Steam game.
        public int AppId { get; }
        public string SteamName { get; }
        public int PlayerCount { get; }

        // A result without a count: why there is none, and the Steam game when one is matched.
        public static PlayerCountResult Without(PlayerCountStatus status, int appId = 0, string steamName = null)
        {
            return new PlayerCountResult(status, appId, steamName);
        }
    }
}
