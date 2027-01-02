using System.Globalization;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace DiscWright.LinuxApp;

/// <summary>
/// A box that writes in capitals whatever is typed or pasted into it, which
/// WPF's own text box can do and Avalonia's cannot.
/// </summary>
/// <remarks>
/// Only what somebody puts in by hand, as on Windows: a name that comes with
/// an opened project stands as it was saved. Made into capitals on the way in
/// and not once it is written: put right afterwards, the last letter stayed
/// small on the screen while the disc had it large.
/// </remarks>
public sealed class ABoxInCapitals : TextBox
{
    public ABoxInCapitals() => PastingFromClipboard += PasteInCapitals;

    /// <summary>Drawn as any other box.</summary>
    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (!e.Handled)
        {
            Write(e.Text);
            e.Handled = true;
        }
    }

    private void Write(string? text) => base.OnTextInput(new TextInputEventArgs
    {
        RoutedEvent = TextInputEvent,
        Source = this,
        Text = text?.ToUpper(CultureInfo.CurrentCulture),
    });

    private async void PasteInCapitals(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;

        if (TopLevel.GetTopLevel(this)?.Clipboard is IClipboard clipboard)
        {
            Write(await clipboard.TryGetTextAsync());
        }
    }
}
