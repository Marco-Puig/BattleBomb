using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Items;
using BattleBomb.Core.Loot;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace BattleBomb.Editor.Dev
{
    /// <summary>
    /// Films the real game while <see cref="ClipBot"/>s play it, with its sound, into <c>Builds/Clips</c>: the last seconds before the moment
    /// each clip is named for. The game waits for every picture, so the clip has the right speed however slow the PC is. Needs ffmpeg on the path.
    /// </summary>
    internal static class ClipMaker
    {
        private const string Menu = "BattleBomb/Dev/Film/";
        private const string Wanted = "BattleBomb.Clip";
        private const string Folder = "Builds/Clips";
        private const int Rate = 30;
        private const int Level = 12;
        private const int LongestTake = 180;

        private sealed class Shot
        {
            internal int Stage, ResumeAt, Seconds, After;
            internal int[] Weapons = { 7, 7 };
            internal Trials Trials;
            internal string Element = "Ice";
            internal ClipBot.Habit Habit;
            internal Func<SimulationDriver, StageRunner, bool> Moment;
        }

        private static Shot ShotOf(string name)
        {
            switch (name)
            {
                case "fight":
                    return new Shot { Stage = 1, ResumeAt = 2, Seconds = 16, After = 16, Moment = (_, stage) => IsFightIn(stage, 3) };
                case "knife-and-bow":
                case "red-and-crystal":
                    return new Shot
                    {
                        Stage = 1, ResumeAt = 2, Seconds = 16, After = 16, Moment = (_, stage) => IsFightIn(stage, 3), Weapons = name == "knife-and-bow" ? new[] { 7, 8 } : new[] { 15, 16 },
                    };
                case "arriving-off":
                case "arriving-on":
                    return new Shot { Stage = 1, ResumeAt = -1, Seconds = 16, After = 16, Moment = (_, stage) => IsFightIn(stage, 0), Trials = { FallsIn = name.EndsWith("-on") } };
                case "bowling-off":
                case "bowling-on":
                    return new Shot { Stage = 2, ResumeAt = -1, Seconds = 18, After = 22, Moment = (_, stage) => IsFightIn(stage, 1), Trials = { BodiesBowl = name.EndsWith("-on") } };
                case "friend-off":
                case "friend-on":
                    return new Shot
                    {
                        Stage = 1, ResumeAt = 2, Seconds = 16, After = 16, Moment = (_, stage) => IsFightIn(stage, 3), Element = "Air", Habit = ClipBot.Habit.Throws,
                        Trials = { ThrowsFriendsHigh = name.EndsWith("-on") },
                    };
                case "ice-bolt-off":
                case "ice-bolt-on":
                    return new Shot
                    {
                        Stage = 1, ResumeAt = 2, Seconds = 16, After = 16, Moment = (_, stage) => IsFightIn(stage, 3), Habit = ClipBot.Habit.Casts, Trials = { BoltsPierce = name.EndsWith("-on") },
                    };
                case "loot":
                    return new Shot { Stage = 1, ResumeAt = 2, Seconds = 8, After = 3, Moment = (game, _) => game.Pickups.Any(each => each != null && !each.Item.IsConsumable) };
                case "pit":
                    return new Shot { Stage = 2, ResumeAt = -1, Seconds = 14, After = 4, Moment = (_, stage) => IsFightIn(stage, 1) };
                case "grab":
                    return new Shot { Stage = 3, ResumeAt = -1, Seconds = 14, After = 8, Moment = (game, _) => game.Characters.Ordered.Any(each => each.Condition.IsSwallowed) };
                default:
                    return new Shot { Stage = 3, ResumeAt = -1, Seconds = 16, After = 11, Moment = (game, _) => game.Pickups.Any(each => each != null && each.Item.Quality >= QualityRank.Legendary) };
            }
        }

        [MenuItem(Menu + "A fight in stage 1")] private static void Fight() => Film("fight");
        [MenuItem(Menu + "A fight with a knife and a bow")] private static void KnifeAndBow() => Film("knife-and-bow");
        [MenuItem(Menu + "A fight with the two new swords")] private static void RedAndCrystal() => Film("red-and-crystal");
        [MenuItem(Menu + "Slimes arriving")] private static void Arriving() => Film("arriving-off");
        [MenuItem(Menu + "Slimes arriving, thrown in")] private static void ThrownIn() => Film("arriving-on");
        [MenuItem(Menu + "Bodies thrown")] private static void Thrown() => Film("bowling-off");
        [MenuItem(Menu + "Bodies thrown, bowling")] private static void Bowling() => Film("bowling-on");
        [MenuItem(Menu + "A friend thrown up")] private static void Friend() => Film("friend-off");
        [MenuItem(Menu + "A friend thrown up, higher")] private static void FriendHigh() => Film("friend-on");
        [MenuItem(Menu + "Ice's bolt")] private static void Bolt() => Film("ice-bolt-off");
        [MenuItem(Menu + "Ice's bolt, going through")] private static void BoltThrough() => Film("ice-bolt-on");
        [MenuItem(Menu + "The first gear to drop")] private static void Loot() => Film("loot");
        [MenuItem(Menu + "The launch into the pit")] private static void Pit() => Film("pit");
        [MenuItem(Menu + "The champion's grab")] private static void Grab() => Film("grab");
        [MenuItem(Menu + "A good drop")] private static void Drop() => Film("drop");

        private static void Film(string name)
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("Dev: stop the game, and save or drop what changed in the open scene, then film.");
                return;
            }

            SessionState.SetString(Wanted, name);
            EditorSceneManager.OpenScene("Assets/_BattleBomb/Scenes/Gameplay.unity");
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            string name = SessionState.GetString(Wanted, string.Empty);
            SessionState.EraseString(Wanted);
            SimulationDriver game = Object.FindAnyObjectByType<SimulationDriver>();
            if (name.Length > 0 && game != null)
            {
                game.StartCoroutine(Take(name, ShotOf(name), game));
            }
        }

        private static IEnumerator Take(string name, Shot shot, SimulationDriver game)
        {
            StageRunner stage = Object.FindAnyObjectByType<StageRunner>();
            Application.runInBackground = true;
            yield return new WaitUntil(() => stage.IsStageLoaded);
            Dress(game, shot);
            stage.Launch(AssetDatabase.LoadAssetAtPath<ChapterDefinition>("Assets/_BattleBomb/Data/Chapters/Chapter1/Chapter1.asset"), shot.Stage, 0, shot.ResumeAt);
            typeof(SimulationDriver).GetProperty("Trials", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(game, shot.Trials);
            yield return new WaitUntil(() => stage.IsStageLoaded && stage.StageIndex == shot.Stage);

            Directory.CreateDirectory(Folder);
            string rough = $"{Folder}/{name}.rough.mp4";
            string sound = $"{Folder}/{name}.pcm";
            Time.captureFramerate = Rate;
            EditorUtility.audioMasterMute = false;
            AudioRenderer.Start();
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            Process pictures = null;
            int taken = 0;
            int momentAt = -1;
            using (FileStream samples = File.Create(sound))
            {
                while (taken < LongestTake * Rate && (momentAt < 0 || taken < momentAt + shot.After * Rate))
                {
                    yield return new WaitForEndOfFrame();
                    Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
                    pictures ??= Ffmpeg($"-f rawvideo -pix_fmt {(picture.format == TextureFormat.RGB24 ? "rgb24" : "rgba")} -s {picture.width}x{picture.height} -r {Rate} -i - "
                        + $"-vf vflip,scale=1280:720:flags=area -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p {rough}");
                    byte[] pixels = picture.GetRawTextureData();
                    pictures.StandardInput.BaseStream.Write(pixels, 0, pixels.Length);
                    Object.Destroy(picture);
                    Hear(samples, channels);
                    taken++;
                    momentAt = momentAt < 0 && shot.Moment(game, stage) ? taken : momentAt;
                }
            }

            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            pictures.StandardInput.Close();
            pictures.WaitForExit();

            float from = Mathf.Max(0f, (float)taken / Rate - shot.Seconds);
            string skip = "-ss " + from.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string clip = $"{Folder}/{name}.mp4";
            Process cut = Ffmpeg($"{skip} -i {rough} {skip} -f f32le -ar {AudioSettings.outputSampleRate} -ac {channels} -i {sound} "
                + $"-c:v libx264 -crf 23 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart -shortest {clip}");
            cut.WaitForExit();
            File.Delete(rough);
            File.Delete(sound);
            Debug.Log(momentAt < 0 ? $"Dev: {clip} never got to its moment." : $"Dev: filmed {clip}, {new FileInfo(clip).Length / 1000000f:0.0} MB.");
            EditorApplication.ExitPlaymode();
        }

        private static void Hear(Stream samples, int channels)
        {
            using (var heard = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * channels, Allocator.Temp))
            {
                AudioRenderer.Render(heard);
                samples.Write(MemoryMarshal.AsBytes(heard.AsReadOnlySpan()));
            }
        }

        /// <summary>Knights partway through the chapter: the level, points spent, a weapon and steel on.</summary>
        private static void Dress(SimulationDriver game, Shot shot)
        {
            foreach (MonoBehaviour box in Object.FindObjectsByType<MonoBehaviour>().Where(each => each.GetType().Name == "NetDevOverlay"))
            {
                box.enabled = false;
            }

            DevElementSwitch.HoldTheSave();
            typeof(SimulationDriver).GetMethod("UseSeeds", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, new object[] { RunSeeds.From(1000) });
            foreach (CharacterActor knight in game.Characters.Ordered.ToArray())
            {
                if (knight.PlayerId.Value == 1)
                {
                    DevElementSwitch.Wear(1, shot.Element);
                }

                PlayerInventory bag = knight.GetComponent<PlayerInventory>();
                for (int tries = 0; bag.Level < Level && tries < 10000; tries++)
                {
                    bag.Earn(50f);
                }

                for (int point = 0; bag.Ledger.UnspentPoints > 0 && bag.RequestAllocate((StatId)(point % 3)); point++)
                {
                }

                bag.SetAutoEquip(true);
                foreach (int item in new[] { shot.Weapons[knight.PlayerId.Value], 4, 5, 6 })
                {
                    bag.Take(game.RollDebugItem(item, 0.6f));
                }

                _ = new ClipBot(game, knight, knight.PlayerId.Value == 1 ? shot.Habit : ClipBot.Habit.Fights);
            }
        }

        private static bool IsFightIn(StageRunner stage, int arena) => stage.Run.ArenaIndex == arena && stage.Run.Phase == StagePhase.Fighting;

        private static Process Ffmpeg(string arguments) => Process.Start(new ProcessStartInfo("ffmpeg", "-y -loglevel error " + arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
        });
    }
}
