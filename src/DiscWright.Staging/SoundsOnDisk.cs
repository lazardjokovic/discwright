using System.Collections.Concurrent;

using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// What an OGG chosen for the menu will take on a disc, and whether it can be
/// put there at all.
/// </summary>
/// <remarks>
/// Asked as one is chosen and again before anything is built. Found out only
/// when its turn came, a sound that cannot be read would end a build after an
/// hour of copying.
/// </remarks>
public static class SoundsOnDisk
{
    private static readonly ConcurrentDictionary<(string Path, long Bytes, DateTime Changed), long> Known = new();

    /// <summary>
    /// How big the WAV of an OGG will be. One that cannot be read counts as
    /// what it is, and is refused where it is chosen and where it is built.
    /// </summary>
    public static long HowBigAsAWave(string ogg)
    {
        FileInfo file = new(ogg);

        // The plan is made again at every tick, so it is read once.
        return Known.GetOrAdd((ogg, file.Length, file.LastWriteTimeUtc), _ =>
        {
            try
            {
                using FileStream held = Open(ogg);
                return OggAsAWave.HowBig(held);
            }
            catch (InvalidDataException)
            {
                return file.Length;
            }
        });
    }

    /// <summary>Why one sound cannot go on a disc, or nothing.</summary>
    public static Refusal? WhatIsWrongWith(string sound)
    {
        if (!OggAsAWave.IsOne(sound))
        {
            return null;
        }

        try
        {
            using FileStream held = Open(sound);
            OggAsAWave.HowBig(held);
            return null;
        }
        catch (InvalidDataException wrong)
        {
            return Refusals.ThatOggCannotBeRead(APath.GetFileName(sound), wrong.Message);
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return Refusals.ThatOggCannotBeRead(APath.GetFileName(sound), wrong.Message);
        }
    }

    /// <summary>The first of a project's sounds that cannot go on its disc, or nothing.</summary>
    /// <remarks>One that is not there is left to whoever says that.</remarks>
    public static Refusal? WhatIsWrong(DiscProject project) =>
        new[] { project.Extras?.MusicPath, project.Extras?.MoveSoundPath, project.Extras?.PressSoundPath }
            .Where(File.Exists)
            .Select(sound => WhatIsWrongWith(sound!))
            .FirstOrDefault(wrong => wrong is not null);

    private static FileStream Open(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: 65536);
}
