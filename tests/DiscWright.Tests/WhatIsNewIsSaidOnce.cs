using System.Xml.Linq;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// One line that says what is new, the first time a new version is opened.
/// </summary>
/// <remarks>
/// Agreed with the owner on 30 December 2026. That the line stands right on
/// the real window was looked at on the test machine.
/// </remarks>
public sealed class WhatIsNewIsSaidOnce : IDisposable
{
    private static readonly string[] NotInIt = [" - ", "—", "–", "http"];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dw-news-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    // Updated from one that wrote nothing down, or from an older one.
    [InlineData(null, true, true)]
    [InlineData("2.4.0", true, true)]
    [InlineData("2.4.9", true, true)]
    // Somebody new: all of it is new to them.
    [InlineData(null, false, false)]
    // Opened before, so it was said.
    [InlineData(TheNewsSaidOnce.Of, true, false)]
    // Somebody who went back from a newer one.
    [InlineData("99.0.0", true, false)]
    // A note that is not a version is no note.
    [InlineData("", true, true)]
    [InlineData("what", true, true)]
    [InlineData("what", false, false)]
    public void Is_said_to_somebody_who_had_an_older_one(string? openedLast, bool wasHereBefore, bool said) =>
        Assert.Equal(said, new TheNewsSaidOnce(TheNewsSaidOnce.Of, openedLast, wasHereBefore, _ => { }).IsShown);

    [Theory]
    [InlineData(null)]
    [InlineData("2.4.0")]
    [InlineData("99.0.0")]
    public void The_version_is_written_down_as_it_opens_and_not_at_the_cross(string? openedLast)
    {
        List<string> kept = [];
        _ = new TheNewsSaidOnce(TheNewsSaidOnce.Of, openedLast, true, kept.Add);
        Assert.Equal([TheNewsSaidOnce.Of], kept);

        Assert.False(new TheNewsSaidOnce(TheNewsSaidOnce.Of, kept[0], true, kept.Add).IsShown);
        Assert.Single(kept);
    }

    [Theory]
    [InlineData("0.0.1")]
    [InlineData("99.0.0")]
    [InlineData("")]
    public void A_build_the_words_are_not_about_says_nothing(string thisBuild) =>
        Assert.False(new TheNewsSaidOnce(thisBuild, null, true, _ => { }).IsShown);

    [Fact]
    public void The_cross_takes_it_off_and_tells_the_window()
    {
        TheNewsSaidOnce news = new(TheNewsSaidOnce.Of, "2.4.0", true, _ => { });
        List<string?> told = [];
        news.PropertyChanged += (_, what) => told.Add(what.PropertyName);

        news.PutAside();

        Assert.False(news.IsShown);
        Assert.Equal([nameof(TheNewsSaidOnce.IsShown)], told);
    }

    [Fact]
    public void The_words_are_about_the_version_being_built()
    {
        // Fails when the version goes up, until the words are written again.
        // Without it a release would come out and say nothing.
        string? version = XDocument.Load(Repository.File("Directory.Build.props")).Descendants("Version").Single().Value;

        Assert.True(
            version == TheNewsSaidOnce.Of,
            $"This is {version}, and what TheNewsSaidOnce says is new is about {TheNewsSaidOnce.Of}. Write its words again.");
    }

    [Fact]
    public void Is_one_short_line_in_plain_words_with_the_page_of_its_own_version()
    {
        TheNewsSaidOnce news = new(TheNewsSaidOnce.Of, "2.4.0", true, _ => { });

        Assert.StartsWith($"New in {TheNewsSaidOnce.Of}: ", news.Line, StringComparison.Ordinal);
        Assert.InRange(news.Line.Length, 40, 160);
        Assert.EndsWith(".", news.Line, StringComparison.Ordinal);
        Assert.All(NotInIt, not => Assert.DoesNotContain(not, news.Line, StringComparison.Ordinal));
        Assert.Equal($"https://github.com/lazardjokovic/discwright/releases/tag/v{TheNewsSaidOnce.Of}", news.Page);
    }

    [Fact]
    public void The_note_comes_back_and_a_folder_of_ours_means_it_was_here()
    {
        string logs = Path.Combine(_folder, "logs");
        ANoteOfTheVersion note = new(Path.Combine(_folder, "own"));

        Assert.False(note.AnythingWasHere(logs));
        Assert.Null(note.Recalled());

        Directory.CreateDirectory(logs);
        Assert.True(note.AnythingWasHere(logs));
        Directory.Delete(logs);

        note.Keep("2.4.0");
        note.Keep("2.5.0");
        Assert.Equal("2.5.0", note.Recalled());
        Assert.True(note.AnythingWasHere(logs));
    }

    [Fact]
    public void A_note_that_cannot_be_written_or_read_stops_nothing()
    {
        // A file where the folder should be.
        Directory.CreateDirectory(_folder);
        string inTheWay = Path.Combine(_folder, "in-the-way");
        File.WriteAllText(inTheWay, "");

        ANoteOfTheVersion note = new(inTheWay);
        note.Keep("2.5.0");
        Assert.Null(note.Recalled());
    }

    [Fact]
    public void Whether_it_was_here_is_asked_before_the_log_makes_the_folder()
    {
        string app = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));

        int asked = app.IndexOf("opened.AnythingWasHere(log.Folder)", StringComparison.Ordinal);
        int second = app.IndexOf("OnlyOneOpen.OrHandOver(", StringComparison.Ordinal);
        int written = app.IndexOf("log.Write(", StringComparison.Ordinal);

        Assert.True(asked > 0 && asked < second && second < written);
        Assert.Contains("wasHereBefore, opened.Keep);", app, StringComparison.Ordinal);
    }
}
