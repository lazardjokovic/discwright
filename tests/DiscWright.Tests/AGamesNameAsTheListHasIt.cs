using System.Text;
using System.Text.Json;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// "Game names", the letters the menu writes them in, a choice in its look.
/// </summary>
/// <remarks>
/// xniwo, 20 December 2026: the list said "Doom", the menu said DOOM, and
/// typing "Doom" changed nothing, because a name typed the same as the one a
/// game came with counted as not typed. The owner, 21 December: the menu
/// shows a game's name as the list shows it, and capitals are asked for in
/// the look. Small letters and first letters since, from the same comment:
/// "an auto lower case / higher case / mixed case (first word a capital)
/// option". What the menu then does is in <c>TheMenuScript</c> and
/// <c>ThePageOnADiscOfASet</c>; this is the choice itself, from the window
/// to the file and back.
/// </remarks>
public sealed class AGamesNameAsTheListHasIt : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwnames_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Nobody_asked_so_names_are_as_the_list_has_them()
    {
        Assert.Equal(MenuNames.AsListed, MenuLook.Plain.Names);
        Assert.Equal(MenuNames.AsListed, TheMainWindowWithoutAWindow.New().Look.HowNamesAreWritten!.Which);
    }

    [Fact]
    public void The_choice_is_part_of_the_look_and_says_when_it_moves()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        List<string> told = [];
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Look.HowNamesAreWritten = MenuNamesChoices.For(MenuNames.FirstCapitals);

        // A list empties its choice for a moment as it fills.
        screen.Look.HowNamesAreWritten = null;

        Assert.Equal(new MenuLook(Names: MenuNames.FirstCapitals), screen.AsAProject().Options.Look);
        Assert.Contains(nameof(TheMenusLook.HowNamesAreWritten), told, StringComparer.Ordinal);

        screen.Look.HowNamesAreWritten = MenuNamesChoices.For(MenuNames.AsListed);
        Assert.Null(screen.AsAProject().Options.Look);
    }

    [Fact]
    public void A_look_worn_from_elsewhere_moves_the_choice_and_says_so()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        List<string> told = [];
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Look.Wear(new MenuLook(Names: MenuNames.SmallLetters));

        Assert.Equal(MenuNames.SmallLetters, screen.Look.HowNamesAreWritten!.Which);
        Assert.Contains(nameof(TheMenusLook.HowNamesAreWritten), told, StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(MenuNames.AsListed)]
    [InlineData(MenuNames.Capitals)]
    [InlineData(MenuNames.SmallLetters)]
    [InlineData(MenuNames.FirstCapitals)]
    public void A_file_says_so_last_and_comes_back_saying_it(MenuNames names)
    {
        MenuLook look = new(Font: MenuFont.Georgia, Names: names);

        string written = Written(look);

        // Last, after everything an older version reads.
        Assert.EndsWith(
            "\"GameNames\":\"" + names + "\"}}",
            written,
            StringComparison.Ordinal);

        using JsonDocument file = JsonDocument.Parse(written);
        Assert.Equal(look, TheLookAsJson.Read(file.RootElement));
    }

    [Theory]
    // A file from 2.2.0 or before says nothing of it.
    [InlineData("")]
    // And a word that is none of the four, or no word.
    [InlineData(",\"GameNames\":\"upside down\"")]
    [InlineData(",\"GameNames\":1")]
    [InlineData(",\"GameNames\":null")]
    public void A_file_that_does_not_say_so_plainly_is_names_as_the_list_has_them(string said)
    {
        using JsonDocument file = JsonDocument.Parse("{\"MenuLook\":{\"Font\":\"Georgia\"" + said + "}}");

        MenuLook back = Assert.IsType<MenuLook>(TheLookAsJson.Read(file.RootElement));

        Assert.Equal(MenuNames.AsListed, back.Names);
        Assert.Equal(MenuFont.Georgia, back.Font);
    }

    [Theory]
    [InlineData("Ember")]
    [InlineData("Midnight")]
    [InlineData("Parchment")]
    [InlineData("Slate")]
    [InlineData("Terminal")]
    public void The_looks_that_come_with_DiscWright_keep_their_capitals(string name)
    {
        // Each was drawn, and approved, with its names in capitals.
        Directory.CreateDirectory(_folder);
        string written = TheLooksThatComeWithIt.WrittenInto(TheLooksThatComeWithIt.Named(name)!, _folder);

        using System.IO.Compression.ZipArchive look = System.IO.Compression.ZipFile.OpenRead(written);
        using StreamReader reading = new(look.GetEntry("look.json")!.Open());
        using JsonDocument file = JsonDocument.Parse(reading.ReadToEnd());

        Assert.Equal(MenuNames.Capitals, Assert.IsType<MenuLook>(TheLookAsJson.Read(file.RootElement)).Names);
    }

    [Fact]
    public void The_window_has_the_four_to_choose_from()
    {
        string markup = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml"));

        Assert.Contains("ItemsSource=\"{Binding Look.TheWaysToWriteNames}\"", markup, StringComparison.Ordinal);
        Assert.Contains("SelectedItem=\"{Binding Look.HowNamesAreWritten}\"", markup, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.AutomationId=\"GameNames\"", markup, StringComparison.Ordinal);
        Assert.Equal(["As on the list", "All capitals", "All small letters", "First letters capital"], TheMainWindowWithoutAWindow.New().Look.TheWaysToWriteNames.Select(each => each.InWords));
    }

    private static string Written(MenuLook look)
    {
        using MemoryStream into = new();

        using (Utf8JsonWriter writing = new(into))
        {
            writing.WriteStartObject();
            TheLookAsJson.Write(writing, look);
            writing.WriteEndObject();
        }

        return Encoding.UTF8.GetString(into.ToArray());
    }
}
