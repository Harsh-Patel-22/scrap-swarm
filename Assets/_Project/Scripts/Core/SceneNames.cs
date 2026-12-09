namespace ScrapSwarm.Core
{
    /// <summary>
    /// Scene names in one place, so a typo is a compile error instead of a runtime "scene not found".
    /// They must match the .unity file names in Assets/_Project/Scenes.
    /// </summary>
    public static class SceneNames
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Game = "Game";

        /// <summary>Build order. Boot must be first: it is the scene a player build starts in.</summary>
        public static readonly string[] BuildOrder = { Boot, MainMenu, Game };
    }
}
