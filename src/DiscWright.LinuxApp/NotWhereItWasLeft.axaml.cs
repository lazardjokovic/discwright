using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// What an opened project named that is no longer where it was. What is found
/// again, and what is asked about it, is the screen's: Areas/WhatOpeningFound.
/// </summary>
public partial class NotWhereItWasLeft : UserControl
{
    public NotWhereItWasLeft() => InitializeComponent();

    /// <summary>What asks for files and folders is the list's, which this is part of.</summary>
    private IAskTheDesktop Desktop => this.FindAncestorOfType<TheListOfGames>()!.Desktop;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    private void PutTheNoticeAside(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string which } && DataContext is MakeADisc screen)
        {
            screen.Notices.PutAside(which);
        }
    }

    private async void FindIt(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: AGameNotFound missing } || DataContext is not MakeADisc screen)
        {
            return;
        }

        if (await WhichFolder($"Where is {missing.Name} now? Its folder, or the one your games are in", missing) is string folder)
        {
            await SayWhyNot(screen.Reopening.FindIt(
                missing, folder, LookingThroughThem, question => WorthAsking.Ask(TheWindow, question).Now()));
        }
    }

    private async void FindThemAll(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MakeADisc screen
            && screen.Reopening.NotFound.FirstOrDefault() is AGameNotFound first
            && await WhichFolder("Which folder are your games in now?", first) is string folder)
        {
            await SayWhyNot(screen.Reopening.FindThemAll(folder, LookingThroughThem));
        }
    }

    private IFileSystem? LookingThroughThem(IFileSystem disk, IReadOnlyList<string> folders) =>
        LookingThrough.Through(TheWindow, disk, folders).Now();

    private Task<string?> WhichFolder(string title, AGameNotFound nearWhere) =>
        Desktop.ForAFolder(TheWindow, title, TheNearestFolderThereIs(nearWhere.Folder));

    private Task SayWhyNot(Refusal? refusal) =>
        refusal is Refusal refused ? SayingSo.Explain(TheWindow, refused) : Task.CompletedTask;

    private void LeaveTheRestOff(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MakeADisc screen)
        {
            screen.Reopening.LeaveTheRestOff();
        }
    }

    private void LeaveItOff(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: AGameNotFound missing } && DataContext is MakeADisc screen)
        {
            screen.Reopening.LeaveItOff(missing);
        }
    }

    /// <summary>The nearest folder above where the game was that is still there, for the window to open in.</summary>
    private static string? TheNearestFolderThereIs(string folder)
    {
        for (string? at = Path.GetDirectoryName(folder.TrimEnd('\\', '/')); !string.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
        {
            if (Directory.Exists(at))
            {
                return at;
            }
        }

        return null;
    }
}
