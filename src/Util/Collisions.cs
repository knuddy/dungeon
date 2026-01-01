using System;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon.Util;

public static class Collisions
{
    public static bool RangesOverlap(float a1, float a2, float b1, float b2)
    {
        return a1 <= b2 && b1 <= a2;
    }

    public static (float start, float end) CalculateRangeOverlap(float a1, float a2, float b1, float b2)
    {
        float start = MathF.Max(a1, b1); // The start of the overlap is the LARGEST of the two starting points.
        float end = MathF.Min(a2, b2); // The end of the overlap is the SMALLEST of the two ending points.

        return start >= end ? (0, 0) : (start, end);
    }

    public static bool LineIntersectsRect(Vector2 p1, Vector2 p2, RectangleF r)
    {
        return LinesIntersect(p1, p2, r.TopLeft, r.TopRight) ||
               LinesIntersect(p1, p2, r.TopRight, r.BottomRight) ||
               LinesIntersect(p1, p2, r.BottomRight, r.BottomLeft) ||
               LinesIntersect(p1, p2, r.BottomLeft, r.TopLeft) ||
               (r.Contains(p1) && r.Contains(p2));
    }

    public static bool LinesIntersect(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
    {
        float q = (a1.Y - b1.Y) * (b2.X - b1.X) - (a1.X - b1.X) * (b2.Y - b1.Y);
        float d = (a2.X - a1.X) * (b2.Y - b1.Y) - (a2.Y - a1.Y) * (b2.X - b1.X);

        if (d == 0)
        {
            return false;
        }

        float r = q / d;

        q = (a1.Y - b1.Y) * (a2.X - a1.X) - (a1.X - b1.X) * (a2.Y - a1.Y);
        float s = q / d;

        return !(r < 0) && !(r > 1) && !(s < 0) && !(s > 1);
    }
}