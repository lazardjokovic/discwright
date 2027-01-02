using System.Globalization;

using Avalonia.Data.Converters;

namespace DiscWright.LinuxApp;

/// <summary>
/// When something on the window is shown. The twins of the converters at the
/// end of App.xaml.cs in the Windows app, under the same names, which say what
/// each is for. They answer yes or no here, because that is what Avalonia asks.
/// </summary>
public abstract class WhatIsShown : IValueConverter
{
    protected abstract bool IsShown(object? value);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => IsShown(value);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Nothing changes by being shown or hidden.");
}

/// <summary>Shown when there is something to show.</summary>
public sealed class WhenAnything : WhatIsShown
{
    protected override bool IsShown(object? value) => value is string words ? !string.IsNullOrWhiteSpace(words) : value is not null;
}

/// <summary>Shown when something is true.</summary>
public sealed class WhenSo : WhatIsShown
{
    protected override bool IsShown(object? value) => value is true;
}
