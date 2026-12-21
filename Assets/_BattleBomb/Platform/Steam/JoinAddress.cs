using System;
using System.Globalization;

namespace BattleBomb.Platform.Steam
{
    /// <summary>
    /// The rich-presence connect string that makes a game joinable by Steam friends (D59, Task 111): <c>+battlebomb_join
    /// 76561198…</c>. While it is set Steam shows friends "Join Game", and the overlay's "Invite to Game" sends it. Accepted in
    /// a running game it arrives as a callback; accepted from outside, Steam starts the game with it on the command line. The
    /// address inside is the host's Steam ID — what <see cref="SteamP2PTransport.Connect"/> takes.
    /// </summary>
    internal static class JoinAddress
    {
        internal const string Command = "+battlebomb_join";

        internal static string Format(ulong hostSteamId) =>
            Command + " " + hostSteamId.ToString(CultureInfo.InvariantCulture);

        internal static bool TryParse(string connect, out string address)
        {
            address = null;
            return !string.IsNullOrWhiteSpace(connect)
                && TryParse(connect.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), out address);
        }

        /// <summary>A command line: the join follows <see cref="Command"/> as the next argument.</summary>
        internal static bool TryParse(string[] args, out string address)
        {
            address = null;
            if (args == null)
            {
                return false;
            }

            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == Command && SteamP2PTransport.TryParseSteamId(args[i + 1], out ulong id))
                {
                    address = id.ToString(CultureInfo.InvariantCulture);
                    return true;
                }
            }

            return false;
        }
    }
}
