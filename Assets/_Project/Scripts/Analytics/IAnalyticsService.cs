namespace ScrapSwarm.Analytics
{
    /// <summary>
    /// Game analytics (spec 4.12): a named event with a few parameters, the shape most analytics SDKs use.
    /// The game logs through this interface, so a real backend could replace the debug one without touching callers.
    /// </summary>
    public interface IAnalyticsService
    {
        // params allocates an array per call. That's fine: these events happen a few times a minute, never per frame.
        void LogEvent(string name, params AnalyticsParam[] parameters);
    }

    /// <summary>One event parameter, for example level = 3.</summary>
    public readonly struct AnalyticsParam
    {
        public readonly string Name;
        public readonly object Value;

        public AnalyticsParam(string name, object value)
        {
            Name = name;
            Value = value;
        }
    }
}
