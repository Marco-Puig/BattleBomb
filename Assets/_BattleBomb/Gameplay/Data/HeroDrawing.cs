namespace BattleBomb.Gameplay.Data
{
    /// <summary>The drawings a hero is made of (HERO_TEMPLATE §2), in the order their asset lists them: the heads in
    /// HeadLabel's order, the free hands in HandLabel's, then the parts with one drawing each. Only the last may be missing.</summary>
    public enum HeroDrawing
    {
        HeadNeutral = 0,
        HeadAttack = 1,
        HeadHurt = 2,
        HeadKo = 3,
        FreeHandOpen = 4,
        FreeHandFist = 5,
        FreeHandGrip = 6,
        Torso = 7,
        ArmFront = 8,
        ArmBack = 9,
        WeaponHand = 10,
        LegFront = 11,
        LegBack = 12,
        BackPiece = 13,
    }
}
