using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using DiscWright.Linux;
using DiscWright.Machine;
using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// The last step of an update on Linux: an AppImage that takes its own place,
/// and the script of the other download run again.
/// </summary>
/// <remarks>
/// With real files, a real shell and small stand-ins for the two downloads.
/// The real ones, fetched by the real program, are tried on the test machine.
/// </remarks>
[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
public sealed class ANewOnePutInOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw new one ").FullName;
    private readonly List<string> _opened = [];

    private string At(params string[] parts) => Path.Combine([_folder, .. parts]);

    private string AFile(string content, params string[] parts)
    {
        string file = At(parts);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        return file;
    }

    public void Dispose()
    {
        foreach (string folder in Directory.EnumerateDirectories(_folder, "*", SearchOption.AllDirectories))
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        Directory.Delete(_folder, recursive: true);
    }

    private AnAppImageReplacesItself Image(string file) =>
        new(file, At("opened"), At("opened", "usr", "bin", "DiscWright"), _opened.Add);

    [Fact]
    public void An_AppImage_gives_its_name_and_its_place_to_the_new_one_and_opens_it()
    {
        string old = AFile("the old one", "apps", "My DiscWright.AppImage");
        File.SetUnixFileMode(old, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead);
        AnAppImageReplacesItself image = Image(old);

        Assert.True(image.CanReplaceThisCopy);

        // The one that runs has its file open, and keeps what was in it.
        using StreamReader running = new(old);
        image.Begin(AFile("the new one", "down", image.TheFileFor("9.9")));

        Assert.Equal("the new one", File.ReadAllText(old));
        Assert.Equal("the old one", running.ReadToEnd());
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead,
            File.GetUnixFileMode(old));
        Assert.Equal([old], Directory.GetFileSystemEntries(At("apps")));
        Assert.Equal([old], _opened);
    }

    [Fact]
    public void Opened_through_a_link_it_is_the_file_that_is_replaced_and_not_the_link()
    {
        string old = AFile("the old one", "apps", "d.AppImage");
        Directory.CreateDirectory(At("desk"));
        File.CreateSymbolicLink(At("desk", "link"), old);

        Image(At("desk", "link")).Begin(AFile("the new one", "down"));

        Assert.Equal("the new one", File.ReadAllText(old));
        Assert.Equal(old, new FileInfo(At("desk", "link")).LinkTarget);
    }

    [Fact]
    public void A_new_one_that_cannot_be_copied_leaves_the_old_one_and_nothing_else()
    {
        string old = AFile("the old one", "apps", "d.AppImage");

        Assert.ThrowsAny<IOException>(() => Image(old).Begin(At("gone")));

        Assert.Equal("the old one", File.ReadAllText(old));
        Assert.Equal([old], Directory.GetFileSystemEntries(At("apps")));
        Assert.Empty(_opened);
    }

    [Fact]
    public void In_a_folder_nobody_may_write_to_only_the_page_is_offered()
    {
        string old = AFile("the old one", "apps", "d.AppImage");
        File.SetUnixFileMode(At("apps"), UnixFileMode.UserRead | UnixFileMode.UserExecute);

        Assert.False(Image(old).CanReplaceThisCopy);
    }

    [Theory]
    [InlineData("/opened/usr/bin/DiscWright", "/opened", true)]
    [InlineData("/opened/usr/bin/DiscWright", "/opened/", true)]
    [InlineData("/opened/usr/bin/DiscWright", "/open", false)]
    [InlineData("/home/somebody/DiscWright", "/opened", false)]
    [InlineData("/home/somebody/DiscWright", "", false)]
    [InlineData("/home/somebody/DiscWright", null, false)]
    public void Another_programs_AppImage_is_never_taken_for_this_one(string program, string? openedAt, bool isThisOne)
    {
        string terminal = AFile("a terminal", "terminal.AppImage");
        string? Variable(string name) => name switch { "APPIMAGE" => terminal, "APPDIR" => openedAt, _ => null };

        IPutANewOneIn how = HowThisCopyCameHere.Looked(Variable, program, new RunningPrograms());

        Assert.Equal(isThisOne, how is AnAppImageReplacesItself);
        Assert.Equal(isThisOne ? "DiscWright-x86_64.AppImage" : "DiscWright-linux-x64.tar.gz", how.TheFileFor("9.9"));
    }

    private string Program => At("home", ".local", "bin", "DiscWright");

    private string Entry => At("home", ".local", "share", "applications", HowThisCopyCameHere.TheMenuEntry);

    private TheTarballsInstallerPutsItIn Installed() => new(Program, Entry, new RunningPrograms(), _opened.Add);

    private void TheScriptPutItHere()
    {
        AFile("the old one", "home", ".local", "bin", "DiscWright");
        AFile($"[Desktop Entry]\nName=DiscWright\nExec=\"{Program}\" %F\n", "home", ".local", "share", "applications", HowThisCopyCameHere.TheMenuEntry);
    }

    private string Packed(string script, string called = TheTarballsInstallerPutsItIn.TheScript)
    {
        string file = At("down", "DiscWright-linux-x64.tar.gz");
        Directory.CreateDirectory(At("down"));

        using GZipStream packing = new(File.Create(file), CompressionLevel.Fastest);
        using TarWriter tar = new(packing);

        foreach ((string name, string content) in new[] { (called, script), ("DiscWright/DiscWright", "the new one") })
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)) });
        }

        return file;
    }

    [Fact]
    public void The_new_ones_own_script_is_run_beside_what_came_with_it_and_then_it_is_opened()
    {
        TheScriptPutItHere();
        Assert.True(Installed().CanReplaceThisCopy);

        string download = Packed($"cp \"$(dirname \"$0\")/DiscWright\" \"{Program}\"");

        // Twice, because a first try can have left its folder there.
        Installed().Begin(download);
        Installed().Begin(download);

        Assert.Equal("the new one", File.ReadAllText(Program));
        Assert.Equal([Program, Program], _opened);
    }

    [Fact]
    public void A_script_that_fails_is_said_with_its_own_words_and_nothing_is_opened()
    {
        TheScriptPutItHere();

        InvalidOperationException wrong = Assert.Throws<InvalidOperationException>(
            () => Installed().Begin(Packed("echo no room here >&2; exit 3")));

        Assert.Equal("The installer ended with 3: no room here", wrong.Message);
        Assert.Empty(_opened);
    }

    [Theory]
    [InlineData("somewhere/else.sh")]
    [InlineData("../../install.sh")]
    public void A_download_that_is_not_laid_out_as_ours_runs_nothing(string script)
    {
        TheScriptPutItHere();

        Assert.ThrowsAny<IOException>(() => Installed().Begin(Packed($"touch \"{At("ran")}\"", script)));

        Assert.False(File.Exists(At("ran")));
        Assert.False(File.Exists(At("install.sh")));
        Assert.Empty(_opened);
    }

    [Fact]
    public void A_copy_the_script_did_not_put_there_is_offered_the_page()
    {
        // Unpacked and started where it lies, with no entry at all.
        Assert.False(Installed().CanReplaceThisCopy);

        // And one beside an installed one.
        TheScriptPutItHere();
        string beside = AFile("another", "home", "Downloads", "DiscWright");

        Assert.False(new TheTarballsInstallerPutsItIn(beside, Entry, new RunningPrograms(), _opened.Add).CanReplaceThisCopy);
        Assert.False(new TheTarballsInstallerPutsItIn(null, Entry, new RunningPrograms(), _opened.Add).CanReplaceThisCopy);
    }

    [Fact]
    public void An_installed_one_nobody_may_replace_is_offered_the_page()
    {
        TheScriptPutItHere();
        File.SetUnixFileMode(Path.GetDirectoryName(Program)!, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        Assert.False(Installed().CanReplaceThisCopy);
    }

    [Theory]
    [InlineData(null, "/home/x/.local/share/applications/com.discwright.DiscWright.desktop")]
    [InlineData("/data", "/data/applications/com.discwright.DiscWright.desktop")]
    public void The_entry_is_looked_for_where_the_script_writes_it(string? data, string where) =>
        Assert.Equal(where, WhereLinuxKeepsThings.InTheMenu(
            name => name switch { "HOME" => "/home/x", "XDG_DATA_HOME" => data, _ => null }, HowThisCopyCameHere.TheMenuEntry));

    [Fact]
    public void The_new_one_is_told_nothing_of_the_AppImage_the_old_one_ran_out_of()
    {
        string? before = Environment.GetEnvironmentVariable("APPIMAGE");

        try
        {
            Environment.SetEnvironmentVariable("APPIMAGE", "/old");

            Assert.DoesNotContain("APPIMAGE", HowThisCopyCameHere.Started("/x").Environment.Keys);
            Assert.Contains("PATH", HowThisCopyCameHere.Started("/x").Environment.Keys);
        }
        finally
        {
            Environment.SetEnvironmentVariable("APPIMAGE", before);
        }
    }

    /// <remarks>
    /// The names stand in the program and in the scripts that make the
    /// downloads. A download called otherwise would never be offered, and
    /// another line in the entry would make every installed copy a stranger.
    /// </remarks>
    [Fact]
    public void The_download_and_what_its_script_writes_are_what_the_program_looks_for()
    {
        string makes = File.ReadAllText(DiscWright.Tests.Repository.File("tools", "make-the-linux-tarball.sh"));
        string installs = File.ReadAllText(DiscWright.Tests.Repository.File("packaging", "linux", "install.sh"));

        Assert.Contains("tarball=artifacts/" + TheTarballsInstallerPutsItIn.TheDownload + "\n", makes, StringComparison.Ordinal);
        Assert.Contains("folder=artifacts/linux-tarball/DiscWright\n", makes, StringComparison.Ordinal);
        Assert.Contains("APP_ID=" + Path.GetFileNameWithoutExtension(HowThisCopyCameHere.TheMenuEntry) + "\n", installs, StringComparison.Ordinal);
        Assert.Contains("|Exec=\\\"$PROGRAM\\\" %F|", installs, StringComparison.Ordinal);
        Assert.Contains("\"$APPS/$APP_ID.desktop\"", installs, StringComparison.Ordinal);
    }
}
