using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DiscWright.LinuxApp;

/// <summary>
/// One thing out of a few, or none of them. The twin of PickOne in the
/// Windows app, which says why nothing is picked for somebody when the answer
/// destroys a disc.
/// </summary>
public partial class PickOne : Window
{
    private PickOne(string headline, string because, IEnumerable<string> choices, bool pickTheFirst)
    {
        Headline = headline;
        Because = because;
        Choices = [.. choices];

        InitializeComponent();
        DataContext = this;

        TheList.SelectedIndex = pickTheFirst ? 0 : -1;
        TheButton.IsEnabled = TheList.SelectedIndex >= 0;
    }

    public string Headline { get; }

    public string Because { get; }

    public IReadOnlyList<string> Choices { get; }

    /// <summary>
    /// Asks, and answers with the one chosen or with nothing. Written down
    /// like every yes or no, through the same log.
    /// </summary>
    internal static async Task<T?> From<T>(
        Window owner,
        string headline,
        string because,
        IReadOnlyList<T> choices,
        Func<T, string> describe,
        bool pickTheFirst = true)
        where T : class
    {
        PickOne asking = new(headline, because, choices.Select(describe), pickTheFirst);

        WorthAsking.Log.Write($"Asked: {headline} ({string.Join("; ", asking.Choices)})");

        int at = await asking.ShowDialog<int?>(owner) ?? -1;
        T? chosen = at >= 0 && at < choices.Count ? choices[at] : null;

        WorthAsking.Log.Write(chosen is null ? "Answered: none of them" : $"Answered: {asking.Choices[at]}");

        return chosen;
    }

    private void TakeThatOne(object? sender, RoutedEventArgs e)
    {
        if (TheList.SelectedIndex >= 0)
        {
            Close(TheList.SelectedIndex);
        }
    }

    private void NoneOfThem(object? sender, RoutedEventArgs e) => Close();

    // Heard while the window is still being made, before its button is there.
    private void SomethingWasChosen(object? sender, SelectionChangedEventArgs e) =>
        TheButton?.IsEnabled = TheList.SelectedIndex >= 0;
}
