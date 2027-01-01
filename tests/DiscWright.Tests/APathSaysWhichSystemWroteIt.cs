using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// A path from Linux is read as Linux reads it and one from Windows as Windows
/// does, on either system, because a project made on one is opened on the other.
/// </summary>
/// <remarks>
/// These hold the same on both, which is the point of them. That a Windows
/// path comes out exactly as Windows itself has it is
/// <c>APathAsWindowsReadsIt</c>, which can only be asked there.
/// </remarks>
public sealed class APathSaysWhichSystemWroteIt
{
    [Theory]
    [InlineData("/home/me/Games/Duke 3D/setup_duke.exe", "setup_duke.exe", ".exe", "setup_duke", "/home/me/Games/Duke 3D", "/")]
    [InlineData(@"C:\Games\Duke 3D\setup_duke.exe", "setup_duke.exe", ".exe", "setup_duke", @"C:\Games\Duke 3D", @"C:\")]
    [InlineData(@"\\nas\games\Duke\setup.exe", "setup.exe", ".exe", "setup", @"\\nas\games\Duke", @"\\nas\games")]
    [InlineData("//nas/games/Duke/setup.exe", "setup.exe", ".exe", "setup", @"\\nas\games\Duke", @"\\nas\games")]
    [InlineData("/setup.exe", "setup.exe", ".exe", "setup", "/", "/")]
    [InlineData("/home/me/a.b/readme", "readme", "", "readme", "/home/me/a.b", "/")]
    [InlineData(@"C:\a.b\readme", "readme", "", "readme", @"C:\a.b", @"C:\")]
    [InlineData("/home//me///setup.exe", "setup.exe", ".exe", "setup", "/home/me", "/")]
    [InlineData(@"AUTORUN\menu.hta", "menu.hta", ".hta", "menu", "AUTORUN", "")]
    [InlineData("AUTORUN/menu.hta", "menu.hta", ".hta", "menu", "AUTORUN", "")]
    [InlineData("menu.hta", "menu.hta", ".hta", "menu", "", "")]
    public void It_comes_apart_where_its_own_system_divides_it(
        string path, string name, string ending, string bare, string folder, string root)
    {
        Assert.Equal(name, APath.GetFileName(path));
        Assert.Equal(ending, APath.GetExtension(path));
        Assert.Equal(bare, APath.GetFileNameWithoutExtension(path));
        Assert.Equal(folder, APath.GetDirectoryName(path));
        Assert.Equal(root, APath.GetPathRoot(path));
    }

    [Fact]
    public void A_file_on_Linux_may_have_a_backslash_or_a_colon_in_its_name()
    {
        Assert.Equal(@"odd\name.txt", APath.GetFileName(@"/home/me/odd\name.txt"));
        Assert.Equal("/home/me", APath.GetDirectoryName(@"/home/me/odd\name.txt"));
        Assert.Equal("a:b", APath.GetFileName("/home/me/a:b"));
        Assert.Equal("/home/me/a:b", APath.Combine("/home/me", "a:b"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData(@"C:\")]
    [InlineData("C:")]
    [InlineData(@"\\nas\games")]
    public void A_root_is_in_nothing(string root) => Assert.Null(APath.GetDirectoryName(root));

    [Theory]
    [InlineData("/stage", @"AUTORUN\menu.hta", "/stage/AUTORUN/menu.hta")]
    [InlineData("/stage/", "AUTORUN/menu.hta", "/stage/AUTORUN/menu.hta")]
    [InlineData("/", "disc", "/disc")]
    [InlineData(@"C:\stage", @"AUTORUN\menu.hta", @"C:\stage\AUTORUN\menu.hta")]
    [InlineData(@"C:\", "disc", @"C:\disc")]
    [InlineData("Add-ons", "patch.exe", @"Add-ons\patch.exe")]
    [InlineData("", "patch.exe", "patch.exe")]
    [InlineData("/home/me", "", "/home/me")]
    [InlineData("/home/me", @"D:\Games", @"D:\Games")]
    [InlineData(@"D:\Games", "/home/me", "/home/me")]
    public void A_place_on_the_disc_goes_under_a_folder_of_either_system(string folder, string place, string whole) =>
        Assert.Equal(whole, APath.Combine(folder, place));

    [Theory]
    [InlineData(@"C:\Games\", @"c:\games", true)]
    [InlineData("C:/Games", @"C:\Games", false)]
    [InlineData("/home/me/Games/", "/home/me/Games", true)]
    [InlineData("/home/me/Games", "/home/me/games", false)]
    [InlineData("/", "/", true)]
    public void Capitals_make_two_folders_on_Linux_and_one_on_Windows(string one, string other, bool same) =>
        Assert.Equal(same, APath.AreTheSame(one, other));

    [Theory]
    [InlineData(@"C:\Games\Duke\a.bin", @"c:\games\duke", true)]
    [InlineData(@"C:\Games\Duke 3D\a.bin", @"C:\Games\Duke", false)]
    [InlineData(@"C:\Games\Duke", @"C:\Games\Duke", false)]
    [InlineData("/games/Duke/a.bin", "/games/Duke/", true)]
    [InlineData("/games/Duke/a.bin", "/games/duke", false)]
    [InlineData("/games/Duke", "/", true)]
    public void Inside_a_folder_is_inside_it_and_not_beside_one_called_nearly_the_same(string path, string folder, bool inside) =>
        Assert.Equal(inside, APath.IsInside(path, folder));

    [Theory]
    [InlineData("D:", @"D:\")]
    [InlineData(@"D:\", @"D:\")]
    [InlineData("/media/me/STICK", "/media/me/STICK/")]
    [InlineData("/", "/")]
    public void The_top_of_a_drive_has_one_slash_at_its_end(string drive, string top) =>
        Assert.Equal(top, APath.WithASlashAtTheEnd(drive));

    [Theory]
    [InlineData(@"D:\Games\Duke", "/home/me/Games/Duke", @"D:\Games\Ion", "/home/me/Games/Ion")]
    [InlineData("/home/me/Games/Duke", @"D:\Games\Duke", "/home/me/Games/Ion", @"D:\Games\Ion")]
    [InlineData("/old/Duke", "/new/Duke", "/old/Ion", "/new/Ion")]
    [InlineData("/old/Duke", "/new/Duke", "/other/Ion", null)]
    public void Games_are_looked_for_beside_the_one_found_on_another_system_too(
        string was, string now, string other, string? where) =>
        Assert.Equal(where, WhereTheGamesAreNow.HadItMovedTheSame(was, now, other));

    [Theory]
    [InlineData("/home/me/out/disc", true)]
    [InlineData("/home/me/out/disc D2/", true)]
    [InlineData("/tmp/DiscWright preview/HOLLOW KNIGHT", true)]
    [InlineData("/home/me/DiscWright preview/HOLLOW KNIGHT", false)]
    [InlineData("/tmp/DiscWright preview/..", false)]
    [InlineData("/tmp/DiscWright preview/a/..", false)]
    [InlineData("/tmp/DiscWright preview", false)]
    [InlineData("/home/me/out/disc/..", false)]
    [InlineData("/home/me/Music", false)]
    [InlineData("/", false)]
    public void Only_what_DiscWright_made_may_be_emptied_on_Linux_too(string folder, bool may) =>
        Assert.Equal(may, WhatMayBeEmptied.Allows(folder, "/tmp"));

    [Fact]
    public void What_a_folder_holds_is_written_one_way_on_every_system()
    {
        string root = Directory.CreateTempSubdirectory("dwpath_").FullName;

        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Data", "music"));
            File.WriteAllText(Path.Combine(root, "Data", "music", "one.ogg"), "x");

            Assert.Equal([@"Data\music\one.ogg"], new WindowsFileSystem().List(root).Files.Select(file => file.RelativePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
