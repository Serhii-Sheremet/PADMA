using Microsoft.Maui.Controls;

namespace PADMA.UI;

public sealed class YogaBar : ContentView
{
    private readonly GraphicsView _graphics;
    private readonly YogaBarDrawable _drawable;

    public YogaBar()
    {
        _drawable = new YogaBarDrawable();
        _graphics = new GraphicsView
        {
            Drawable = _drawable,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        Content = _graphics;
    }

    /// <summary>
    /// Set on bars stacked without spacing: only the first bar in its parent layout draws a top line,
    /// the others share the bottom line of the bar above (two lines would read as one thick border).
    /// </summary>
    public static readonly BindableProperty SharedSeparatorsProperty =
        BindableProperty.Create(nameof(SharedSeparators), typeof(bool), typeof(YogaBar), false,
            propertyChanged: (b, o, n) => ((YogaBar)b).UpdateTopLine());

    public bool SharedSeparators
    {
        get => (bool)GetValue(SharedSeparatorsProperty);
        set => SetValue(SharedSeparatorsProperty, value);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        UpdateTopLine(); // the bar's position in its parent is known once it is laid out
    }

    private void UpdateTopLine()
    {
        var drawTopLine = !SharedSeparators || StackedBars.IsFirstInParent(this);
        if (_drawable.DrawTopLine == drawTopLine)
            return;

        _drawable.DrawTopLine = drawTopLine;
        _graphics.Invalidate();
    }

    public static readonly BindableProperty DayDateProperty =
        BindableProperty.Create(nameof(DayDate), typeof(DateTime), typeof(YogaBar),
            default(DateTime), propertyChanged: (b, o, n) =>
            {
                var bar = (YogaBar)b;
                bar._drawable.DayDate = (DateTime)n;
                bar._graphics.Invalidate();
            });

    public DateTime DayDate
    {
        get => (DateTime)GetValue(DayDateProperty);
        set => SetValue(DayDateProperty, value);
    }

    public static readonly BindableProperty StripeProperty =
        BindableProperty.Create(nameof(Stripe), typeof(YogaOverviewStripe), typeof(YogaBar),
            default(YogaOverviewStripe), propertyChanged: (b, o, n) =>
            {
                var bar = (YogaBar)b;
                bar._drawable.Stripe = (YogaOverviewStripe?)n;
                bar._graphics.Invalidate();
            });

    public YogaOverviewStripe? Stripe
    {
        get => (YogaOverviewStripe?)GetValue(StripeProperty);
        set => SetValue(StripeProperty, value);
    }
}
