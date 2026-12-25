using System.Collections.Generic;

namespace BattleBomb.UI.Chest
{
    /// <summary>What a settings row does.</summary>
    public enum SettingsRow
    {
        AutoEquip = 0,
        AutoSell = 1,
        OpenToFriends = 2,
        DamageNumbers = 3,
        Volume = 4,
        Controls = 5,
        GrantTestLoot = 6,
        TierOverlay = 7,
        Display = 8,
        BugReport = 9,
        WindowMode = 10,
        Resolution = 11,
        VSync = 12,
        FrameCap = 13,
        ScreenShake = 14,
        Sound = 15,
        MusicVolume = 16,
        EffectsVolume = 17,
        MenusVolume = 18,
        TextSize = 19,
    }

    /// <summary>
    /// The settings' rows, in order. The title has only what belongs to the machine: the rest changes a save, and needs its
    /// players. The debug rows come last and exist only in a development build or the editor (D50): a release never offers a
    /// row that hands out loot.
    /// </summary>
    public static class SettingsRows
    {
        public static readonly IReadOnlyList<SettingsRow> Title = new[]
        {
            SettingsRow.DamageNumbers, SettingsRow.Sound, SettingsRow.Display, SettingsRow.Controls, SettingsRow.BugReport,
        };

        /// <summary>The sound page: everything's volume, then each kind's.</summary>
        public static readonly IReadOnlyList<SettingsRow> SoundPage = new[]
        {
            SettingsRow.Volume, SettingsRow.MusicVolume, SettingsRow.EffectsVolume, SettingsRow.MenusVolume,
        };

        /// <summary>The display page. A phone has one screen, and its own ways with it.</summary>
        public static IReadOnlyList<SettingsRow> DisplayFor(bool phone) => phone
            ? new[] { SettingsRow.TextSize, SettingsRow.ScreenShake }
            : new[] { SettingsRow.WindowMode, SettingsRow.Resolution, SettingsRow.VSync, SettingsRow.FrameCap, SettingsRow.TextSize, SettingsRow.ScreenShake };

        private static readonly SettingsRow[] Release =
        {
            SettingsRow.AutoEquip, SettingsRow.AutoSell, SettingsRow.OpenToFriends,
            SettingsRow.DamageNumbers, SettingsRow.Sound, SettingsRow.Display, SettingsRow.Controls, SettingsRow.BugReport,
        };

        private static readonly SettingsRow[] Development =
        {
            SettingsRow.AutoEquip, SettingsRow.AutoSell, SettingsRow.OpenToFriends,
            SettingsRow.DamageNumbers, SettingsRow.Sound, SettingsRow.Display, SettingsRow.Controls, SettingsRow.BugReport,
            SettingsRow.GrantTestLoot, SettingsRow.TierOverlay,
        };

        public static IReadOnlyList<SettingsRow> For(bool development) => development ? Development : Release;

        /// <summary>This build's rows in a run.</summary>
        public static IReadOnlyList<SettingsRow> Current =>
#if DEBUG || UNITY_EDITOR
            Development;
#else
            Release;
#endif

        /// <summary>The cursor one row up (-1) or down (+1), wrapping at both ends.</summary>
        public static int Step(int cursor, int direction, int count) =>
            count <= 0 ? 0 : ((cursor + direction) % count + count) % count;
    }
}
