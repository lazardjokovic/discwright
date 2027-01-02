using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// Every disc writer on the machine, and what is in it.
/// </summary>
/// <remarks>
/// <para>
/// The twin of <c>WindowsRecorders</c>. Which drives there are and whether they
/// write is read from the system. What is in one is asked of xorriso, and only
/// when there is a disc to ask about.
/// </para>
/// <para>
/// <strong>A drive that will not answer is not a fault.</strong> An empty tray
/// is the usual reason, and the answer carries why rather than throwing.
/// </para>
/// </remarks>
/// <param name="programs">Starts xorriso.</param>
/// <param name="drives">Asks a drive without moving its tray.</param>
/// <param name="log">Where the answers nobody can read are kept.</param>
/// <param name="xorriso">Where it is, or its name when it is the system's own.</param>
/// <param name="system">The system's root. Another folder in a test.</param>
public sealed class LinuxRecorders(
    IRunPrograms programs,
    IAskADrive drives,
    IKeepALog? log = null,
    string xorriso = XorrisoImageMaker.Program,
    string system = "/") : IFindRecorders
{
    private const string ItsOwnKindOfAccess = "-drive_access";

    private readonly IKeepALog _log = log ?? new NothingIsLogged();
    private string _onlyRead = string.Empty;

    public IReadOnlyList<Recorder> All()
    {
        string[] names;

        try
        {
            string blocks = Path.Combine(system, "sys", "block");

            names = Directory.Exists(blocks)
                ? [.. Directory.EnumerateFileSystemEntries(blocks, "sr*").Select(each => Path.GetFileName(each)!)]
                : [];
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            _log.Write($"The system would not list the drives: {wrong.Message}");
            return [];
        }

        // A drive that only reads is no writer, and is not listed. Listed as
        // one that gives no answer it was waited for, fifteen seconds before
        // every burn, and it was never going to have another one.
        if (WhichWrite() is HashSet<string> thatWrite)
        {
            SayWhichOnlyRead([.. names.Where(name => !thatWrite.Contains(name)).Order(StringComparer.Ordinal)]);
            names = [.. names.Where(thatWrite.Contains)];
        }

        // All at once, because xorriso takes two seconds for each and nobody
        // should wait longer for having a second drive.
        return
        [
            .. names.OrderBy(name => name.Length).ThenBy(name => name, StringComparer.Ordinal)
                .AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Clamp(names.Length, 1, 16))
                .Select(Ask)
        ];
    }

    /// <summary>Once for each answer, because the drives are looked at all day.</summary>
    private void SayWhichOnlyRead(string[] drives)
    {
        string said = string.Join(", ", drives.Select(drive => $"/dev/{drive} {NameOf(drive)}"));

        if (Interlocked.Exchange(ref _onlyRead, said) != said && said.Length > 0)
        {
            _log.Write($"Drives that cannot write: {said}.");
        }
    }

    private Recorder Ask(string drive)
    {
        string device = "/dev/" + drive;
        string name = NameOf(drive);

        Recorder Without(string why, bool empty = false) => new(device, device, name, 0, false, 0, [], why, empty);

        (WhatIsIn inside, string? refused) = drives.WhatIsInIt(device);

        switch (inside)
        {
            case WhatIsIn.Nothing:
                return Without("There is no disc in the drive.", empty: true);

            case WhatIsIn.TheTrayIsOpen:
                return Without("The tray is open.", empty: true);

            case WhatIsIn.ADiscBeingRead:
                return Without("The disc is still being read.");

            case WhatIsIn.NobodyKnows when refused is not null:
                return Without(refused);
        }

        List<string> said = TheAnswer(device, out string? why);

        if (why is not null)
        {
            return Without(why);
        }

        if (WhatADriveSaid.AboutTheDisc(said) is not var (kind, blank, free, speeds))
        {
            string wrong = WhatXorrisoSaid.WhatWentWrong(said);
            _log.Write($"xorriso made nothing of the disc in {device}: {wrong}");

            return Without(FirstLineOf(wrong));
        }

        return new Recorder(device, device, name, kind, blank, free, speeds);
    }

    /// <summary>
    /// Asks xorriso, changing nothing, and a disc somebody has open as well.
    /// </summary>
    /// <remarks>
    /// Left to itself xorriso wants the drive to itself, so a rewritable disc
    /// the desktop had opened could not be looked at and an erase was never
    /// offered. One from before 2023 has no other way, so it is asked its way.
    /// </remarks>
    private List<string> TheAnswer(string device, out string? why)
    {
        List<string> said = Run([ItsOwnKindOfAccess, "shared:readonly", .. TheQuestions(device)], out why);

        return WhatADriveSaid.ItDoesNotKnow(ItsOwnKindOfAccess, said) ? Run(TheQuestions(device), out why) : said;
    }

    private List<string> Run(IReadOnlyList<string> arguments, out string? why)
    {
        List<string> said = [];
        why = null;

        try
        {
            _ = programs.Run(xorriso, arguments, said.Add, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or IOException)
        {
            // No xorriso. The image cannot be made without it either, and
            // that is said, with the line to type, before anything is built.
            why = wrong.Message;
        }

        return said;
    }

    private static IReadOnlyList<string> TheQuestions(string device) =>
        ["-outdev", device, "-toc", "-list_speeds", "-list_profiles", "out"];

    /// <summary>
    /// The drives that write, from the system's own table, or null where it
    /// has none and every drive has to be asked.
    /// </summary>
    private HashSet<string>? WhichWrite()
    {
        try
        {
            string[][] table =
            [
                .. File.ReadAllLines(Path.Combine(system, "proc", "sys", "dev", "cdrom", "info"))
                    .Select(line => line.Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            ];

            string[]? names = table.FirstOrDefault(row => row is ["drive name:", ..]);

            if (names is null)
            {
                return null;
            }

            return
            [
                .. table.Where(row => row.Length == names.Length && row[0].StartsWith("Can write", StringComparison.Ordinal))
                    .SelectMany(row => names.Where((_, at) => at > 0 && row[at] == "1"))
            ];
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The make and model, without the spaces a drive fills them up with.</summary>
    private string NameOf(string drive)
    {
        string Read(string what)
        {
            try
            {
                return File.ReadAllText(Path.Combine(system, "sys", "block", drive, "device", what));
            }
            catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }

        string name = string.Join(' ', $"{Read("vendor")} {Read("model")}".Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return name.Length > 0 ? name : "a drive";
    }

    private static string FirstLineOf(string said) =>
        said.Split('\r', '\n', StringSplitOptions.RemoveEmptyEntries) is [string first, ..] ? first : "xorriso said nothing.";
}
