using System.Numerics;

namespace VrTableManager.Services;

public static partial class VpxCabinet
{
    /// <summary>Spans most of the playfield both ways: the playfield glass under another name, not a plastic or ramp that happens to be glass-coloured.</summary>
    static bool IsPlayfieldWide(Prim p, TableData t)
    {
        var (a, b) = Bounds(p, t);
        return b.X - a.X >= (t.Right - t.Left) * 0.7f
            && b.Y - a.Y >= (t.Bottom - t.Top) * 0.7f;
    }

    // Shared triangle rasterizer used by cabinet geometry analysis. These limits match the former height-map helper.
    const float RasterTop = 400f;
    const float RasterLayer = 30f;

    static bool Raster(float[] top, float[]? under, int w, int h, Vector3 a, Vector3 b, Vector3 c)
    {
        // Entirely above what's recorded (a backbox, a topper): not playfield.
        if (a.Z > RasterTop * 1.5f && b.Z > RasterTop * 1.5f && c.Z > RasterTop * 1.5f)
        {
            return false;
        }

        var minX = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X))));
        var maxX = Math.Min(w - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
        var minY = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))));
        var maxY = Math.Min(h - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
        if (minX > maxX || minY > maxY)
        {
            return false;
        }

        var area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        var any = false;

        bool Put(int i, float zHigh, float zLow)
        {
            if (under == null)
            {
                if (zHigh <= top[i])
                {
                    return false;
                }

                top[i] = zHigh;
                return true;
            }

            var layer = top[i] - RasterLayer;
            if (zHigh < layer)
            {
                return false;
            }

            var z = MathF.Max(zLow, layer);
            if (z >= under[i])
            {
                return false;
            }

            under[i] = z;
            return true;
        }

        if (MathF.Abs(area) < 1e-6f)
        {
            // Seen edge-on (a wall's side): it marks the pixels it passes over, from its top edge down.
            if (maxX - minX > 2 && maxY - minY > 2)
            {
                return false;
            }

            var zHigh = MathF.Max(a.Z, MathF.Max(b.Z, c.Z));
            var zLow = MathF.Min(a.Z, MathF.Min(b.Z, c.Z));
            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    any |= Put(y * w + x, zHigh, zLow);
                }
            }

            return any;
        }

        for (var y = minY; y <= maxY; y++)
        {
            for (var x = minX; x <= maxX; x++)
            {
                float sx = x + 0.5f,
                    sy = y + 0.5f;
                var w0 = ((b.X - sx) * (c.Y - sy) - (b.Y - sy) * (c.X - sx)) / area;
                var w1 = ((c.X - sx) * (a.Y - sy) - (c.Y - sy) * (a.X - sx)) / area;
                var w2 = 1 - w0 - w1;
                if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f)
                {
                    continue;
                }

                var z = w0 * a.Z + w1 * b.Z + w2 * c.Z;
                any |= Put(y * w + x, z, z);
            }
        }

        return any;
    }
}
