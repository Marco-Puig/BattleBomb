using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// Everything drawn, set in type or heard that Unity holds has a row in the manifest saying where it came from (D55,
    /// <c>docs/art/PROVENANCE.md</c>). Steam's AI disclosure is written from those rows.
    /// </summary>
    public sealed class ArtManifestTests
    {
        private const string Root = "Assets/_BattleBomb/Art";

        private static readonly string[] Kinds =
        {
            ".png", ".jpg", ".jpeg", ".psd", ".tga", ".tif", ".exr", ".gif", ".svg", ".ttf", ".otf", ".wav", ".ogg", ".mp3", ".aif", ".flac",
            ".fbx", ".obj", ".blend", ".mp4", ".webm",
        };

        [Test]
        public void Every_piece_of_art_has_a_row_that_says_where_it_came_from()
        {
            List<string[]> rows = File.ReadLines("docs/art/MANIFEST.csv").Select(Fields).ToList();
            string[] head = rows[0];
            Assert.That(rows.Where(row => row.Length != head.Length).Select(row => row[0]), Is.Empty, "These rows have too many or too few columns.");

            int status = System.Array.IndexOf(head, "status");
            int[] paths = { System.Array.IndexOf(head, "ai_path"), System.Array.IndexOf(head, "hand_path"), System.Array.IndexOf(head, "path") };
            string[] covered = rows.Skip(1).Where(row => new[] { "ai-draft", "redrawing", "hand-final", "licensed" }.Contains(row[status]))
                .SelectMany(row => paths.SelectMany(column => row[column].Split(';')))
                .Where(path => path.Length > 0).Select(path => Path.GetFullPath(Path.Combine(Root, path))).ToArray();

            string[] missing = Directory.EnumerateFiles("Assets", "*", SearchOption.AllDirectories)
                .Where(file => Kinds.Contains(Path.GetExtension(file).ToLowerInvariant()))
                .Where(file => !covered.Any(path => IsIn(Path.GetFullPath(file), path)))
                .Select(file => file.Replace('\\', '/')).ToArray();
            Assert.That(missing, Is.Empty, "docs/art/MANIFEST.csv does not say where these came from.");
        }

        private static bool IsIn(string file, string path) => file == path || file.StartsWith(path + Path.DirectorySeparatorChar);

        /// <summary>One line's fields. Between double quotes a comma is only a comma.</summary>
        private static string[] Fields(string line)
        {
            string[] quoted = line.Split('"');
            for (int i = 1; i < quoted.Length; i += 2)
            {
                quoted[i] = quoted[i].Replace(',', '\u0001');
            }

            return string.Concat(quoted).Split(',').Select(field => field.Replace('\u0001', ',')).ToArray();
        }
    }
}
