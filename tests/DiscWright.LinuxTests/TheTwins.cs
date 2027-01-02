// Where a shared test names the Windows side of a door, on Linux it means the
// Linux side. So the test is the same file on both, and asks both the same.

global using FileVersionFacts = DiscWright.Linux.VersionResourceFacts;
global using NamesWindowsKeeps = DiscWright.Linux.NamesLinuxKeeps;
global using WindowsImages = DiscWright.Linux.SkiaImages;
global using WindowsInstalledFonts = DiscWright.Linux.LinuxInstalledFonts;
global using WindowsStageWriter = DiscWright.Linux.LinuxStageWriter;

namespace DiscWright.Platform
{
    /// <summary>Only so that a shared test may say it uses this.</summary>
    internal static class NothingOfWindowsIsHere;
}

namespace DiscWright.Imaging
{
    /// <summary>Only so that a shared test may say it uses this.</summary>
    internal static class NothingOfWindowsIsHere;
}

namespace DiscWright.Burning
{
    /// <summary>Only so that a shared test may say it uses this.</summary>
    internal static class NothingOfWindowsIsHere;
}
