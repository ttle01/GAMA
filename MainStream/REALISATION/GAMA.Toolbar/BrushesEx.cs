using System;
using System.Windows;
using System.Windows.Media;

namespace GAMA.Toolbar
{
    public enum SplitOrientation
    {
        Horizontal,
        Vertical
    }

    public static class BrushesEx
    {
        /// <summary>
        /// Creates a 2‑color brush with a configurable split.
        /// Set hardEdge=true for a hard split (no blend), false for a smooth gradient.
        /// split is in [0..1], where 0=all color1, 1=all color2.
        /// </summary>
        public static Brush CreateSplitBrush(
            Color colorMain,
            Color colorWatermark,
            double split = 0.5,
            SplitOrientation orientation = SplitOrientation.Horizontal,
            bool hardEdge = true)
        {

            // Clamp split to [0..1]
            split = Math.Max(0.0, Math.Min(1.0, split));

            var brush = new LinearGradientBrush
            {
                StartPoint = orientation == SplitOrientation.Horizontal ? new Point(0, 0) : new Point(0, 0),
                EndPoint = orientation == SplitOrientation.Horizontal ? new Point(1, 0) : new Point(0, 1),
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };

            if (hardEdge)
            {
                // Duplicate stops at the split to create a hard edge (discontinuity).
                brush.GradientStops.Add(new GradientStop(colorMain, 0.0));
                brush.GradientStops.Add(new GradientStop(colorMain, split));
                brush.GradientStops.Add(new GradientStop(colorWatermark, split));
                brush.GradientStops.Add(new GradientStop(colorWatermark, 1.0));
            }
            else
            {
                // Smooth gradient
                brush.GradientStops.Add(new GradientStop(colorMain, 0.0));
                brush.GradientStops.Add(new GradientStop(colorWatermark, 1.0));
            }

            // Freeze for perf if you won't update it later
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }
    }
}
