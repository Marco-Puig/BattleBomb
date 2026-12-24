namespace BattleBomb.Core.Feel
{
    /// <summary>What has a volume of its own in the settings.</summary>
    public enum SoundBus
    {
        Music = 0,
        Effects = 1,
        Menus = 2,
    }

    /// <summary>
    /// Every sound the game can ask for, by what happens. What each one plays is in the <c>SoundLibrary</c> asset, and one with
    /// nothing in it is silent. Values are kept in assets: never renumber, only add.
    /// </summary>
    public enum SoundId
    {
        None = 0,

        SwingLight = 10,
        SwingHeavy = 11,
        SwingRelease = 12,
        SwingLauncher = 13,
        SwingSlam = 14,
        HeavyCharge = 15,
        BowShot = 16,

        HitLight = 20,
        HitHeavy = 21,
        HitCrit = 22,
        PartnerBump = 23,
        StatusTick = 24,

        FireSignature = 30,
        FireAura = 31,
        FireLeap = 32,
        FireHit = 33,
        FireStatus = 34,
        IceSignature = 35,
        IceAura = 36,
        IceLeap = 37,
        IceHit = 38,
        IceStatus = 39,
        EarthSignature = 40,
        EarthAura = 41,
        EarthLeap = 42,
        EarthHit = 43,
        EarthStatus = 44,
        AirSignature = 45,
        AirAura = 46,
        AirLeap = 47,
        AirHit = 48,
        AirStatus = 49,

        Jump = 50,
        Land = 51,
        Footstep = 52,

        Hurt = 60,
        Downed = 61,
        ReviveBeat = 62,
        ReviveOnBeat = 63,
        ReviveOffBeat = 64,
        Revived = 65,
        Wipe = 66,

        SlimeTell = 70,
        SlimeBlow = 71,
        SpitTell = 72,
        Spit = 73,
        BruteTell = 74,
        BruteSlam = 75,
        CasterTell = 76,
        CasterCast = 77,
        AlienTell = 78,
        AlienBlow = 79,
        GrabTell = 80,
        Grab = 81,
        ChampionTell = 82,
        ChampionSlam = 83,
        SlimeHurt = 84,
        SlimeDeath = 85,
        AlienHurt = 86,
        AlienDeath = 87,
        ChampionHurt = 88,
        ChampionDeath = 89,
        SlimeSwell = 90,
        AlienShot = 91,
        Quake = 92,

        DropPop = 100,
        DropGreat = 101,
        ItemGrab = 102,
        SackFull = 103,

        ChestOpen = 110,
        ChestClose = 111,
        MenuMove = 112,
        MenuConfirm = 113,
        MenuBack = 114,
        MenuTab = 115,
        MenuError = 116,
        Equip = 117,
        Unequip = 118,
        Lock = 119,
        Sell = 120,
        Buy = 121,
        SellJunk = 122,
        Upgrade = 123,
        Combine = 124,
        CombinePromote = 125,
        StatPoint = 126,
        LevelUp = 127,

        Checkpoint = 130,
        StageClear = 131,
        PlayerJoin = 132,
        PlayerLeave = 133,
        PauseIn = 134,
        PauseOut = 135,
        TitleStart = 136,

        MusicTitle = 200,
        MusicTavern = 201,
        MusicVillage = 202,
        MusicInside = 203,
        MusicPit = 204,
        MusicChampion = 205,
    }
}
