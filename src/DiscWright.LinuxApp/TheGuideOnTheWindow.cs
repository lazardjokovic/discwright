using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;
using Avalonia.Styling;
using Avalonia.VisualTree;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The short guide laid over the window: everything dimmed but what the step
/// is about, and the bubble beside that. The twin of TheGuideOnTheWindow in
/// the Windows app.
/// </summary>
/// <remarks>
/// It lies on the layer over the window's content, so the window itself has
/// nothing added to it. What is lit can be pressed: a guide that points at a
/// button and holds it down would teach that it does nothing. Everything
/// dimmed can not be.
/// </remarks>
internal sealed class TheGuideOnTheWindow : Control, ICustomHitTest
{
    private const double RoomRoundIt = 6;

    private static readonly IBrush Dim = new SolidColorBrush(Colors.Black, 0.58).ToImmutable();

    private readonly Window _window;
    private readonly TheShortGuide _guide;
    private readonly TheGuideBubble _bubble;
    private readonly IInputElement? _hadTheKeyboard;
    private IReadOnlyList<Control> _about = [];

    /// <summary>What is lit, or nothing when what the step is about is not on the window just now.</summary>
    private Rect? _lit;

    private TheGuideOnTheWindow(Window window, TheShortGuide guide)
    {
        _window = window;
        _guide = guide;
        _hadTheKeyboard = window.FocusManager?.GetFocusedElement();
        _bubble = new TheGuideBubble(guide);
        VisualChildren.Add(_bubble);
        LogicalChildren.Add(_bubble);

        // Somebody dragging a folder in is doing what the first step says,
        // and the list under this has to be able to take it.
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragEnterEvent, (_, _) => _guide.Close());
    }

    /// <summary>Shows the guide over this window whenever it is open.</summary>
    internal static void Watch(Window window, TheShortGuide guide)
    {
        TheGuideOnTheWindow? there = null;

        guide.PropertyChanged += (_, _) =>
        {
            if (!guide.IsOpen)
            {
                there?.TakeOff();
                there = null;
            }
            else if (there is null)
            {
                there = PutOn(window, guide);
            }
            else
            {
                there.ShowTheStep();
                there._bubble.ReadTheStepOut();
            }
        };
    }

    /// <summary>A press goes through where it is lit. The bubble is asked before this is.</summary>
    public bool HitTest(Point point) => _lit is not Rect lit || !lit.Contains(point);

    private static TheGuideOnTheWindow? PutOn(Window window, TheShortGuide guide)
    {
        // The content's parent and not the content, whose margin would stay
        // light round the edge of the window.
        if ((window.Content as Visual)?.GetVisualParent() is not Visual whole || AdornerLayer.GetAdornerLayer(whole) is not AdornerLayer layer)
        {
            return null;
        }

        TheGuideOnTheWindow on = new(window, guide);
        AdornerLayer.SetAdornedElement(on, whole);
        layer.Children.Add(on);
        window.LayoutUpdated += on.SomethingMoved;
        window.SizeChanged += on.TheWindowIsAnotherSize;
        window.KeyDown += on.AKeyInTheWindow;
        on.ShowTheStep();

        return on;
    }

    private void TakeOff()
    {
        _window.LayoutUpdated -= SomethingMoved;
        _window.SizeChanged -= TheWindowIsAnotherSize;
        _window.KeyDown -= AKeyInTheWindow;
        bool hadIt = _bubble.IsKeyboardFocusWithin;
        (this.GetVisualParent() as AdornerLayer)?.Children.Remove(this);

        if (hadIt)
        {
            _hadTheKeyboard?.Focus();
        }
    }

    private void ShowTheStep()
    {
        _about = [.. _guide.WhatItIsAbout().Select(Find).OfType<Control>()];
        BringIntoSight();
    }

    /// <summary>The last first, so that the first is certainly in sight.</summary>
    private void BringIntoSight()
    {
        foreach (Control each in _about.Where(each => each.IsEffectivelyVisible).Reverse())
        {
            each.BringIntoView();
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    private void TheWindowIsAnotherSize(object? sender, SizeChangedEventArgs e) => BringIntoSight();

    private void SomethingMoved(object? sender, EventArgs e)
    {
        Rect? now = WhereThatIs();

        if (now != _lit)
        {
            _lit = now;
            InvalidateArrange();
            InvalidateVisual();
        }
    }

    // Once nobody else took it: an open dropdown is shut by Escape first.
    private void AKeyInTheWindow(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _guide.Close();
        }
    }

    /// <summary>What the step is about, in the window, and only the part in sight.</summary>
    private Rect? WhereThatIs()
    {
        Rect? all = null;

        foreach (Control each in _about.Where(each => each.IsEffectivelyVisible && each.Bounds.Width > 0))
        {
            Rect its = Of(each);

            foreach (ScrollContentPresenter seenThrough in each.GetVisualAncestors().OfType<ScrollContentPresenter>())
            {
                its = its.Intersect(Of(seenThrough));
            }

            if (its.Width > 0 && its.Height > 0)
            {
                all = all?.Union(its) ?? its;
            }
        }

        return all?.Inflate(RoomRoundIt).Intersect(new Rect(Bounds.Size));
    }

    private Rect Of(Visual each) =>
        each.TransformToVisual(this) is Matrix here ? new Rect(each.Bounds.Size).TransformToAABB(here) : default;

    private Control? Find(string id) =>
        _window.GetVisualDescendants().OfType<Control>().FirstOrDefault(each => AutomationProperties.GetAutomationId(each) == id);

    protected override Size MeasureOverride(Size availableSize)
    {
        _bubble.Measure(Size.Infinity);

        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        WhereTheBubbleGoes place = Place(finalSize);
        _bubble.Arrange(new Rect(new Point(place.Left, place.Top), _bubble.DesiredSize));

        return finalSize;
    }

    /// <summary>Beside what is lit, or in the middle when that is not on the window just now.</summary>
    private WhereTheBubbleGoes Place(Size whole)
    {
        Rect about = _lit ?? new Rect(whole.Width / 2, whole.Height / 3, 0, 0);

        return WhereTheBubbleGoes.Beside(
            (about.Left, about.Top, about.Right, about.Bottom),
            _bubble.DesiredSize.Width, _bubble.DesiredSize.Height, whole.Width, whole.Height);
    }

    public override void Render(DrawingContext context)
    {
        Geometry whole = new RectangleGeometry(new Rect(Bounds.Size));

        if (_lit is not Rect lit)
        {
            context.DrawGeometry(Dim, null, whole);
            return;
        }

        Geometry hole = new RectangleGeometry(lit, 5, 5);
        context.DrawGeometry(Dim, null, new CombinedGeometry(GeometryCombineMode.Exclude, whole, hole));
        context.DrawGeometry(null, new Pen(Brush("TheGuidesRing"), 3), hole);

        WhereTheBubbleGoes place = Place(Bounds.Size);
        double tip = place.IsUnder ? lit.Bottom + 3 : lit.Top - 3;
        double foot = place.IsUnder ? place.Top + 1 : place.Top + _bubble.DesiredSize.Height - 1;
        context.DrawGeometry(
            Brush("Panel"),
            null,
            new PolylineGeometry([new(place.PointsAt, tip), new(place.PointsAt - 10, foot), new(place.PointsAt + 10, foot)], isFilled: true));
    }

    /// <summary>Of the light look whichever one is worn, as the bubble is.</summary>
    private IBrush? Brush(string name) => this.TryFindResource(name, ThemeVariant.Light, out object? found) ? found as IBrush : null;
}
