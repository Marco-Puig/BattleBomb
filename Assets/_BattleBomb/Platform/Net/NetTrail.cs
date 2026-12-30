using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BattleBomb.Platform.Net
{
    /// <summary>
    /// What the connection did, step by step, in the log and in a bug report, so two players' files can be laid side by side: the
    /// times are UTC. A line never carries an account's number or an address, whoever wrote it.
    /// </summary>
    public static class NetTrail
    {
        private const int Kept = 30;

        private static readonly Regex Private = new Regex(@"\d{15,}|\b\d{1,3}(\.\d{1,3}){3}\b|\b[0-9a-fA-F]{0,4}(:[0-9a-fA-F]{0,4}){3,}");
        private static readonly Queue<string> Lines = new Queue<string>();

        public static string Text => string.Join("\n", Lines);

        public static string Clean(string line) => Private.Replace(line ?? string.Empty, "<hidden>");

        public static void Add(string line)
        {
            line = DateTime.UtcNow.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + Clean(line);
            Lines.Enqueue(line);
            if (Lines.Count > Kept)
            {
                Lines.Dequeue();
            }

            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "Online {0}", line);
        }
    }
}
