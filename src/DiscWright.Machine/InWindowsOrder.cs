using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// The order Windows hands a folder's files over in, kept on a disk that has
/// no order of its own.
/// </summary>
/// <remarks>
/// <para>
/// A Windows disk sorts every folder by name, so this program has always been
/// given the same list for the same folder. On Linux a folder comes back in
/// whatever order the disk keeps it, which is another one after copying it.
/// The files went onto a disc, and were read back off it, in that order.
/// Found on GitHub's Linux machine on 1 January 2027: of three files the last
/// one by name was read first.
/// </para>
/// <para>
/// A folder's own files come first, then those of the folders in it, one level
/// after the other. Letters are compared the way a Windows disk compares them,
/// as capitals. Two names that are the same but for that can only be on Linux,
/// and still have to come out one way round.
/// </para>
/// </remarks>
public sealed class InWindowsOrder : IComparer<ListedFile>
{
    public static readonly InWindowsOrder Comparer = new();

    public int Compare(ListedFile? one, ListedFile? other)
    {
        string[] first = Steps(one);
        string[] second = Steps(other);

        if (first.Length != second.Length)
        {
            return first.Length.CompareTo(second.Length);
        }

        for (int at = 0; at < first.Length; at++)
        {
            int order = string.Compare(first[at], second[at], StringComparison.OrdinalIgnoreCase);

            if (order == 0)
            {
                order = string.CompareOrdinal(first[at], second[at]);
            }

            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    private static string[] Steps(ListedFile? file) => file?.RelativePath.Split('/', '\\') ?? [];
}
