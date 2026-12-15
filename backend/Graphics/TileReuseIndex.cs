using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using SMWControlibBackend.Graphics.Frames;
using Cut = TileOptimizer.Tile;

namespace SMWControlibBackend.Graphics;

public sealed class TileReuseIndex
{
    private readonly byte[][,] poses;
    private readonly bool[] hasPixels;
    internal bool IsEmpty(int id) => !hasPixels[id];
    private readonly Dictionary<Pattern, (int Last, int Frames)> occurrences = new();

    // The key points into immutable indexed pixels. Only the orientation and hash are cached.
    private readonly struct Pattern : IEquatable<Pattern>
    {
        private readonly byte[,] pixels;
        private readonly int x, y, size, flip;
        private readonly ulong hash;
        public bool Horizontal => (flip & 1) != 0;
        public bool Vertical => (flip & 2) != 0;

        public Pattern(byte[,] pixels, int x, int y, int size)
        {
            this.pixels = pixels;
            this.x = x;
            this.y = y;
            this.size = size;
            flip = 0;
            hash = 0;
            for (int orientation = 1; orientation < 4; orientation++)
                if (Compare(orientation, this) < 0) flip = orientation;

            hash = 14695981039346656037UL;
            for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                    hash = unchecked((hash ^ Pixel(col, row)) * 1099511628211UL);
        }

        public byte Pixel(int col, int row) => pixels[x + (Horizontal ? size - 1 - col : col),
            y + (Vertical ? size - 1 - row : row)];

        private int Compare(int orientation, in Pattern other)
        {
            for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
            {
                int value = pixels[x + ((orientation & 1) == 0 ? col : size - 1 - col),
                    y + ((orientation & 2) == 0 ? row : size - 1 - row)];
                int difference = value - other.Pixel(col, row);
                if (difference != 0) return difference;
            }
            return 0;
        }

        public bool Equals(Pattern other) => hash == other.hash && size == other.size && Compare(flip, other) == 0;
        public override bool Equals(object obj) => obj is Pattern other && Equals(other);
        public override int GetHashCode() => hash.GetHashCode();
    }

    public TileReuseIndex(Bitmap[] frames, Dictionary<int, byte> palette, CancellationToken token,
        IProgress<int> progress = null, bool acrossPoses = true)
    {
        poses = new byte[frames.Length][,];
        hasPixels = new bool[frames.Length];
        for (int id = 0; id < frames.Length; id++)
        {
            var frame = frames[id];
            int width = frame.Width, height = frame.Height;
            // Padding supports cuts that extend past the right or bottom edge.
            var pixels = poses[id] = new byte[width + 15, height + 15];
            var sum = new int[width + 1, height + 1];
            for (int y = 0; y < height; y++)
            {
                token.ThrowIfCancellationRequested();
                int opaque = 0;
                for (int x = 0; x < width; x++)
                {
                    Color color = frame.GetPixel(x, y);
                    if (color.A == 255)
                    {
                        hasPixels[id] = true;
                        pixels[x, y] = palette.GetValueOrDefault(ImageProcessor.getSNESColor(color).ToArgb());
                    }
                    if (pixels[x, y] != 0) opaque++;
                    sum[x + 1, y + 1] = sum[x + 1, y] + opaque;
                }
            }

            if (!acrossPoses) continue;
            foreach (int size in new[] { 8, 16 })
            for (int y = 0; y <= height - size; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 0; x <= width - size; x++)
                {
                    int count = sum[x + size, y + size] - sum[x, y + size] - sum[x + size, y] + sum[x, y];
                    if (count * 5 < size * size) continue;
                    var pattern = new Pattern(pixels, x, y, size);
                    if (!occurrences.TryGetValue(pattern, out var prior))
                        occurrences.Add(pattern, (id, 1));
                    else if (prior.Last != id)
                        occurrences[pattern] = (id, prior.Frames + 1);
                }
            }
            progress?.Report(id + 1);
        }

        // Same-pose duplicates are handled by the local slot dictionary.
        // Only cross-pose matches contribute to the placement score.
        int scanned = 0;
        foreach (var entry in occurrences)
        {
            if ((scanned++ & 4095) == 0) token.ThrowIfCancellationRequested();
            if (entry.Value.Frames == 1) occurrences.Remove(entry.Key);
        }
        occurrences.TrimExcess();
    }

    internal Frame Pack(int id, List<Cut> tiles, int midX, int midY, DynamicSize zone,
        Stopwatch timer, TimeSpan limit, CancellationToken token)
    {
        var pixels = poses[id];
        int width = pixels.GetLength(0) - 15, height = pixels.GetLength(1) - 15;
        var coverage = new int[width + 15, height + 15];
        var uses = new Dictionary<Pattern, int>();
        var cuts = tiles.OrderByDescending(t => t.Width).ThenBy(t => t.Y).ThenBy(t => t.X).ToArray();

        void Count(Cut cut, int delta)
        {
            var key = new Pattern(pixels, cut.X, cut.Y, cut.Width);
            uses[key] = uses.GetValueOrDefault(key) + delta;
            for (int y = cut.Y; y < cut.Y + cut.Width; y++)
            for (int x = cut.X; x < cut.X + cut.Width; x++)
                coverage[x, y] += delta;
        }

        foreach (var cut in cuts) Count(cut, 1);
        bool Expired() => limit != Timeout.InfiniteTimeSpan && timer.Elapsed >= limit;
        foreach (var cut in cuts)
        {
            token.ThrowIfCancellationRequested();
            if (Expired()) break;
            int size = cut.Width;
            Count(cut, -1);
            int left = 0, top = 0, right = width - size, bottom = height - size;
            bool needed = false;
            for (int y = cut.Y; y < cut.Y + size; y++)
            for (int x = cut.X; x < cut.X + size; x++)
            {
                if (pixels[x, y] == 0 || coverage[x, y] != 0) continue;
                needed = true;
                left = Math.Max(left, x - size + 1);
                right = Math.Min(right, x);
                top = Math.Max(top, y - size + 1);
                bottom = Math.Min(bottom, y);
            }
            if (!needed)
            {
                tiles.Remove(cut);
                continue;
            }

            // One fixed-size replacement. Reusing an allocated slot always wins.
            (bool Shared, int Poses) Score(Pattern pattern) =>
                (uses.GetValueOrDefault(pattern) > 0, occurrences.GetValueOrDefault(pattern).Frames);
            var best = cut;
            var score = Score(new Pattern(pixels, cut.X, cut.Y, size));
            for (int y = top; y <= bottom && !Expired(); y++)
            for (int x = left; x <= right; x++)
            {
                var candidate = new Pattern(pixels, x, y, size);
                var next = Score(candidate);
                if ((!next.Shared && next.Poses < 2) || next.CompareTo(score) <= 0) continue;
                score = next;
                best = new Cut(x, y, size, size);
            }
            if (best != cut) tiles[tiles.IndexOf(cut)] = best;
            Count(best, 1);
        }

        var frame = new Frame { Dynamic = true, DynSize = zone, MidX = midX, MidY = midY };
        var gfx = new byte[128, zone.Height];
        var slots = new Dictionary<Pattern, Tile>();
        int units = 0;
        foreach (var cut in tiles.OrderByDescending(t => t.Width).ThenBy(t => t.Y).ThenBy(t => t.X))
        {
            token.ThrowIfCancellationRequested();
            int size = cut.Width;
            var pattern = new Pattern(pixels, cut.X, cut.Y, size);
            if (!slots.TryGetValue(pattern, out var graphic))
            {
                int x = units / 4 % 8 * 16 + units % 2 * 8;
                int y = units / 32 * 16 + units % 4 / 2 * 8;
                units += size == 16 ? 4 : 1;
                if (units > zone.Width * zone.Height / 64)
                    throw new InvalidOperationException("The compacted cover exceeds the selected VRAM size.");
                for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                    gfx[x + col, y + row] = pattern.Pixel(col, row);
                graphic = Tile.CreateFromGraphics(gfx, x / 8, y / 8, size);
                slots.Add(pattern, graphic);
            }
            frame.AddTile(new TileMask(TileSP.SP23, graphic, 2, pattern.Horizontal, pattern.Vertical)
            {
                XDisp = cut.X * 2, YDisp = cut.Y * 2
            });
        }
        frame.GFX = SnesGraphics.GetGFXFromColorMatrix(gfx);
        return frame;
    }
}
