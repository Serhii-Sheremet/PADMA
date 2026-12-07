using System;
using System.Collections.Generic;
using Microsoft.Maui.Graphics;
using GFont = Microsoft.Maui.Graphics.Font;

namespace PADMA.UI
{
    public class PanchangaBarDrawable : IDrawable
    {
        public DateTime DayDate { get; set; }
        public IList<PanchangaSegment>? Segments { get; set; }

        /// <summary>
        /// Whether the bar draws its own top line. Bars stacked without spacing turn it off for
        /// every bar but the first: the bar above already draws its bottom line there, and two
        /// lines would read as one thick or blurry border.
        /// </summary>
        public bool DrawTopLine { get; set; } = true;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Segments == null || Segments.Count == 0)
                return;

            var dayStart = DayDate.Date;
            var dayEnd = dayStart.AddDays(1);

            float width  = dirtyRect.Width;
            float height = dirtyRect.Height;

            double totalMinutes = (dayEnd - dayStart).TotalMinutes;

            // Pass 1: fills + text. Lines go in pass 2, on top — drawing a boundary right after its
            // segment let the next segment's fill cover half of it.
            var separatorXs = new List<float>();

            foreach (var seg in Segments)
            {
                var segStart = seg.Start;
                var segEnd   = seg.End;

                if (segEnd <= dayStart || segStart >= dayEnd)
                    continue;

                if (segStart < dayStart) segStart = dayStart;
                if (segEnd > dayEnd)     segEnd   = dayEnd;

                var startMinutes = (segStart - dayStart).TotalMinutes;
                var endMinutes   = (segEnd   - dayStart).TotalMinutes;

                float x1 = (float)(width * (startMinutes / totalMinutes));
                float x2 = (float)(width * (endMinutes / totalMinutes));
                float w  = Math.Max(1f, x2 - x1);

                if (!seg.IsSplitColor)
                {
                    // цвет сегмента
                    canvas.FillColor = seg.Color ?? Colors.Transparent;
                    canvas.FillRectangle(x1, 0, w, height);
                }
                else 
                {
                    // верхняя половина
                    canvas.FillColor = seg.ColorTop ?? seg.Color ?? Colors.Transparent;
                    canvas.FillRectangle(x1, 0, w, height / 2);

                    // нижняя половина
                    canvas.FillColor = seg.ColorBottom ?? seg.Color ?? Colors.Transparent;
                    canvas.FillRectangle(x1, height / 2, w, height / 2);
                }

                // --- TEXT (no wrapping) ---
                var text = seg.Text;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    if (height >= 18 && w >= 24)
                    {
                        var pad = 1f;
                        var drawW = Math.Max(1f, w - pad * 2);

                        var drawText = text
                            .Replace("\r", "")
                            .Replace("\n", " ")
                            .Trim();

                        var font = GFont.Default;
                        var fontSize = Math.Max(10f, height * 0.55f);

                        canvas.SaveState();
                        canvas.ClipRectangle(x1, 0, w, height);

                        canvas.Font = font;
                        canvas.FontSize = fontSize;
                        canvas.FontColor = Colors.Black;

                        // --- draw char-by-char to prevent any wrapping ---
                        float x = x1 + pad;
                        float xLimit = x1 + pad + drawW;

                        foreach (var ch in drawText)
                        {
                            var s = ch.ToString();

                            // измеряем ширину символа тем же шрифтом/размером
                            var sz = canvas.GetStringSize(s, font, fontSize);
                            var cw = sz.Width;

                            if (cw <= 0.01f) cw = fontSize * 0.3f; // запасной вариант

                            if (x + cw > xLimit)
                                break;

                            // рисуем символ в маленьком прямоугольнике
                            // Full bar height: iOS drops a line that does not fit the rect height.
                            canvas.DrawString(
                                s,
                                x, 0,
                                cw + 1f, height,
                                HorizontalAlignment.Left,
                                VerticalAlignment.Center,
                                TextFlow.ClipBounds);

                            x += cw;
                        }

                        canvas.RestoreState();
                    }
                }

                // segment boundary, unless it is the end of the day
                if (Math.Abs(x2 - width) > 0.5f)
                    separatorXs.Add(x2);
            }

            // Pass 2: crisp lines on top of everything, kept inside the bar's own bounds.
            var lines = CrispLines.ForDisplay();
            canvas.FillColor = Colors.Black;

            foreach (var x in separatorXs)
                lines.VLine(canvas, x, 0, height, 0, width);

            if (DrawTopLine)
                lines.HLine(canvas, 0, 0, width, 0, height);

            lines.HLine(canvas, height, 0, width, 0, height);
        }
    }
}
