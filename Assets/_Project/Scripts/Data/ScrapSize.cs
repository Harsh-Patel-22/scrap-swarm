namespace ScrapSwarm.Data
{
    public enum ScrapSize
    {
        Small,
        Medium,
        Large,
    }

    public static class ScrapValues
    {
        /// <summary>XP value of a pickup (spec 4.6: small 1, medium 5, large 20).</summary>
        public static int Of(ScrapSize size)
        {
            switch (size)
            {
                case ScrapSize.Medium: return 5;
                case ScrapSize.Large: return 20;
                default: return 1;
            }
        }
    }
}
