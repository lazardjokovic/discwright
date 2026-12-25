using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// What a manual may be chosen as, everywhere one is chosen.
/// </summary>
/// <remarks>
/// There were three copies of the list and they disagreed: the disc's own
/// manual on the main window left out CHM, which the dialog offered.
/// </remarks>
public class TheManualsThePickerOffers
{
    [Theory]
    [InlineData(".pdf")]
    [InlineData(".txt")]
    [InlineData(".htm")]
    [InlineData(".html")]
    [InlineData(".rtf")]
    [InlineData(".chm")]
    // xniwo, discwright#98, 30 November 2026: a book or a comic that came
    // with a game, read with whatever the PC reads them with.
    [InlineData(".epub")]
    [InlineData(".cbr")]
    [InlineData(".cbz")]
    public void A_kind_of_manual_is_shown_without_asking_for_anything(string kind)
    {
        Assert.Contains(kind, AManual.Kinds);

        // In the first row of the filter, which is the one a picker opens on.
        string first = AManual.ForThePicker.Split('|')[1];

        Assert.Contains("*" + kind, first.Split(';'));
    }

    [Fact]
    public void The_filter_is_a_name_and_its_kinds_and_then_anything_at_all()
    {
        Assert.Equal(
            ["A manual", "*.pdf;*.txt;*.htm;*.html;*.rtf;*.chm;*.epub;*.cbr;*.cbz", "Anything", "*.*"],
            AManual.ForThePicker.Split('|'));
    }

    [Theory]
    [InlineData("MainWindow.xaml.cs", "private void ChooseTheManual(")]
    [InlineData("ThePickedGamesOwn.xaml.cs", "private void AddAManualToThePickedGame(")]
    [InlineData("WhatElseGoesOnIt.xaml.cs", "private void ChooseTheManual(")]
    public void Every_place_a_manual_is_chosen_asks_the_one_list(string window, string where)
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", window));

        int chooses = code.IndexOf(where, StringComparison.Ordinal);

        Assert.True(chooses > 0, $"{window} has no {where}");

        // The handler, up to where the next one starts.
        int next = code.IndexOf("private void ", chooses + where.Length, StringComparison.Ordinal);
        string handler = code[chooses..(next > 0 ? next : code.Length)];

        Assert.Contains("AManual.ForThePicker", handler, StringComparison.Ordinal);
        Assert.DoesNotContain("*.pdf", code, StringComparison.Ordinal);
    }
}
