using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace DyxenSpriteSheetRipperLibrary;
public class SpritesheetRipper
{
    public static List<Tile> Ripper(Bitmap data, int tileSmallSize, int tileBigSize,
        int smallLimit = int.MaxValue, CancellationToken token = default)
    {
        BitmapData bitmapData = data.LockBits(new Rectangle(0, 0, data.Width, data.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            return Ripper(bitmapData, tileSmallSize, tileBigSize, smallLimit, token);
        }
        finally
        {
            data.UnlockBits(bitmapData);
        }
    }
    public static List<Tile> Ripper(BitmapData data, int tileSmallSize, int tileBigSize,
        int smallLimit = int.MaxValue, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileSmallSize);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(tileBigSize, tileSmallSize);
        var (xOffset, yOffset, width, height, trimmed) = Trim(data);
        var result = new List<Tile>();
        var options = new ParallelOptions { CancellationToken = token };
        int first;
        while ((first = Array.IndexOf(trimmed, true)) >= 0)
        {
            Tile? corner = null;
            var gate = new object();
        
            Parallel.For(first, trimmed.Length, options, (i, loop) =>
            {
                if (!trimmed[i]) return;
        
                var found = GeometryChecker.FindCorner(i % width, i / width,
                    width, height, tileBigSize, trimmed);
                if (found is not Tile candidate || candidate.X < -xOffset || candidate.Y < -yOffset) return;
        
                lock (gate)
                    corner ??= candidate;
                loop.Stop();
            });
        
            // Advance even when the exterior-strip rule finds no corner.
            var region = corner ?? new Tile
            {
                X = first % width,
                Y = first / width,
                Width = tileBigSize,
                Height = tileBigSize
            };
        
            foreach (var tile in GeometryChecker.GetCornerTiles(region, width, height, tileSmallSize, trimmed, smallLimit, token))
            {
                if (tile.Width == tileSmallSize) smallLimit--;
                for (int y = Math.Max(0, tile.Y); y < Math.Min(height, tile.Y + tile.Height); y++)
                for (int x = Math.Max(0, tile.X); x < Math.Min(width, tile.X + tile.Width); x++)
                    trimmed[y * width + x] = false;
        
                result.Add(new Tile { X = tile.X + xOffset, Y = tile.Y + yOffset,
                    Width = tile.Width, Height = tile.Height });
            }
        }
        return result;
    }
    private static (int xOffset, int yOffset, int width, int height, bool[] trimmed) Trim(BitmapData data)
    {
        int minJ = data.Width;
        int maxJ = 0;
        int minI = data.Height;
        int maxI = 0;
        nint ptr = data.Scan0;
        for (int i = 0; i < data.Height; i++)
        {
            for (int j = 0; j < data.Width; j++, ptr += 4)
            {
                Color pixelColor = Color.FromArgb(Marshal.ReadInt32(ptr));
                if (pixelColor.A == 0)
                    continue;
                if(j < minJ) minJ = j;
                if(j > maxJ) maxJ = j;
                if(i < minI) minI = i;
                if(i > maxI) maxI = i;
            }
            ptr += data.Stride - (data.Width * 4);
        }
        if (maxJ < minJ || maxI < minI)
            return (0, 0, 0, 0, []);
        int w = (maxJ - minJ + 1);
        int h = (maxI - minI + 1);
        bool[] trimmed = new bool[w * h];       
        ptr = data.Scan0 + minI * data.Stride + minJ * 4;
        int lineInit;
        for (int i = 0; i < h; i++)
        {
            lineInit = (i * w);
            for (int j = 0; j < w; j++, ptr += 4)
            {
                Color pixelColor = Color.FromArgb(Marshal.ReadInt32(ptr));
                trimmed[lineInit + j] = pixelColor.A != 0;
            }
            ptr += data.Stride - (w * 4);
        }
        return (minJ, minI, w, h, trimmed);
    }
}
