using System.Diagnostics;

using DiscWright.Linux;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// The reader Linux uses, beside Windows' own answer, on programs of every
/// age and language. Only Windows can be asked, so it is not run on Linux.
/// </summary>
public sealed class WhatWindowsSaysOfThemToo
{
    [Fact]
    public void Both_read_the_same_out_of_every_program()
    {
        string[] programs =
        [
            WhatAWindowsProgramSaysOfItself.Fixture("with-product.exe"),
            WhatAWindowsProgramSaysOfItself.Fixture("no-product.exe"),
            .. Directory.EnumerateFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "*.dll"),
            .. Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll"),
            .. MoreOfThem()
        ];
        int named = 0;

        foreach (string path in programs)
        {
            FileVersionInfo windows = FileVersionInfo.GetVersionInfo(path);

            // Windows' own programs leave their names to a file beside them
            // for each language, and the answer comes out of that one.
            // Nobody who makes games does it.
            if (windows.OriginalFilename?.EndsWith(".mui", StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }

            IReadOnlyDictionary<string, string>? here = AVersionResource.StringsIn(path);

            foreach ((string key, string? says) in new[]
                     {
                         ("ProductName", windows.ProductName), ("FileDescription", windows.FileDescription),
                         ("Comments", windows.Comments), ("InternalName", windows.InternalName),
                         ("OriginalFilename", windows.OriginalFilename)
                     })
            {
                Assert.True((says ?? "") == (here?.GetValueOrDefault(key) ?? ""), $"{path}, {key}: Windows says \"{says}\" and here \"{here?.GetValueOrDefault(key)}\"");
            }

            Assert.Equal(new FileVersionFacts().ProductNameOf(path), new VersionResourceFacts().ProductNameOf(path));
            Assert.Equal(new FileVersionFacts().SaysItInstalls(path), new VersionResourceFacts().SaysItInstalls(path));
            named += string.IsNullOrEmpty(windows.ProductName) ? 0 : 1;
        }

        Assert.True(named > 100, $"Only {named} programs had a name.");
    }

    /// <summary>A folder of installers to ask about as well, when somebody names one.</summary>
    private static IEnumerable<string> MoreOfThem() =>
        Environment.GetEnvironmentVariable("DISCWRIGHT_PROGRAMS") is string folder
            ? Directory.EnumerateFiles(folder, "*.exe", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            : [];
}
