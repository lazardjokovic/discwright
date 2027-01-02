using System.Text.Json;

namespace DiscWright.Linux;

/// <summary>
/// The folders Nextcloud and Dropbox keep the same on every computer of
/// somebody's, which is what OneDrive is on Windows.
/// </summary>
/// <remarks>
/// A disc is never suggested to go into one: it would be sent somewhere, many
/// gigabytes of it, without anybody having asked. Both clients write down
/// where they watch. What cannot be read counts as not there, because this
/// only ever chooses a suggestion.
/// </remarks>
public static class FoldersThatAreSynced
{
    /// <param name="home">The home folder.</param>
    /// <param name="settings">Where programs keep their settings, <c>~/.config</c> mostly.</param>
    public static IReadOnlyList<string> Of(string home, string settings) =>
        [.. Nextclouds(Path.Combine(settings, "Nextcloud", "nextcloud.cfg")), .. Dropboxes(Path.Combine(home, ".dropbox", "info.json"))];

    /// <summary>A line for each, such as <c>0\Folders\1\localPath=/home/me/Nextcloud/</c>.</summary>
    private static IEnumerable<string> Nextclouds(string file) =>
        (WhatIsIn(file) ?? string.Empty).Split('\n')
            .Select(line => line.Trim().Split('=', 2))
            .Where(each => each.Length == 2 && each[0].EndsWith(@"\localPath", StringComparison.Ordinal))
            .Select(each => AsAFolder(each[1]))
            .Where(each => each.Length > 0);

    /// <summary>An account for each, such as <c>{"personal": {"path": "/home/me/Dropbox"}}</c>.</summary>
    private static List<string> Dropboxes(string file)
    {
        List<string> found = [];

        try
        {
            using JsonDocument said = JsonDocument.Parse(WhatIsIn(file) ?? "{}");

            foreach (JsonProperty account in said.RootElement.EnumerateObject())
            {
                if (account.Value.ValueKind == JsonValueKind.Object
                    && account.Value.TryGetProperty("path", out JsonElement path)
                    && path.ValueKind == JsonValueKind.String
                    && AsAFolder(path.GetString()!) is { Length: > 0 } folder)
                {
                    found.Add(folder);
                }
            }
        }
        catch (Exception wrong) when (wrong is JsonException or InvalidOperationException)
        {
            // Not as Dropbox writes it.
        }

        return found;
    }

    private static string AsAFolder(string written) => written.Trim().TrimEnd('/');

    private static string? WhatIsIn(string file)
    {
        try
        {
            return File.Exists(file) ? File.ReadAllText(file) : null;
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
