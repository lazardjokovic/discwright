using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The short guide laid over the window: everything dimmed but what the step
/// is about, and the bubble beside that.
/// </summary>
/// <remarks>
/// <para>
/// An adorner, which WPF draws over a window's content, so the window itself
/// has nothing added to it and is the same window when this is gone.
/// </para>
/// <para>
/// What is lit can be pressed. It is the real button, and a guide that points
/// at one and holds it down would teach that it does nothing. Everything
/// dimmed can not be.
/// </para>
/// </remarks>
internal sealed class TheGuideOnTheWindow : Adorner
{
    private const double RoomRoundIt = 6;

    private readonly Window _window;
    private readonly TheShortGuide _guide;
    private readonly TheGuideBubble _bubble;
    private readonly IInputElement? _hadTheKeyboard = Keyboard.FocusedElement;
    private readonly Brush _dim = new SolidColorBrush(Colors.Black) { Opacity = 0.58 };
    private IReadOnlyList<FrameworkElement> _about = [];
    private Rect _lit = Rect.Empty;

    private TheGuideOnTheWindow(Window window, UIElement over, TheShortGuide guide)
        : base(over)
    {
        _window = window;
        _guide = guide;
        _bubble = new TheGuideBubble(guide);
        AddVisualChild(_bubble);
        AddLogicalChild(_bubble);
        _dim.Freeze();

        // Somebody dragging a folder in is doing what the first step says,
        // and the list under this has to be able to take it.
        AllowDrop = true;
        DragEnter += (_, _) => _guide.Close();
    }

    protected override int VisualChildrenCount => 1;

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

    private static TheGuideOnTheWindow? PutOn(Window window, TheShortGuide guide)
    {
        // The content's parent and not the content, whose margin would stay
        // light round the edge of the window.
        if (window.Content is not Visual content
            || VisualTreeHelper.GetParent(content) is not UIElement whole
            || AdornerLayer.GetAdornerLayer(whole) is not AdornerLayer layer)
        {
            return null;
        }

        TheGuideOnTheWindow on = new(window, whole, guide);
        layer.Add(on);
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
        AdornerLayer.GetAdornerLayer(AdornedElement)?.Remove(this);

        if (hadIt)
        {
            _hadTheKeyboard?.Focus();
        }
    }

    private void ShowTheStep()
    {
        _about = [.. _guide.WhatItIsAbout().Select(id => Find(_window, id)).OfType<FrameworkElement>()];
        BringIntoSight();
    }

    /// <summary>The last first, so that the first is certainly in sight.</summary>
    private void BringIntoSight()
    {
        foreach (FrameworkElement each in _about.Where(each => each.IsVisible).Reverse())
        {
            each.BringIntoView();
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    private void TheWindowIsAnotherSize(object sender, SizeChangedEventArgs e) => BringIntoSight();

    private void SomethingMoved(object? sender, EventArgs e)
    {
        Rect now = WhereThatIs();

        if (now != _lit)
        {
            _lit = now;
            InvalidateArrange();
            InvalidateVisual();
        }
    }

    // Not the preview of the key: an open dropdown is shut by Escape first.
    private void AKeyInTheWindow(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _guide.Close();
        }
    }

    /// <summary>What the step is about, in the window, and only the part in sight.</summary>
    private Rect WhereThatIs()
    {
        Rect all = Rect.Empty;

        foreach (FrameworkElement each in _about.Where(each => each.IsVisible && each.ActualWidth > 0))
        {
            Rect its = Of(each);

            for (DependencyObject? up = each; up is not null; up = VisualTreeHelper.GetParent(up))
            {
                if (up is ScrollContentPresenter seenThrough)
                {
                    its.Intersect(Of(seenThrough));
                }
            }

            all.Union(its);
        }

        if (all.IsEmpty)
        {
            return all;
        }

        all.Inflate(RoomRoundIt, RoomRoundIt);
        all.Intersect(new Rect(AdornedElement.RenderSize));

        return all;
    }

    private Rect Of(UIElement each) => each.TransformToVisual(AdornedElement).TransformBounds(new Rect(each.RenderSize));

    private static FrameworkElement? Find(DependencyObject under, string id)
    {
        for (int at = 0; at < VisualTreeHelper.GetChildrenCount(under); at++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(under, at);

            if (child is FrameworkElement itself && AutomationProperties.GetAutomationId(child) == id)
            {
                return itself;
            }

            if (Find(child, id) is FrameworkElement inside)
            {
                return inside;
            }
        }

        return null;
    }

    protected override Visual GetVisualChild(int index) => _bubble;

    protected override Size MeasureOverride(Size constraint)
    {
        _bubble.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        return AdornedElement.RenderSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size its = _bubble.DesiredSize;
        WhereTheBubbleGoes place = Place(finalSize);
        _bubble.Arrange(new Rect(new Point(place.Left, place.Top), its));

        return finalSize;
    }

    /// <summary>Beside what is lit, or in the middle when that is not on the window just now.</summary>
    private WhereTheBubbleGoes Place(Size whole)
    {
        Rect about = _lit.IsEmpty ? new Rect(whole.Width / 2, whole.Height / 3, 0, 0) : _lit;

        return WhereTheBubbleGoes.Beside(
            (about.Left, about.Top, about.Right, about.Bottom),
            _bubble.DesiredSize.Width, _bubble.DesiredSize.Height, whole.Width, whole.Height);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        Geometry whole = new RectangleGeometry(new Rect(AdornedElement.RenderSize));

        if (_lit.IsEmpty)
        {
            drawingContext.DrawGeometry(_dim, null, whole);
            return;
        }

        Geometry lit = new RectangleGeometry(_lit, 5, 5);
        drawingContext.DrawGeometry(_dim, null, new CombinedGeometry(GeometryCombineMode.Exclude, whole, lit));
        drawingContext.DrawGeometry(null, new Pen((Brush)FindResource("TheGuidesRing"), 3), lit);

        WhereTheBubbleGoes place = Place(AdornedElement.RenderSize);
        double tip = place.IsUnder ? _lit.Bottom + 3 : _lit.Top - 3;
        double foot = place.IsUnder ? place.Top + 1 : place.Top + _bubble.DesiredSize.Height - 1;
        PathFigure arrow = new(new Point(place.PointsAt, tip), [new PolyLineSegment([new Point(place.PointsAt - 10, foot), new Point(place.PointsAt + 10, foot)], false)], true);
        drawingContext.DrawGeometry((Brush)_bubble.FindResource("Panel"), null, new PathGeometry([arrow]));
    }
}
