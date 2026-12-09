namespace ScrapSwarm.Data
{
    /// <summary>
    /// Player stats an upgrade can change. Stored by number in assets, so only add new values at the end.
    /// </summary>
    public enum StatType
    {
        MaxHp,
        MoveSpeed,
        MagnetRadius,
        Damage,
        FireRate,
        HeatPerShot,
        Cooling,
        Regen,
    }
}
