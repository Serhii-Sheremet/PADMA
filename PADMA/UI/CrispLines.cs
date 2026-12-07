using Microsoft.Maui.Devices;
using Microsoft.Maui.Graphics;

namespace PADMA.UI;

/// <summary>
/// Crisp separator lines for the custom-drawn bars and transit grids.
///
/// GraphicsView canvases work in device-independent units (dp / points), while a phone screen
/// has 2–3 physical pixels per unit. A line whose edges fall between physical pixels is
/// anti-aliased into a lighter, blurry smear — and when a neighbouring fill is painted after it,
/// half of the line is covered as well. That is why stacked bars and lanes visually merged.
///
/// Rules used by every drawable (same as in the desktop app):
/// 1. Draw all fills first, all lines last, so no fill can cover a line.
/// 2. Draw each line as a filled rectangle whose edges sit exactly on physical pixel boundaries,
///    with a whole-pixel thickness (~1 unit).
/// 3. Keep edge lines inside the drawable's own bounds, so they are never half clipped.
/// </summary>
internal readonly struct CrispLines
{
    private readonly float _density;   // physical pixels per unit
    private readonly int _thicknessPx; // line thickness in physical pixels

    private CrispLines(float density, float thicknessUnits)
    {
        _density = density;
        _thicknessPx = Math.Max(1, (int)MathF.Round(density * thicknessUnits));
    }

    /// <summary>Line helper for the current display, one unit (~1dp) thick.</summary>
    public static CrispLines ForDisplay(float thicknessUnits = 1f)
    {
        double density = 1;
        try
        {
            density = DeviceDisplay.Current.MainDisplayInfo.Density;
        }
        catch
        {
            // display info unavailable (e.g. very early in startup) — fall back to 1:1
        }

        return new CrispLines(density > 0 ? (float)density : 1f, thicknessUnits);
    }

    /// <summary>Line thickness in canvas units.</summary>
    public float Thickness => _thicknessPx / _density;

    /// <summary>Rounds a coordinate to the nearest physical pixel boundary.</summary>
    public float Snap(float v) => MathF.Round(v * _density) / _density;

    /// <summary>
    /// Vertical line centered on <paramref name="x"/>, kept within [<paramref name="minX"/>, <paramref name="maxX"/>]
    /// so a line at the very edge is drawn fully inside instead of being half clipped.
    /// </summary>
    public void VLine(ICanvas canvas, float x, float top, float bottom, float minX, float maxX)
    {
        var left = Place(x, minX, maxX);
        var y1 = Snap(top);
        var y2 = Snap(bottom);
        if (y2 <= y1)
            return;

        canvas.FillRectangle(left, y1, Thickness, y2 - y1);
    }

    /// <summary>
    /// Horizontal line centered on <paramref name="y"/>, kept within [<paramref name="minY"/>, <paramref name="maxY"/>].
    /// </summary>
    public void HLine(ICanvas canvas, float y, float left, float right, float minY, float maxY)
    {
        var top = Place(y, minY, maxY);
        var x1 = Snap(left);
        var x2 = Snap(right);
        if (x2 <= x1)
            return;

        canvas.FillRectangle(x1, top, x2 - x1, Thickness);
    }

    /// <summary>
    /// Rectangle outline with its lines centered on the rectangle edges, kept within
    /// [0, <paramref name="maxX"/>] × [0, <paramref name="maxY"/>]. Neighbouring rectangles that share
    /// an edge draw the same pixels there, so the shared border never doubles.
    /// </summary>
    public void Outline(ICanvas canvas, float x, float y, float w, float h, float maxX, float maxY)
    {
        var half = Thickness / 2f;

        HLine(canvas, y, x - half, x + w + half, 0, maxY);
        HLine(canvas, y + h, x - half, x + w + half, 0, maxY);
        VLine(canvas, x, y, y + h, 0, maxX);
        VLine(canvas, x + w, y, y + h, 0, maxX);
    }

    // Start coordinate (in units) of a line centered on v, on whole pixels, clamped to the range.
    private float Place(float v, float min, float max)
    {
        int startPx = (int)MathF.Round(v * _density) - _thicknessPx / 2;
        int minPx = (int)MathF.Round(min * _density);
        int maxPx = (int)MathF.Round(max * _density) - _thicknessPx;

        if (startPx > maxPx) startPx = maxPx;
        if (startPx < minPx) startPx = minPx;

        return startPx / _density;
    }
}

/// <summary>Helpers for bars stacked in a layout without spacing.</summary>
internal static class StackedBars
{
    /// <summary>True when the element is the first child of its parent layout (or has no layout parent).</summary>
    public static bool IsFirstInParent(Element element) =>
        element.Parent is not Layout layout ||
        layout.Children.Count == 0 ||
        ReferenceEquals(layout.Children[0], element);
}
