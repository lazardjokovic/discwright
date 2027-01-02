using System.Globalization;

using Avalonia.Data;
using Avalonia.Data.Converters;

using DiscWright.ViewModels;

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

/// <summary>Shown when something is false.</summary>
public sealed class WhenNot : WhatIsShown
{
    protected override bool IsShown(object? value) => value is false;
}

/// <summary>Shown when there is nothing.</summary>
public sealed class WhenNothing : WhatIsShown
{
    protected override bool IsShown(object? value) => value is string words ? string.IsNullOrWhiteSpace(words) : value is null;
}

/// <summary>Shown when a count is zero.</summary>
public sealed class WhenNone : WhatIsShown
{
    protected override bool IsShown(object? value) => value is 0;
}

/// <summary>Shown when a count is more than zero.</summary>
public sealed class WhenSome : WhatIsShown
{
    protected override bool IsShown(object? value) => value is > 0;
}

/// <summary>How much room a row's name has, which the row works out from how wide the list is.</summary>
public sealed class HowWideANameIs : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [AThingOnTheDisc row, double list] ? row.HowWideTheNameIsIn(list) : BindingOperations.DoNothing;
}

/// <summary>As faded as a held box, for the words that stand in for an empty one.</summary>
public sealed class HeldBack : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is false ? 0.45 : 1.0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Nothing starts running by being faded.");
}
