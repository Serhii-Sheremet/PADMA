using System;
using Microsoft.Maui.Graphics;
using GFont = Microsoft.Maui.Graphics.Font;

namespace PADMA.UI;

public sealed class MuhurtaBarDrawable : IDrawable
{
    public DateTime DayDate { get; set; }              // local date (00:00)
    public MuhurtaOverviewStripe? Stripe { get; set; } // твоя модель

    /// <summary>Whether the bar draws its own top line (off for stacked bars except the first).</summary>
    public bool DrawTopLine { get; set; } = true;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var st = Stripe;
        if (st == null)
            return;

        float width = dirtyRect.Width;
        float height = dirtyRect.Height;

        var font = GFont.Default;
        var fontSize = Math.Max(10f, height * 0.55f);

        canvas.Font = font;
        canvas.FontSize = fontSize;
        canvas.FontColor = Colors.Black;

        // Fills and text first; the outline and boundaries are drawn last (DrawLines), otherwise
        // the segment fill covers the outline and stacked bars visually merge.
        float? x1 = null, x2 = null;

        var dayStart = DayDate.Date;
        var dayEnd = dayStart.AddDays(1);
        var totalMinutes = (dayEnd - dayStart).TotalMinutes;

        if (st.IsFormed && st.StartLocal.HasValue && st.EndLocal.HasValue)
        {
            // Clamp в пределах суток
            var segStart = st.StartLocal.Value;
            var segEnd = st.EndLocal.Value;

            if (segEnd > dayStart && segStart < dayEnd)
            {
                if (segStart < dayStart) segStart = dayStart;
                if (segEnd > dayEnd) segEnd = dayEnd;

                double startMinutes = (segStart - dayStart).TotalMinutes;
                double endMinutes   = (segEnd   - dayStart).TotalMinutes;

                x1 = (float)(width * (startMinutes / totalMinutes));
                x2 = (float)(width * (endMinutes / totalMinutes));
            }
        }

        if (x1.HasValue && x2.HasValue)
        {
            // Цветной сегмент
            canvas.FillColor = st.SegmentColor;
            canvas.FillRectangle(x1.Value, 0, Math.Max(1f, x2.Value - x1.Value), height);
        }

        // Если не образуется — только подпись слева
        DrawLeftText(canvas, st.Title, x: 2, y: 0, w: width, h: height, font, fontSize);

        if (x1.HasValue && x2.HasValue)
        {
            // --- Время ---
            // end-time: справа от end линии (как обычно)
            DrawLeftText(canvas, st.EndText, x: x2.Value + 3, y: 0, w: width - (x2.Value + 3), h: height, font, fontSize);

            // start-time: слева от start линии, но так, чтобы текст целиком влез
            // измеряем ширину "HH:mm"
            var sz = canvas.GetStringSize(st.StartText, font, fontSize);
            float startTextW = sz.Width;
            float startX = x1.Value - 3 - startTextW;

            // Не даём уйти левее 0 и не заехать на Title (минимум: после Title+gap)
            var titleSize = canvas.GetStringSize(st.Title, font, fontSize);
            float minX = 2 + titleSize.Width + 6; // Title + gap
            if (startX < minX) startX = minX;

            DrawLeftText(canvas, st.StartText, x: startX, y: 0, w: startTextW + 2, h: height, font, fontSize);
        }

        // Lines last, on top of fills and text.
        var lines = CrispLines.ForDisplay();
        canvas.FillColor = Colors.Black;

        if (x1.HasValue && x2.HasValue)
        {
            lines.VLine(canvas, x1.Value, 0, height, 0, width);
            lines.VLine(canvas, x2.Value, 0, height, 0, width);
        }

        DrawOutline(canvas, lines, width, height, DrawTopLine);
    }

    /// <summary>Bar outline inside the bar's own bounds; the top line is optional for stacked bars.</summary>
    internal static void DrawOutline(ICanvas canvas, CrispLines lines, float width, float height, bool drawTopLine)
    {
        if (drawTopLine)
            lines.HLine(canvas, 0, 0, width, 0, height);
        lines.HLine(canvas, height, 0, width, 0, height);
        lines.VLine(canvas, 0, 0, height, 0, width);
        lines.VLine(canvas, width, 0, height, 0, width);
    }

    private static void DrawLeftText(ICanvas canvas, string text, float x, float y, float w, float h, GFont font, float fontSize)
    {
        if (string.IsNullOrWhiteSpace(text) || w <= 1 || h <= 1)
            return;

        var s = text.Replace("\r", "").Replace("\n", " ").Trim();
        if (s.Length == 0)
            return;

        canvas.SaveState();
        canvas.ClipRectangle(x, y, w, h);

        // Вертикальное центрирование одной строки
        var oneLineH = canvas.GetStringSize("Ay", font, fontSize).Height;
        var baselineY = y + (h - oneLineH) / 2f;

        // Рисуем строго в одну строку: посимвольно, пока влазит
        float cx = x;
        for (int i = 0; i < s.Length; i++)
        {
            var ch = s[i].ToString();
            var cw = canvas.GetStringSize(ch, font, fontSize).Width;

            // iOS measures a single space as zero width
            if (cw <= 0.01f) cw = fontSize * 0.3f;

            // небольшой safety-pad (как в Panchanga)
            if (cx + cw > x + w - 1f)
                break;

            canvas.DrawString(
                ch,
                cx, baselineY,
                cw, oneLineH,
                HorizontalAlignment.Left,
                VerticalAlignment.Top,
                TextFlow.ClipBounds);

            cx += cw;
        }

        canvas.RestoreState();
    }

}
