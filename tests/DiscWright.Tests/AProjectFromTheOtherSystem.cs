using System.Text.Json;
using System.Text.Json.Nodes;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A project made on Linux opened on Windows, and one made on Windows opened
/// on Linux: the same disc, with the same menu as it was arranged.
/// </summary>
/// <remarks>
/// The folders it names are not on this computer and never were. So the games
/// are told as missing by their names, and come back by pointing at where
/// they are here, as for somebody who moved them. Run on both systems, with
/// folders written in the way of each.
/// </remarks>
public sealed class AProjectFromTheOtherSystem : IDisposable
{
    private const string Arranged =
        """
        {
          "format": 1, "rounded": 12, "fade": true,
          "panel": { "left": 245, "top": 20, "width": 260, "height": 420 },
          "heading": { "left": 420, "top": 40, "width": 300 },
          "list": { "left": 420, "top": 120, "width": 240, "height": 260 }
        }
        """;

    private readonly string _root = APath.Combine(Path.GetTempPath(), "dw-other-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static MakeADisc AScreen() => TheMainWindowWithoutAWindow.New(
        disk: new WindowsFileSystem(), reader: GameFolderReader.InTheUsualOrder(new NoFacts()));

    private static string AsAProject(MakeADisc screen) =>
        TheProjectAsJson.Of(screen.AsAProject(), "test", "", "", DateTimeOffset.UnixEpoch);

    /// <summary>A GOG game and its patch, in a folder of its own, put on the disc.</summary>
    private void Add(MakeADisc screen, string name)
    {
        string folder = Directory.CreateDirectory(APath.Combine(_root, "was", name)).FullName;
        string installer = $"setup_{name.ToLowerInvariant()}_1.0_(100).exe", patch = $"patch_{name.ToLowerInvariant()}_1.0_(100)_to_1.1_(200).exe";
        File.WriteAllText(APath.Combine(folder, installer), "an installer");
        File.WriteAllText(APath.Combine(folder, patch), "a patch");

        ListedFile file = new(installer, 12);
        screen.Adding.Add(
            new GameFolder(folder, GameKind.GogInstaller, name, name, file, [file], [], null),
            [new LeftBehind(new ListedFile(patch, 7), LeftBehindKind.LooksLikeAnAddOn)]);
    }

    /// <summary>The same project with everything that was in one folder in another, whose strokes may lean the other way.</summary>
    private static string InAnotherFolder(string project, string from, string to, char stroke)
    {
        JsonNode whole = JsonNode.Parse(project)!;
        Change(whole);
        return whole.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

        void Change(JsonNode node)
        {
            IEnumerable<JsonNode?> inIt = node switch
            {
                JsonObject named => [.. named.Select(each => each.Value)],
                JsonArray listed => [.. listed],
                _ => [],
            };

            foreach (JsonNode each in inIt.OfType<JsonNode>())
            {
                if (each is JsonValue value && value.TryGetValue(out string? text)
                    && text.StartsWith(from, StringComparison.OrdinalIgnoreCase))
                {
                    each.ReplaceWith(to + text[from.Length..].Replace('\\', stroke).Replace('/', stroke));
                }
                else
                {
                    Change(each);
                }
            }
        }
    }

    [Theory]
    [InlineData("/home/somebody/My games", '/')]
    [InlineData(@"D:\My games", '\\')]
    [InlineData(@"\\nas\games", '\\')]
    public void It_is_the_same_disc_with_the_same_menu(string there, char stroke)
    {
        MakeADisc made = AScreen();
        Add(made, "Duke");
        Add(made, "Ion");
        made.Label = "TWO TALES";
        made.Look.ListOnTheLeft = true;
        made.Look.MenuWithoutAFrame = true;
        made.Look.MenuInkText = "#E8C070";
        made.Look.MenuHeading = "Two Tales";
        made.TakeTheDesign(Arranged);

        string here = APath.Combine(_root, "was"), now = APath.Combine(_root, "now");
        string project = AsAProject(made);
        string other = InAnotherFolder(project, here, there, stroke);
        Assert.DoesNotContain(Path.GetFileName(_root), other, StringComparison.Ordinal);

        MakeADisc opened = AScreen();
        WindowsFileSystem disk = new();
        opened.OpenThis(ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(other)).Value,
            GameFolderReader.InTheUsualOrder(new NoFacts()),
            disk,
            path => new FileInfo(path).Length));

        Assert.Equal(made.AsAProject().Games.Select(each => each.Name), opened.Reopening.NotFound.Select(each => each.Name));
        Assert.Equal(made.Options.Design, opened.Options.Design);

        Directory.Move(here, now);
        Assert.Null(opened.Reopening.FindThemAll(now));

        Assert.Empty(opened.Reopening.NotFound);
        Assert.Equal(InAnotherFolder(project, here, now, Path.DirectorySeparatorChar), InAnotherFolder(AsAProject(opened), now, now, Path.DirectorySeparatorChar));
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
