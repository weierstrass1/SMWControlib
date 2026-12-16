using System;
using System.Collections.Generic;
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
    private readonly List<Cut>[] reserved;
    private readonly List<Cut>[] aligned;
    private readonly int[] mirrorX, mirrorY;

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
        reserved = new List<Cut>[frames.Length];
        aligned = new List<Cut>[frames.Length];
        mirrorX = new int[frames.Length];
        mirrorY = new int[frames.Length];
        var occurrences = new Dictionary<Pattern, int>();
        var candidates = new List<Cut>[frames.Length];
        for (int id = 0; id < frames.Length; id++)
        {
            reserved[id] = new();
            var frame = frames[id];
            int width = frame.Width, height = frame.Height;
            var pixels = poses[id] = new byte[width + 15, height + 15];
            int left = width, right = -1, top = height, bottom = -1;
            for (int y = 0; y < height; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 0; x < width; x++)
                {
                    Color color = frame.GetPixel(x, y);
                    if (color.A != 255) continue;
                    pixels[x, y] = palette.GetValueOrDefault(ImageProcessor.getSNESColor(color).ToArgb());
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
            if (right < 0)
            {
                progress?.Report(id + 1);
                continue;
            }
            hasPixels[id] = true;

            // Fold exact mirrors before indexing. The axis may pass through a pixel.
            int sx = left + right, sy = top + bottom;
            bool horizontal = right - left >= 8, vertical = bottom - top >= 8;
            for (int y = top; y <= bottom && (horizontal || vertical); y++)
            for (int x = left; x <= right; x++)
            {
                horizontal &= pixels[x, y] == pixels[sx - x, y];
                vertical &= pixels[x, y] == pixels[x, sy - y];
            }
            int midX = horizontal ? sx / 2 : right;
            int midY = vertical ? sy / 2 : bottom;
            mirrorX[id] = horizontal ? sx + 1 : 0;
            mirrorY[id] = vertical ? sy + 1 : 0;
            var sum = new int[width + 16, height + 16];
            for (int y = 0; y < height + 15; y++)
            {
                int opaque = 0;
                for (int x = 0; x < width + 15; x++)
                {
                    if (x > midX || y > midY) pixels[x, y] = 0;
                    if (pixels[x, y] != 0) opaque++;
                    sum[x + 1, y + 1] = sum[x + 1, y] + opaque;
                }
            }

            int Area(int x, int y, int size) =>
                sum[x + size, y + size] - sum[x, y + size] - sum[x + size, y] + sum[x, y];

            // Choose the 8x8 alignment that leaves the fewest partially filled cells.
            int best = int.MaxValue, startX = 0, startY = 0;
            for (int dy = 0; dy < 8; dy++)
            for (int dx = 0; dx < 8; dx++)
            {
                int ox = left - dx, oy = top - dy;
                if (ox < 0 || oy < 0) continue;
                int cells = 0;
                for (int y = oy; y <= midY; y += 8)
                for (int x = ox; x <= midX; x += 8)
                    if (Area(x, y, 8) != 0) cells++;
                if (cells > best || (cells == best && (midY - oy) % 8 <= (midY - startY) % 8)) continue;
                (best, startX, startY) = (cells, ox, oy);
            }

            var cuts = candidates[id] = new();
            foreach (int size in new[] { 16, 8 })
            for (int y = startY + (midY - startY) / 8 * 8; y >= startY; y -= 8)
            {
                token.ThrowIfCancellationRequested();
                for (int x = startX; x <= midX; x += 8)
                {
                    int count = Area(x, y, size);
                    if (count == 0) continue;
                    if (size == 16 && (Area(x, y, 8) == 0 || Area(x + 8, y, 8) == 0 ||
                        Area(x, y + 8, 8) == 0 || Area(x + 8, y + 8, 8) == 0)) continue;
                    cuts.Add(new Cut(x, y, size, size));
                    if (count * 5 < size * size) continue;
                    var pattern = new Pattern(pixels, x, y, size);
                    occurrences[pattern] = occurrences.GetValueOrDefault(pattern) + 1;
                }
            }
            if (!acrossPoses)
            {
                Select(id);
                KeepRepeated(id, id + 1);
                occurrences.Clear();
            }
            progress?.Report(id + 1);
        }
        if (acrossPoses)
        {
            for (int id = 0; id < poses.Length; id++)
                if (hasPixels[id]) Select(id);
            KeepRepeated(0, poses.Length);
        }

        // Overlapping windows can lose their other occurrence during selection.
        void KeepRepeated(int start, int end)
        {
            occurrences.Clear();
            for (int id = start; id < end; id++)
            {
                token.ThrowIfCancellationRequested();
                foreach (var t in reserved[id])
                {
                    var key = new Pattern(poses[id], t.X, t.Y, t.Width);
                    occurrences[key] = occurrences.GetValueOrDefault(key) + 1;
                }
            }
            for (int id = start; id < end; id++)
                reserved[id].RemoveAll(t => occurrences[new Pattern(poses[id], t.X, t.Y, t.Width)] < 2);
        }

        void Select(int id)
        {
            token.ThrowIfCancellationRequested();
            var grid = aligned[id] = new();
            var used = new HashSet<(int, int)>();
            // Prefer shared 16x16 blocks before splitting into smaller tiles.
            foreach (var sizeGroup in candidates[id].GroupBy(t => t.Width))
            foreach (var group in sizeGroup.GroupBy(t =>
                occurrences.GetValueOrDefault(new Pattern(poses[id], t.X, t.Y, t.Width)) > 1)
                .OrderByDescending(g => g.Key))
            foreach (var cut in group)
            {
                int x = cut.X, y = cut.Y;
                if (used.Contains((x, y))) continue;
                if (cut.Width == 16)
                {
                    if (used.Contains((x + 8, y)) || used.Contains((x, y + 8)) || used.Contains((x + 8, y + 8))) continue;
                    used.Add((x + 8, y));
                    used.Add((x, y + 8));
                    used.Add((x + 8, y + 8));
                }
                used.Add((x, y));
                grid.Add(cut);
                if (group.Key) reserved[id].Add(cut);
            }
        }
    }

    internal Frame Rip(int id, Bitmap original, int midX, int midY, DynamicSize zone,
        TimeSpan limit, CancellationToken token, float weight, out TileOptimizer.TileOptimizer.SearchStatus status)
    {
        var pixels = poses[id];
        using var remaining = new Bitmap(original.Width, original.Height);
        int count = 0;
        for (int y = 0; y < original.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < original.Width; x++)
            {
                if (pixels[x, y] == 0) continue;
                remaining.SetPixel(x, y, Color.White);
                count++;
            }
        }
        foreach (var cut in reserved[id])
        for (int y = cut.Y; y < cut.Y + cut.Width; y++)
        for (int x = cut.X; x < cut.X + cut.Width; x++)
            if (pixels[x, y] != 0) { remaining.SetPixel(x, y, Color.Transparent); count--; }

        status = TileOptimizer.TileOptimizer.SearchStatus.MinimumCountProven;
        var tiles = new List<Cut>(reserved[id]);
        if (count > 0)
            tiles.AddRange(TileOptimizer.TileOptimizer.OptimizeWithin(remaining, 8, 16, limit,
                int.MaxValue, token, out _, out status, weight));

        int Cost(List<Cut> cuts) => cuts.DistinctBy(t => new Pattern(pixels, t.X, t.Y, t.Width))
            .Sum(t => t.Width == 16 ? 4 : 1);
        if (reserved[id].Count > 0 && (Cost(aligned[id]), aligned[id].Count).CompareTo((Cost(tiles), tiles.Count)) < 0)
            tiles = aligned[id];

        token.ThrowIfCancellationRequested();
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
            void Place(int x, int y, bool h, bool v)
            {
                frame.AddTile(new TileMask(TileSP.SP23, graphic, 2, pattern.Horizontal ^ h, pattern.Vertical ^ v)
                {
                    XDisp = x * 2, YDisp = y * 2
                });
            }
            Place(cut.X, cut.Y, false, false);
            int mx = mirrorX[id] - cut.X - size, my = mirrorY[id] - cut.Y - size;
            if (mirrorX[id] != 0) Place(mx, cut.Y, true, false);
            if (mirrorY[id] != 0) Place(cut.X, my, false, true);
            if (mirrorX[id] != 0 && mirrorY[id] != 0) Place(mx, my, true, true);
        }
        frame.GFX = SnesGraphics.GetGFXFromColorMatrix(gfx);
        return frame;
    }
}
