using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Which games share one button of the menu, and what it says, while somebody
/// is deciding. Nothing on the disc changes until it is taken.
/// </summary>
public sealed class OneButtonForSeveral : INotifyPropertyChanged
{
    private string _words;
    private bool _typed;

    /// <param name="games">Every game on the list, in its order.</param>
    /// <param name="about">The one that was asked about, which starts ticked with those that share its button.</param>
    internal OneButtonForSeveral(IReadOnlyList<GameFolder> games, int about)
    {
        string? now = games[about].Under;

        Games =
        [
            .. games.Select((game, at) => new AVersionToTick(
                game.Name, at == about || (now is not null && game.Under == now), now is not null && game.Under == now))
        ];

        _typed = now is not null;
        _words = now ?? WhatTheyShare();

        foreach (AVersionToTick each in Games)
        {
            each.PropertyChanged += (_, _) => TickedOrNot();
        }
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Every game on the list, each with its tick.</summary>
    public IReadOnlyList<AVersionToTick> Games { get; }

    /// <summary>
    /// What the button will say. Follows the ticks until somebody types in it.
    /// </summary>
    public string Words
    {
        get => _words;
        set
        {
            _typed = true;
            _words = value;
            Say(nameof(Words));
            Say(nameof(WhatItWillDo));
            Say(nameof(CanTakeIt));
        }
    }

    /// <summary>The same, as it goes on the menu: on one line and never too long, or nothing.</summary>
    internal string? WordsOfTheButton => MenuLook.TidiedHeading(_words);

    /// <summary>Whether enough are ticked for a button to be shared.</summary>
    public bool SharesOne => Games.Count(each => each.IsTicked) > 1;

    /// <summary>Whether the big button may be pressed: not while a shared button would say nothing, nor when nothing would change.</summary>
    public bool CanTakeIt => SharesOne ? WordsOfTheButton is not null : Games.Any(each => each.WasTicked);

    /// <summary>What the big button says, which is what it does.</summary>
    public string WhatTheButtonSays => SharesOne || !Games.Any(each => each.WasTicked) ? "Put them under one button" : "Give each its own button";

    /// <summary>What the menu will be like, in a sentence or two.</summary>
    public string WhatItWillDo => !SharesOne
        ? "Tick the other versions of the same game. With one ticked, every game keeps a button of its own."
        : WordsOfTheButton is not string words
            ? "The button needs something to say."
            : $"The main menu gets one button, {words}. Pressing it shows a button for each of the {Games.Count(each => each.IsTicked)}, and each is installed and played by itself.";

    private void TickedOrNot()
    {
        if (!_typed)
        {
            _words = WhatTheyShare();
            Say(nameof(Words));
        }

        Say(nameof(SharesOne));
        Say(nameof(CanTakeIt));
        Say(nameof(WhatTheButtonSays));
        Say(nameof(WhatItWillDo));
    }

    private string WhatTheyShare() => WhatNamesShare.Of([.. Games.Where(each => each.IsTicked).Select(each => each.Name)]);

    private void Say(string what) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(what));
}

/// <summary>One game of the list, ticked when it shares the button.</summary>
public sealed class AVersionToTick(string name, bool ticked, bool was) : INotifyPropertyChanged
{
    private bool _ticked = ticked;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The game's name.</summary>
    public string Name { get; } = name;

    /// <summary>Whether it was under this button when the question was asked.</summary>
    internal bool WasTicked { get; } = was;

    /// <summary>Whether it shares the button.</summary>
    public bool IsTicked
    {
        get => _ticked;
        set
        {
            if (value != _ticked)
            {
                _ticked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTicked)));
            }
        }
    }
}
