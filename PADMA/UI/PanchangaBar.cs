using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace PADMA.UI
{
    public class PanchangaBar : ContentView
    {
        private readonly GraphicsView _graphicsView;
        private readonly PanchangaBarDrawable _drawable;

        public PanchangaBar()
        {
            _drawable = new PanchangaBarDrawable();
            _graphicsView = new GraphicsView
            {
                Drawable = _drawable,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            Content = _graphicsView;
        }

        /// <summary>
        /// Set on bars stacked without spacing: only the first bar in its parent layout draws a top line,
        /// the others share the bottom line of the bar above (two lines would read as one thick border).
        /// </summary>
        public static readonly BindableProperty SharedSeparatorsProperty =
            BindableProperty.Create(nameof(SharedSeparators), typeof(bool), typeof(PanchangaBar), false,
                propertyChanged: (b, o, n) => ((PanchangaBar)b).UpdateTopLine());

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
            _graphicsView.Invalidate();
        }

        public static readonly BindableProperty DayDateProperty =
            BindableProperty.Create(
                nameof(DayDate),
                typeof(DateTime),
                typeof(PanchangaBar),
                default(DateTime),
                propertyChanged: OnDayDateChanged);

        public DateTime DayDate
        {
            get => (DateTime)GetValue(DayDateProperty);
            set => SetValue(DayDateProperty, value);
        }

        private static void OnDayDateChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var bar = (PanchangaBar)bindable;
            bar._drawable.DayDate = (DateTime)newValue;
            bar._graphicsView.Invalidate(); // перерисовать
        }

        public static readonly BindableProperty SegmentsProperty =
            BindableProperty.Create(
                nameof(Segments),
                typeof(IList<PanchangaSegment>),
                typeof(PanchangaBar),
                default(IList<PanchangaSegment>),
                propertyChanged: OnSegmentsChanged);

        public IList<PanchangaSegment> Segments
        {
            get => (IList<PanchangaSegment>)GetValue(SegmentsProperty);
            set => SetValue(SegmentsProperty, value);
        }

        private static void OnSegmentsChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var bar = (PanchangaBar)bindable;
            bar._drawable.Segments = newValue as IList<PanchangaSegment>;
            bar._graphicsView.Invalidate();
        }
    }
}
