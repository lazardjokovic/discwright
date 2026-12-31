using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The preview: the menu this project would get, written out for somebody to
/// look at before anything is built, and the same menu written beside the
/// page it is arranged in. The two buttons on the row under the plan.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Seeing the menu after burning a disc is
/// seeing it too late. So the discs are planned exactly as building would
/// plan them, every one of their menus is written to a temporary folder, and
/// the window opens one or all of them. A set asks first, one window or one
/// per disc, because somebody once took disc 1 of 2 for the whole answer.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether there is anything to preview, the
/// name of the folder a preview goes in, the menus the last preview wrote,
/// the question a set asks before any of them opens, and writing the menu,
/// for looking at or for arranging.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Whether the plan is sound and what it
/// would make, the project as it stands, the size, the name, the output
/// folder and the first game, and whether a file somebody chose has gone,
/// all asked of the screen. What writes the menu and what measures a file,
/// from the machine. The work, to say whether something is running and to
/// write what went wrong.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never plans: the plan is the
/// screen's, which this only asks. It never builds and never writes anywhere
/// but the temporary folder it is handed. It never takes what somebody
/// arranged into the project: the page hands that to the screen, whose
/// options it changes. The screen says when whether there is anything to
/// preview may have changed, asking this for it at the points it always did.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class ThePreview : INotifyPropertyChanged
{
    private readonly IShowTheMenu _writer;
    private readonly Func<string, long> _howBigIs;
    private readonly TheWork _work;
    private readonly Func<bool> _thePlanIsSound;
    private readonly Func<PlannedBuild?> _whatThePlanWouldMake;
    private readonly Func<Refusal?> _aChosenFileIsGone;
    private readonly Func<DiscProject> _asAProject;
    private readonly Func<Medium> _medium;
    private readonly Func<string> _label;
    private readonly Func<string> _outputFolder;
    private readonly Func<string?> _theFirstGame;

    /// <summary>The preview, handed what writes the menu and what it reads.</summary>
    /// <param name="writer">What writes a menu somebody can look at.</param>
    /// <param name="howBigIs">How big a file is, for planning the discs the menus are for.</param>
    /// <param name="work">Whether something is running, and where what went wrong is written.</param>
    /// <param name="thePlanIsSound">Whether the screen worked out a set of discs at all.</param>
    /// <param name="whatThePlanWouldMake">What that plan would make, or nothing.</param>
    /// <param name="aChosenFileIsGone">Why not, when a file somebody chose has gone since; otherwise nothing.</param>
    /// <param name="asAProject">The project as it stands.</param>
    /// <param name="medium">The size of disc.</param>
    /// <param name="label">The disc's name.</param>
    /// <param name="outputFolder">The folder the discs go into, which names the preview's folder.</param>
    /// <param name="theFirstGame">Where the first game is, or nothing when there is none.</param>
    internal ThePreview(
        IShowTheMenu writer,
        Func<string, long> howBigIs,
        TheWork work,
        Func<bool> thePlanIsSound,
        Func<PlannedBuild?> whatThePlanWouldMake,
        Func<Refusal?> aChosenFileIsGone,
        Func<DiscProject> asAProject,
        Func<Medium> medium,
        Func<string> label,
        Func<string> outputFolder,
        Func<string?> theFirstGame)
    {
        _writer = writer;
        _howBigIs = howBigIs;
        _work = work;
        _thePlanIsSound = thePlanIsSound;
        _whatThePlanWouldMake = whatThePlanWouldMake;
        _aChosenFileIsGone = aChosenFileIsGone;
        _asAProject = asAProject;
        _medium = medium;
        _label = label;
        _outputFolder = outputFolder;
        _theFirstGame = theFirstGame;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Whether there is anything to preview.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A preview is a menu written for every disc of the set, so it needs a
    /// set. With a file too big for the disc being aimed at there is no set
    /// and nothing to write, and the button used to stay lit and answer with
    /// a box saying so, word for word what the red line under the buttons
    /// had been saying all along.
    /// </para>
    /// <para>
    /// Build is already grey in that state and always has been, so the box
    /// could only ever come from here. Grey is the answer the rest of this
    /// window gives, and the red line is where the reason lives.
    /// </para>
    /// <para>
    /// Somewhere to put the ISO is not part of it. A preview is written to a
    /// temporary folder of its own and never goes near that one, so it is
    /// the plan this waits on rather than the whole of CanMakeIt.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// <para>
    /// There is nothing here about there being a game, because a plan with no
    /// games in it is not a sound plan: Reconsider says so in the one place
    /// that decides it. Saying it twice is two things to keep in step, and a
    /// mutation pass can prove the second one cannot be wrong, which is how
    /// this came to be one condition shorter.
    /// </para>
    /// <para>
    /// Somewhere to put the discs is deliberately not in it either. A preview
    /// writes into a temporary folder of its own and has never needed that
    /// one.
    /// </para>
    /// </remarks>
    public bool CanPreview => !_work.IsWorking && _thePlanIsSound();

    /// <summary>
    /// What to call the folder this project's preview goes in.
    /// </summary>
    /// <remarks>
    /// One per project, so previewing the same thing six times leaves one
    /// folder rather than six. The name is worked out here because this is
    /// what knows the label, where it builds to and what is on it.
    /// </remarks>
    public string WhereAPreviewWouldGo =>
        WhereAPreviewGoes.For(_label(), _outputFolder(), _theFirstGame());

    /// <summary>
    /// The menus the last preview wrote, in the order the discs would be
    /// burned, or nothing at all.
    /// </summary>
    /// <remarks>
    /// All of them, not the first, so the window can open one or every one,
    /// as the person answers. Every disc carries the manual and the extras
    /// since 2026-11-10, so disc 1 alone shows their buttons too.
    /// </remarks>
    public IReadOnlyList<string> ThePreviews { get; private set; } = [];

    /// <summary>
    /// Writes the menu this project would get, for somebody to look at.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Before anything is built</strong>, which is the whole point:
    /// seeing the menu after burning a disc is seeing it too late. So the
    /// discs are planned exactly as building would plan them, and every one of
    /// their menus is written out.
    /// </para>
    /// <para>
    /// It goes somewhere temporary. A preview is not an output and has no
    /// business sitting in the folder somebody keeps their discs in.
    /// </para>
    /// </remarks>
    public void PreviewTheMenu(string into)
    {
        if (!CanPreview)
        {
            return;
        }

        ThePreviews = [];
        _work.ItWentWrong = _aChosenFileIsGone();

        if (_work.ItWentWrong is not null)
        {
            Tell(nameof(ThePreviews));
            _work.Tell(nameof(TheWork.ItWentWrong));
            return;
        }

        try
        {
            switch (_writer.Write(_asAProject(), _medium(), _howBigIs, into))
            {
                case Outcome<IReadOnlyList<string>>.Ok(IReadOnlyList<string> where):
                    ThePreviews = where;
                    break;

                case Outcome<IReadOnlyList<string>>.No refused:
                    _work.ItWentWrong = refused.Refusal;
                    break;
            }
        }
        catch (TheFolderIsInUse held)
        {
            // A menu left open from the last preview, playing its tune.
            _work.ItWentWrong = Refusals.AMenuFromBeforeIsStillOpen(held.Folder);
        }
        catch (Exception nobodyExpected) when (nobodyExpected is not OperationCanceledException)
        {
            // A preview writes real files: the artwork and the music are
            // copied, and either of them can have been moved or renamed since
            // somebody chose it. Found by previewing a project whose tune was
            // not where it said: the FileNotFoundException went straight out
            // of here, past a window that catches nothing around this, and
            // took the program down with a stack trace in a box.
            _work.ItWentWrong = Refusals.SomethingNobodyExpected(
                "writing the preview", nobodyExpected.Message);
        }

        Tell(nameof(ThePreviews));
        _work.Tell(nameof(TheWork.ItWentWrong));
    }

    /// <summary>
    /// Writes the menu with the page it is arranged in beside it, and says
    /// where that page is, or nothing when it could not be written.
    /// </summary>
    /// <remarks>
    /// The prototype of December 2026. The same preview as
    /// <see cref="PreviewTheMenu"/>, by the same steps, so what is arranged is
    /// the menu this project would really get: its games, its picture, its
    /// font. What somebody arranges comes back through
    /// <see cref="TakeTheDesign"/>.
    /// </remarks>
    public string? ArrangeTheMenu(string into)
    {
        if (!CanPreview)
        {
            return null;
        }

        _work.ItWentWrong = _aChosenFileIsGone();

        if (_work.ItWentWrong is not null)
        {
            _work.Tell(nameof(TheWork.ItWentWrong));
            return null;
        }

        string? page = null;

        try
        {
            switch (_writer.WriteToArrange(_asAProject(), _medium(), _howBigIs, into))
            {
                case Outcome<IReadOnlyList<string>>.Ok(IReadOnlyList<string> where) when where.Count > 0:
                    page = System.IO.Path.Combine(
                        System.IO.Path.GetDirectoryName(where[0]) ?? into, WhatArrangesIsCalled);
                    break;

                case Outcome<IReadOnlyList<string>>.No refused:
                    _work.ItWentWrong = refused.Refusal;
                    break;
            }
        }
        catch (TheFolderIsInUse held)
        {
            // xniwo's box of 20 December 2026: a menu opened by Try it,
            // left open after its page was closed.
            _work.ItWentWrong = Refusals.AMenuFromBeforeIsStillOpen(held.Folder);
        }
        catch (Exception nobodyExpected) when (nobodyExpected is not OperationCanceledException)
        {
            // The same files as a preview, and the same ways for one of them
            // to have gone since it was chosen.
            _work.ItWentWrong = Refusals.SomethingNobodyExpected(
                "writing the menu to arrange", nobodyExpected.Message);
        }

        _work.Tell(nameof(TheWork.ItWentWrong));

        return page;
    }

    /// <summary>
    /// What a page written now would be written from, to tell whether one
    /// already open has fallen behind: see <see cref="DiscWright.Core.WhatAPageIsWrittenFrom"/>.
    /// </summary>
    /// <remarks>
    /// Asked for, not shown: nothing on the window is drawn from it, so it is
    /// not one of the things the window has to be told has changed.
    /// </remarks>
    public string WhatAPageWouldBeWrittenFrom() => DiscWright.Core.WhatAPageIsWrittenFrom.Of(_asAProject(), _medium().AsAPlan);

    /// <summary>The same, with the letters in the colour and the font given and the frame as given, and not as on the window.</summary>
    /// <param name="ink">The colour to count, or nothing for the letters' own.</param>
    /// <param name="noFrame">Whether to count the menu's window as having no frame.</param>
    /// <param name="font">The font to count.</param>
    public string WhatAPageWouldBeWrittenFrom(string? ink, bool noFrame, TheFontOfAMenu font)
    {
        DiscProject project = _asAProject();
        MenuLook look = (project.Options.Look ?? MenuLook.Plain) with { Ink = ink, NoFrame = noFrame, Font = font.Listed };
        DiscArtwork artwork = (project.Artwork ?? new DiscArtwork()) with { MenuFontPath = font.File };

        return DiscWright.Core.WhatAPageIsWrittenFrom.Of(
            project with { Options = project.Options with { Look = look.OrNothingWhenPlain() }, Artwork = artwork },
            _medium().AsAPlan);
    }

    /// <summary>The page a menu is arranged in, beside the menu. MenuWriter says the same, a layer below.</summary>
    public const string WhatArrangesIsCalled = "arrange.hta";

    /// <summary>
    /// What a preview that wrote so many menus asks before it opens any of
    /// them, or nothing when there is one.
    /// </summary>
    public AQuestion? WhatThePreviewAsks(int menus) => WhatAPreviewAsks.For(_whatThePlanWouldMake(), menus);

    /// <summary>What the preview button says when it is hovered.</summary>
    public const string APreviewOfASetAsksFirst =
        "A set asks first: one window, or one per disc. Every disc carries the manual and the extras.";

    /// <summary>Says again whether there is anything to preview.</summary>
    internal void TellCanPreview() => Tell(nameof(CanPreview));

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
