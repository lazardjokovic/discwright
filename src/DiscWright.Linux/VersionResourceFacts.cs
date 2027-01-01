using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// What a Windows program says about itself, on a machine where nothing else
/// will read it.
/// </summary>
/// <remarks>
/// The Linux side of <c>FileVersionFacts</c>, and it answers the same way: the
/// name as stored, or null when there is none worth having, so the recogniser
/// falls back on the file's own name exactly as it does on Windows.
/// </remarks>
public sealed class VersionResourceFacts : IFileFacts
{
    public string? ProductNameOf(string path) =>
        AVersionResource.StringsIn(path)?.GetValueOrDefault("ProductName") is string reported
        && !string.IsNullOrWhiteSpace(reported) ? reported : null;

    public bool SaysItInstalls(string path) =>
        AVersionResource.StringsIn(path) is IReadOnlyDictionary<string, string> says
        && AnInstallerFromAnotherShop.IsSaidToInstall(
            WhereItWouldSaySo.Select(says.GetValueOrDefault));

    private static readonly string[] WhereItWouldSaySo =
        ["FileDescription", "Comments", "ProductName", "InternalName", "OriginalFilename"];
}
