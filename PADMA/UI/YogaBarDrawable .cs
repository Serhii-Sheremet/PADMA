using System;
using Microsoft.Maui.Graphics;
using GFont = Microsoft.Maui.Graphics.Font;

namespace PADMA.UI;

public sealed class YogaBarDrawable : IDrawable
{
    public DateTime DayDate { get; set; }            // local date (00:00)
    public YogaOverviewStripe? Stripe { get; set; }

    /// <summary>Whether the bar draws its own top line (off for stacked bars except the first).</summary>
    public bool DrawTopLine { get; set; } = true;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var st = Stripe;
        if (st == null) return;

        float width = dirtyRect.Width;
        float height = dirtyRect.Height;

        var barHeight = dirtyRect.Height;
        var fontSize = Math.Max(10f, barHeight * 0.55f);
        canvas.FontSize = fontSize;

        var lines = CrispLines.ForDisplay();
        var boundaryXs = new List<float>();

        var dayStart = st.DayStartLocal.Date;
        var dayEnd = dayStart.AddDays(1);
        var totalMinutes = (dayEnd - dayStart).TotalMinutes;
        if (totalMinutes <= 0)
        {
            canvas.FillColor = Colors.Black;
            MuhurtaBarDrawable.DrawOutline(canvas, lines, width, height, DrawTopLine);
            return;
        }

        // 1) background segments (behind the text), with boundary texts.
        // Boundary lines are only collected here and drawn last, on top of every fill.
        foreach (var seg in st.Segments)
        {
            var segStart = seg.StartLocal;
            var segEnd = seg.EndLocal;

            if (segEnd <= dayStart || segStart >= dayEnd) continue;

            if (segStart < dayStart) segStart = dayStart;
            if (segEnd > dayEnd) segEnd = dayEnd;

            double startMinutes = (segStart - dayStart).TotalMinutes;
            double endMinutes = (segEnd - dayStart).TotalMinutes;

            float x1 = (float)(width * (startMinutes / totalMinutes));
            float x2 = (float)(width * (endMinutes / totalMinutes));
            float wSeg = Math.Max(1f, x2 - x1);

            canvas.FillColor = st.SegmentColor;
            canvas.FillRectangle(x1, 0, wSeg, height);

            if (seg.ShowStartBoundary)
            {
                boundaryXs.Add(x1);
                DrawLeftText(canvas, seg.StartText, x1 + 3, 0, width - (x1 + 3), height);
            }

            if (seg.ShowEndBoundary)
            {
                boundaryXs.Add(x2);
                DrawLeftText(canvas, seg.EndText, x2 + 3, 0, width - (x2 + 3), height);
            }
        }

        // 2) the title on top of the segments
        DrawLeftText(canvas, st.Title, 2, 0, width, height);

        // 3) lines last, so no fill can cover them
        canvas.FillColor = Colors.Black;
        foreach (var x in boundaryXs)
            lines.VLine(canvas, x, 0, height, 0, width);

        MuhurtaBarDrawable.DrawOutline(canvas, lines, width, height, DrawTopLine);
    }

    private static void DrawLeftText(ICanvas canvas, string text, float x, float y, float w, float h)
    {
        if (string.IsNullOrWhiteSpace(text) || w <= 1 || h <= 1)
            return;

        var drawText = text
            .Replace("\r", "")
            .Replace("\n", " ")
            .Trim();

        // consistent font sizing (same as PanchangaBarDrawable)
        float height = h;
        var font = GFont.Default;
        var fontSize = Math.Max(10f, height * 0.55f);
        
        canvas.Font = font;
        canvas.FontSize = fontSize; 
        var pad = 1f;
        float xx = x + pad;
        float xLimit = x + w - pad;

        canvas.SaveState();
        canvas.ClipRectangle(x, y, w, h);

        // canvas.FontSize was already set above
        // FontColor is left as-is (caller sets it beforehand if needed)
        // canvas.FontColor = Colors.Black;

        foreach (var ch in drawText)
        {
            var s = ch.ToString();

            var sz = canvas.GetStringSize(s, font, fontSize);
            var cw = sz.Width;
            if (cw <= 0.01f) cw = fontSize * 0.3f;

            if (xx + cw > xLimit)
                break;

            // Full bar height: iOS drops a line that does not fit the rect height.
            canvas.DrawString(
                s,
                xx, y,
                cw + 1f, h,
                HorizontalAlignment.Left,
                VerticalAlignment.Center,
                TextFlow.ClipBounds);

            xx += cw;
        }

        canvas.RestoreState();
    }


}
