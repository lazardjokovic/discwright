using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// The links about the game that is picked: a manual, extras, add-ons and a
/// patch of its own, and its versions. What becomes of each is the screen's:
/// Areas/AttachingToAGame.
/// </summary>
public partial class ThePickedGamesOwn : UserControl
{
    public ThePickedGamesOwn() => InitializeComponent();

    /// <summary>What asks for files and folders is the list's, which this is part of.</summary>
    private IAskTheDesktop Desktop => this.FindAncestorOfType<TheListOfGames>()!.Desktop;

    private MakeADisc Screen => (MakeADisc)DataContext!;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    private async void AskAboutThePickedGamesVersions(object? sender, RoutedEventArgs e) =>
        await OneButtonForSeveralWindow.Ask(TheWindow, Screen, Screen.WhatIsSelected);

    private async void AddAManualToThePickedGame(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForFiles(TheWindow, "The manual of " + Screen.ThePickedGame, AKindOfFile.Of(AManual.ForThePicker))
            is { Count: > 0 } picked)
        {
            Screen.Attaching.AddTheGamesOwn([.. picked], GameExtraKind.Manual);
        }
    }

    private async void AttachAnAddOnToThePickedGame(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForFiles(
            TheWindow,
            "An add-on of " + Screen.ThePickedGame + ": a DLC, a patch, a mod",
            AKindOfFile.Of("Something that installs|*.exe;*.msi|Anything|*.*")) is { Count: > 0 } picked)
        {
            Screen.Attaching.AttachToThePickedGame([.. picked]);
        }
    }

    private async void AddExtrasToThePickedGame(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForAFolder(TheWindow, "An extra of " + Screen.ThePickedGame + ", one folder at a time") is string folder)
        {
            Screen.Attaching.AddTheGamesOwn([folder], GameExtraKind.Extra);
        }
    }

    private async void AddAPatchToThePickedGame(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForAFolder(
                TheWindow, "A patch of " + Screen.ThePickedGame + ": the folder of its files, one patch at a time") is string folder
            && Screen.Attaching.AddAPatchOfFiles(folder) is Refusal refused)
        {
            await SayingSo.Explain(TheWindow, refused);
        }
    }
}
