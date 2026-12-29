using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// What a drop onto the list of games means, which is the one piece of
/// judgement in the whole gesture: everything after it is the same road the
/// Add a game button takes.
/// </summary>
public class WhatADropMeans
{
    // A look dropped on the list used to put the whole folder it lay in on
    // the disc, which is most often somebody's Downloads.
    [Theory]
    [InlineData(@"C:\Downloads\Stone.dwlook")]
    [InlineData(@"C:\Downloads\STONE.DWLOOK")]
    public void A_look_is_taken_apart_and_never_means_the_folder_it_is_in(string look)
    {
        (string? found, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart(
            [@"C:\b\setup_b.exe", look, @"C:\a"], path => path == @"C:\a");

        Assert.Equal(look, found);
        Assert.Equal([@"C:\b\setup_b.exe", @"C:\a"], rest);
    }

    [Fact]
    public void Of_two_looks_the_first_is_the_one_and_neither_is_a_game()
    {
        (string? found, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart([@"C:\one.dwlook", @"C:\two.dwlook"], _ => false);

        Assert.Equal(@"C:\one.dwlook", found);
        Assert.Empty(rest);
    }

    [Fact]
    public void A_folder_called_like_a_look_is_a_folder_and_other_files_are_left_as_they_were()
    {
        (string? found, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart(
            [@"C:\Old.dwlook", @"C:\notes.txt", @"C:\look.zip"], path => path == @"C:\Old.dwlook");

        Assert.Null(found);
        Assert.Equal([@"C:\Old.dwlook", @"C:\notes.txt", @"C:\look.zip"], rest);
    }

    [Fact]
    public void What_is_handed_to_the_one_that_is_open_is_folders_and_looks_that_are_there() =>
        Assert.Equal(
            [@"C:\a", @"C:\Stone.dwlook"],
            WhatWasDropped.WorthHandingOver(
                [@"C:\a", "/quiet", @"C:\Stone.dwlook", @"C:\gone.dwlook", @"C:\notes.txt"],
                path => path == @"C:\a",
                path => path is @"C:\Stone.dwlook" or @"C:\notes.txt"));

    // The window cannot be opened here, so how it is joined is read.
    [Fact]
    public void Both_ways_in_hand_a_look_over_and_it_is_put_on_after_the_drop()
    {
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs"));
        string handed = File.ReadAllText(Repository.File("src", "DiscWright.App", "ALookHandedOver.cs"));

        Assert.Contains("ALookHandedOver.TakeApart(TheWindow, Screen, dropped,", window, StringComparison.Ordinal);
        Assert.Contains("ALookHandedOver.TakeApart(TheWindow, Screen, arguments,", window, StringComparison.Ordinal);
        Assert.Contains("window.Dispatcher.BeginInvoke(() => WhatElseGoesOnIt.WearingTheLookFrom(look, window, screen));", handed, StringComparison.Ordinal);

        // And never over a look somebody made without asking.
        string shown = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));
        Assert.Contains("if (shown._keeping.WouldReplaceSomething", shown, StringComparison.Ordinal);
        Assert.Contains("&& !WorthAsking.Ask(window, WhatTheWindowAsks.ToWearAnotherLook(", shown, StringComparison.Ordinal);

        // Answered No, nothing is left behind that the main window owns: it
        // counts those to know whether something is open over it, and the
        // arranging page's buttons did nothing more until the app was started
        // again.
        string wearing = shown[shown.IndexOf("void WearingTheLookFrom(", StringComparison.Ordinal)..];
        wearing = wearing[..wearing.IndexOf("ShowDialog", StringComparison.Ordinal)];
        Assert.Contains("WhatElseGoesOnIt shown = new(screen);", wearing, StringComparison.Ordinal);
        Assert.Contains("shown.Close();", wearing, StringComparison.Ordinal);
        Assert.True(wearing.IndexOf("return;", StringComparison.Ordinal) < wearing.IndexOf("shown.Owner = window;", StringComparison.Ordinal));
    }

    [Fact]
    public void A_folder_means_itself()
    {
        IReadOnlyList<string> folders = WhatWasDropped.AsFolders(
            [@"C:\games\Hollow Knight"], _ => true);

        Assert.Equal([@"C:\games\Hollow Knight"], folders);
    }

    [Fact]
    public void A_file_means_the_folder_it_is_in()
    {
        // The likeliest drag of all, discwright#98: the setup exe itself,
        // pulled straight out of a Downloads window.
        IReadOnlyList<string> folders = WhatWasDropped.AsFolders(
            [@"C:\games\Hollow Knight\setup_hollow_knight.exe"], _ => false);

        Assert.Equal([@"C:\games\Hollow Knight"], folders);
    }

    [Fact]
    public void Two_files_out_of_one_folder_are_one_game()
    {
        // The installer and its bin part land together, and they are one
        // game, not two. Spelled with different cases, still one: Windows
        // paths do not care and neither may this.
        IReadOnlyList<string> folders = WhatWasDropped.AsFolders(
            [
                @"C:\games\Hollow Knight\setup_hollow_knight.exe",
                @"C:\GAMES\HOLLOW KNIGHT\setup_hollow_knight-1.bin"
            ],
            _ => false);

        Assert.Single(folders);
    }

    [Fact]
    public void Folders_arrive_in_the_order_they_were_dropped()
    {
        IReadOnlyList<string> folders = WhatWasDropped.AsFolders(
            [@"C:\b\setup_b.exe", @"C:\a", @"C:\b"],
            path => !path.EndsWith(".exe", StringComparison.Ordinal));

        Assert.Equal([@"C:\b", @"C:\a"], folders);
    }

    // xniwo, discwright#98, 12 December 2026: one note dragged off the
    // desktop put the whole desktop on, every file ticked.
    [Fact]
    public void A_file_that_is_not_a_program_means_only_itself_in_its_folder()
    {
        IReadOnlyList<ADroppedFolder> drop = WhatWasDropped.Read(
            [@"C:\Users\x\Desktop\note.txt", @"C:\Users\x\Desktop\map.pdf"], _ => false);

        ADroppedFolder only = Assert.Single(drop);
        Assert.Equal(@"C:\Users\x\Desktop", only.Folder);
        Assert.Equal(["note.txt", "map.pdf"], only.OnlyThese);
    }

    [Theory]
    [InlineData(@"C:\games\Duke\duke3d.exe")]
    [InlineData(@"C:\games\Duke\INSTALL.BAT")]
    [InlineData(@"C:\games\Duke\setup.msi")]
    [InlineData(@"C:\games\Duke\setup_duke_nukem_3d-1.bin")]
    public void A_program_or_a_part_of_an_installer_means_the_folder_whole(string file)
    {
        ADroppedFolder only = Assert.Single(WhatWasDropped.Read([file], _ => false));

        Assert.Equal(@"C:\games\Duke", only.Folder);
        Assert.Null(only.OnlyThese);
    }

    [Fact]
    public void A_note_beside_a_program_from_the_same_folder_is_the_folder_whole()
    {
        ADroppedFolder only = Assert.Single(WhatWasDropped.Read(
            [@"C:\games\Duke\readme.txt", @"C:\games\Duke\duke3d.exe"], _ => false));

        Assert.Null(only.OnlyThese);
    }

    [Fact]
    public void A_folder_dropped_as_itself_is_whole_even_with_a_file_out_of_it_beside()
    {
        ADroppedFolder only = Assert.Single(WhatWasDropped.Read(
            [@"C:\games\Duke\readme.txt", @"C:\games\Duke"],
            path => path == @"C:\games\Duke"));

        Assert.Null(only.OnlyThese);
    }

    [Fact]
    public void Folders_of_both_kinds_keep_the_order_they_were_dropped_in()
    {
        IReadOnlyList<ADroppedFolder> drop = WhatWasDropped.Read(
            [@"C:\a\note.txt", @"C:\b", @"C:\a\other.txt"],
            path => path == @"C:\b");

        Assert.Equal([@"C:\a", @"C:\b"], drop.Select(each => each.Folder));
        Assert.Equal(["note.txt", "other.txt"], drop[0].OnlyThese);
        Assert.Null(drop[1].OnlyThese);
    }

    [Fact]
    public void A_bare_name_with_no_folder_part_is_nothing()
    {
        // "setup.exe" alone points nowhere a game could be, and a drop is
        // not a place to explain that from.
        IReadOnlyList<string> folders = WhatWasDropped.AsFolders(["setup.exe"], _ => false);

        Assert.Empty(folders);
    }
}
