using System.Globalization;
using System.Text;

using DiscWright.Linux;

namespace DiscWright.Tests;

/// <summary>
/// The names inside a Windows program, read without Windows. What Windows
/// says of the same files is in <see cref="WhatWindowsSaysOfThemToo"/>.
/// </summary>
public sealed class WhatAWindowsProgramSaysOfItself : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("dw-says-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Its_name_comes_as_it_is_stored_and_none_is_none()
    {
        Assert.StartsWith("Fixture Game", new VersionResourceFacts().ProductNameOf(Fixture("with-product.exe")), StringComparison.Ordinal);
        Assert.Null(new VersionResourceFacts().ProductNameOf(Fixture("no-product.exe")));
    }

    [Fact]
    public void What_is_no_program_or_is_not_there_says_nothing()
    {
        string text = Path.Combine(_root, "a.exe");
        File.WriteAllText(text, "MZ and then only words");

        foreach (string path in new[] { text, Path.Combine(_root, "gone.exe"), _root })
        {
            Assert.Null(new VersionResourceFacts().ProductNameOf(path));
            Assert.False(new VersionResourceFacts().SaysItInstalls(path));
        }
    }

    [Fact]
    public void A_damaged_one_is_never_a_fault()
    {
        // A download that stopped, and a disc going bad: cut at every
        // length, and with every byte of it turned round.
        byte[] whole = File.ReadAllBytes(Fixture("with-product.exe"));

        for (int length = 0; length < whole.Length; length++)
        {
            _ = AVersionResource.StringsIn(new MemoryStream(whole, 0, length));
        }

        for (int at = 0; at < whole.Length; at++)
        {
            whole[at] ^= 0xFF;
            _ = AVersionResource.StringsIn(new MemoryStream(whole));
            whole[at] ^= 0xFF;
        }

        Assert.NotNull(AVersionResource.StringsIn(new MemoryStream(whole)));
    }

    [Theory]
    [InlineData("de-DE", new[] { 0x401, 0x409, 0x407 }, 0x407)]
    [InlineData("de-AT", new[] { 0x401, 0x409, 0x407 }, 0x407)]
    [InlineData("sr-Latn-RS", new[] { 0x401, 0x409, 0x407 }, 0x409)]
    [InlineData("de-DE", new[] { 0, 0x407 }, 0)]
    [InlineData("de-DE", new[] { 0x401, 0x411 }, 0x401)]
    public void One_in_several_languages_answers_in_the_one_Windows_takes(string asking, int[] languages, int taken)
    {
        CultureInfo before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(asking);

        try
        {
            Assert.Equal("Game " + taken, AVersionResource.StringsIn(AProgram(languages))!["ProductName"]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    public void One_that_keeps_all_it_installs_in_its_resources_is_read_too() =>
        Assert.Equal("Game 1033", AVersionResource.StringsIn(AProgram([0x409], inFront: 70 << 20))!["ProductName"]);

    /// <summary>
    /// The least of a program there can be: headers, and resources that hold
    /// one version for each language.
    /// </summary>
    private static MemoryStream AProgram(int[] languages, int inFront = 0)
    {
        const int Address = 0x1000, OnDisk = 0x400;
        byte[][] versions = [.. languages.Select(each => Block("VS_VERSION_INFO", [],
            Block("StringFileInfo", [], Block("040904E4", [],
                Block("FileVersion", Encoding.Unicode.GetBytes("1.0\0")),
                Block("ProductName", Encoding.Unicode.GetBytes($"Game {each}\0"))))))];

        MemoryStream tree = new();
        BinaryWriter to = new(tree);
        void Directory(int entries)
        {
            to.Write(new byte[12]);
            to.Write((ushort)0);
            to.Write((ushort)entries);
        }

        Directory(1);
        to.Write(16);
        to.Write(0x80000000u | 24);
        Directory(1);
        to.Write(1);
        to.Write(0x80000000u | 48);
        Directory(languages.Length);
        int leaves = 64 + (8 * languages.Length), data = leaves + (16 * languages.Length);

        for (int at = 0; at < languages.Length; at++)
        {
            to.Write(languages[at]);
            to.Write(leaves + (16 * at));
        }

        foreach (byte[] version in versions)
        {
            to.Write(Address + inFront + data);
            to.Write(version.Length);
            to.Write(0L);
            data += version.Length;
        }

        foreach (byte[] version in versions)
        {
            to.Write(version);
        }

        MemoryStream program = new();
        BinaryWriter all = new(program);
        void At(int where, params int[] numbers)
        {
            program.Position = where;
            Array.ForEach(numbers, all.Write);
        }

        At(0, 0x5A4D);
        At(0x3C, 0x80);
        At(0x80, 0x4550);
        At(0x86, 1);
        At(0x94, 224);
        At(0x98, 0x10B);
        At(0x98 + 92, 16);
        At(0x98 + 96 + 16, Address + inFront);
        At(0x98 + 224 + 8, inFront + (int)tree.Length, Address, inFront + (int)tree.Length, OnDisk);
        program.Position = OnDisk + inFront;
        all.Write(tree.ToArray());
        program.Position = 0;

        return program;
    }

    private static byte[] Block(string key, byte[] text, params byte[][] inside)
    {
        MemoryStream made = new();
        BinaryWriter to = new(made);
        void Rounded() => to.Write(new byte[(4 - (int)(made.Length % 4)) % 4]);

        to.Write((ushort)0);
        to.Write((ushort)(text.Length / 2));
        to.Write((ushort)1);
        to.Write(Encoding.Unicode.GetBytes(key + "\0"));
        Rounded();
        to.Write(text);
        Rounded();

        foreach (byte[] each in inside)
        {
            to.Write(each);
        }

        made.Position = 0;
        to.Write((ushort)made.Length);

        return made.ToArray();
    }

    internal static string Fixture(string name) => Repository.File("tests", "DiscWright.Tests", "fixtures", "pe", name);
}
