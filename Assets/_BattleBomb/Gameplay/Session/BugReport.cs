using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using BattleBomb.Core.Net;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// F8, the settings' row, or the run's first unhandled error writes a folder for whoever looks into it: a picture, the end of
    /// the log, a copy of the save and a few lines. It stays on this machine, only ever reads the save, and keeps the newest ten.
    /// Installs itself, so it is there before the first scene is.
    /// </summary>
    public sealed class BugReport : MonoBehaviour
    {
        public const int Kept = 10;

        private const string NameFormat = "yyyy-MM-dd HH-mm-ss";
        private const int LogBytes = 1 << 20;
        private const float SaidSeconds = 8f;

        private static string _said;
        private static float _saidUntil;

        private bool _hadError;

        /// <summary>The folder the reports go in.</summary>
        public static string Root { get; set; }

        /// <summary>Where the last one went, for a few seconds after, or null.</summary>
        public static string Said => Time.unscaledTime < _saidUntil ? _said : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            Root = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "reports"));
            _saidUntil = 0f;
            var go = new GameObject("Bug Report");
            DontDestroyOnLoad(go);
            go.AddComponent<BugReport>();
        }

        public static void Write() => FindAnyObjectByType<BugReport>()?.Write("Asked for.");

        private void OnEnable() => Application.logMessageReceived += OnLog;

        private void OnDisable() => Application.logMessageReceived -= OnLog;

        private void Update()
        {
            // The one key read outside a seat: it is the machine's, whoever sits where, and no command.
            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                Write();
            }
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && !_hadError)
            {
                _hadError = true;
                Write($"An error: {message}\n{stack}");
            }
        }

        private void Write(string why)
        {
            try
            {
                string name = DateTime.Now.ToString(NameFormat);
                string folder = Path.Combine(Root, name);
                for (int i = 2; Directory.Exists(folder); i++)
                {
                    folder = Path.Combine(Root, $"{name} {i}");
                }

                Directory.CreateDirectory(folder);
                GameSession session = GameSession.Find();
                File.WriteAllText(Path.Combine(folder, "notes.txt"), Notes(session, why), Encoding.UTF8);
                if (session != null && session.Store != null && session.Store.TryRead(session.SaveName, out string save))
                {
                    File.WriteAllText(Path.Combine(folder, "copy.save"), save, Encoding.UTF8);
                }

                DropOldest();
                StartCoroutine(Finish(folder));
            }
            catch (Exception problem) when (GameSession.IsOfTheDisk(problem))
            {
                Say($"The bug report could not be written: {problem.Message}");
            }
        }

        /// <summary>The picture, once this frame is drawn, and the log, which has caught up with the error by then.</summary>
        private IEnumerator Finish(string folder)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] png = picture.EncodeToPNG();
            Destroy(picture);
            try
            {
                File.WriteAllBytes(Path.Combine(folder, "screen.png"), png);
                CopyLog(Path.Combine(folder, "log.txt"));
                Say($"Bug report saved on this machine:\n{folder}");
            }
            catch (Exception problem) when (GameSession.IsOfTheDisk(problem))
            {
                Say($"Part of the bug report could not be written: {problem.Message}");
            }
        }

        private static void Say(string line)
        {
            _said = line;
            _saidUntil = Time.unscaledTime + SaidSeconds;
        }

        private static void CopyLog(string to)
        {
            string path = Application.consoleLogPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }

            // Unity still has it open to write to.
            using (var log = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (FileStream copy = File.Create(to))
            {
                log.Seek(-Math.Min(log.Length, LogBytes), SeekOrigin.End);
                log.CopyTo(copy);
            }
        }

        /// <summary>Only folders named as this names them: anything else in there is somebody's own.</summary>
        private static void DropOldest()
        {
            foreach (string old in Directory.GetDirectories(Root)
                .Where(folder => DateTime.TryParseExact(
                    Path.GetFileName(folder).PadRight(NameFormat.Length).Substring(0, NameFormat.Length), NameFormat, null, 0, out _))
                .OrderByDescending(Directory.GetCreationTimeUtc).Skip(Kept))
            {
                Directory.Delete(old, true);
            }
        }

        private static string Notes(GameSession session, string why)
        {
            StageRunner runner = FindAnyObjectByType<StageRunner>();
            NetGuest guest = FindAnyObjectByType<NetGuest>();
            NetSession net = session != null ? session.Net : null;
            var notes = new StringBuilder(why).Append("\n\n");
            notes.Append("When: ").Append(DateTime.Now.ToString(NameFormat)).Append('\n');
            notes.Append($"Version: {Application.version}, protocol {NetProtocol.Version}, {(Application.isEditor ? "editor" : Application.platform.ToString())}\n");
            notes.Append($"Screen: {DisplayModes.Now}, {SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}, {SystemInfo.operatingSystem}\n");
            notes.Append("Scene: ").Append(SceneManager.GetActiveScene().name).Append('\n');
            if (runner != null && runner.Chapter != null && runner.Run != null)
            {
                notes.Append($"Stage: {runner.Chapter.name}, stage {runner.StageIndex}, arena {runner.Run.ArenaIndex}, {runner.Phase}, tier {runner.TierIndex}\n");
            }

            notes.Append("Online: ").Append(net != null && net.Role != NetRole.Offline ? $"{net.Role}, {net.Status}" : "no").Append('\n');
            if (guest != null)
            {
                notes.Append($"Lag: {guest.RoundTripMs:0} ms there and back, {guest.Corrections} corrections, the last {guest.LastCorrection:0.00}\n");
            }
            else if (net != null && net.IsConnected)
            {
                notes.Append("Lag and corrections: the guest's machine measures them, so its report has them\n");
            }

            notes.Append('\n').Append(NetTrail.Text).Append('\n');
            return notes.ToString();
        }
    }
}
