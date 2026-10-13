namespace SteamPlayerCount.Core
{
    // How a game is matched to Steam right now, as far as that is known without asking Steam.
    public enum MatchKind
    {
        // A game from the Steam library; it carries its own app id.
        SteamLibrary,
        // Chosen by the user.
        Manual,
        // Marked by the user as not on Steam.
        Excluded,
        // Taken from a Steam link in the game's links.
        SteamLink,
        // Found by a name search, with the same name.
        NameSearch,
        // Found by a name search, with a name that is only similar.
        LooseNameSearch,
        // Searched for and not found.
        NotFound,
        // Not searched yet, or the last search is old enough to be repeated.
        NotSearched,
        // Not a Steam library game, and matching other libraries is turned off.
        Disabled,
    }

    public sealed class MatchState
    {
        public MatchState(MatchKind kind, int appId = 0, string steamName = null)
        {
            Kind = kind;
            AppId = appId;
            SteamName = steamName;
        }

        public MatchKind Kind { get; }

        // 0 when the game has no Steam match.
        public int AppId { get; }
        public string SteamName { get; }

        // Worth a look by the user: nothing found, nothing tried yet, or found by a similar name only.
        public bool NeedsAttention
        {
            get { return Kind == MatchKind.LooseNameSearch || Kind == MatchKind.NotFound || Kind == MatchKind.NotSearched; }
        }
    }
}
