namespace BattleBomb.Core.Combat
{
    /// <summary>
    /// Which move of the kit is in flight, so a puppet can pose each one its own way (Michael, 2026-12-11).
    /// The machine sets it when a swing starts and the state carries it to a guest, which has no kit slots to
    /// compare against. None while ready, charging or casting.
    /// </summary>
    public enum SwingKind
    {
        None = 0,
        Light = 1,
        Heavy = 2,
        ChargeRelease = 3,
        Pop = 4,
        Slam = 5,
    }
}
