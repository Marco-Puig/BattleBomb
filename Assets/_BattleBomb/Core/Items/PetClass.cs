namespace BattleBomb.Core.Items
{
    /// <summary>
    /// D34's three pet classes. StatBoost works end to end; Attacker (an ally brain) and
    /// Unique (bespoke hooks) are data only: their behaviour is not built yet.
    /// </summary>
    public enum PetClass
    {
        None = 0,
        Attacker = 1,
        StatBoost = 2,
        Unique = 3,
    }
}
