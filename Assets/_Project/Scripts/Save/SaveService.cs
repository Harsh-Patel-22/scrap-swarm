namespace ScrapSwarm.Save
{
    /// <summary>
    /// The game's one copy of the save data, loaded once at startup. Systems change Data in memory and
    /// call Save() at the moments spec 4.10 lists: run end, shop purchase, settings change, app pause.
    /// </summary>
    public sealed class SaveService
    {
        private readonly SaveSystem system;

        public SaveService(SaveSystem system)
        {
            this.system = system;
            Data = system.Load();
        }

        public SaveData Data { get; }

        public void Save() => system.Save(Data);
    }
}
