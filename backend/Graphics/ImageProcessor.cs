using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using SMWControlibBackend.Graphics.Frames;

namespace SMWControlibBackend.Graphics
{
    public class ImageProcessor
    {
        public static Tile[,] Tiles8;
        public static Tile[,] Tiles16;
        public static TilePriority Priority;
        public static Frame FromSpriteSheetToFrames(Bitmap b, int midX, int midY, Dictionary<Int32, byte> Pal, string name, DynamicSize ds, PaletteId curId)
        {
            return FromSpriteSheetToFrames(b, midX, midY, Pal, name, ds, curId, CancellationToken.None);
        }

        public static Frame FromSpriteSheetToFrames(Bitmap b, int midX, int midY, Dictionary<Int32, byte> Pal, string name, DynamicSize ds, PaletteId curId, CancellationToken token)
        {
            return FromSpriteSheetToFrames(b, midX, midY, Pal, name, ds, curId,
                Timeout.InfiniteTimeSpan, token, out _);
        }

        public static Frame FromSpriteSheetToFrames(Bitmap b, int midX, int midY, Dictionary<Int32, byte> pal,
            string name, DynamicSize ds, PaletteId palette, TimeSpan searchTime, CancellationToken token,
            out TileOptimizer.TileOptimizer.SearchStatus status, float heuristicWeight = 1,
            TileReuseIndex reuse = null, int poseIndex = 0)
        {
            token.ThrowIfCancellationRequested();
            if (reuse?.IsEmpty(poseIndex) ?? IsTransparent(b, token))
            {
                status = TileOptimizer.TileOptimizer.SearchStatus.Optimal;
                return new Frame
                {
                    Name = string.IsNullOrEmpty(name) ? "Frame" : name,
                    Dynamic = true, DynSize = ds, MidX = midX, MidY = midY,
                    GFX = new byte[64 * ds.Height]
                };
            }
            var timer = System.Diagnostics.Stopwatch.StartNew();
            int maxBlocks = reuse == null ? (ds.Width / 16) * (ds.Height / 16) : int.MaxValue;
            var tiles = TileOptimizer.TileOptimizer.OptimizeWithin(
                b, 8, 16, searchTime, maxBlocks, token, out int smallCount, out status, heuristicWeight);
            token.ThrowIfCancellationRequested();
            if (reuse != null)
            {
                var frame = reuse.Pack(poseIndex, tiles, midX, midY, ds, timer, searchTime, token);
                frame.Name = string.IsNullOrEmpty(name) ? "Frame" : name;
                frame.Sort(tilesorter);
                return frame;
            }
            return BuildFrame(b, midX, midY, pal, string.IsNullOrEmpty(name) ? "Frame" : name,
                ds, palette, tiles, smallCount, token);
        }

        private static Frame BuildFrame(Bitmap b, int midX, int midY, Dictionary<Int32, byte> Pal,
            string name, DynamicSize ds, PaletteId curId, List<TileOptimizer.Tile> tiles,
            int tiles8x8, CancellationToken token)
        {
            Frame f = FillGFX(b, midX, midY, curId, tiles, ds, Pal, tiles8x8, token);
            f.Name = name;
            f.MidX = midX;
            f.MidY = midY;

            return f;
        }

        public static Bitmap[] GetFrames(Bitmap bp, int FrameWidth, int FrameHeight)
        {
            int nw = bp.Width / FrameWidth;

            if (bp.Width % FrameWidth != 0) nw ++;

            int nh = bp.Height / FrameHeight;

            if (bp.Height % FrameHeight != 0) nh++;

            Bitmap[] bps = new Bitmap[nw * nh];
            int k = 0;
 
            for (int i = 0; i < nw; i++)
            {
                for (int j = 0; j < nh; j++)
                {
                    bps[k] = new Bitmap(FrameWidth, FrameHeight);
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bps[k]))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(bp,
                            new Rectangle(0, 0, FrameWidth, FrameHeight),
                            new Rectangle(i * FrameWidth, j * FrameHeight, FrameWidth, FrameHeight),
                            GraphicsUnit.Pixel);
                    }
                    k++;
                }
            }
            return bps;
        }

        private static bool IsTransparent(Bitmap bitmap, CancellationToken token)
        {
            for (int y = 0; y < bitmap.Height; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 0; x < bitmap.Width; x++)
                    if (bitmap.GetPixel(x, y).A == 255) return false;
            }
            return true;
        }

        public static List<Color> SpriteColors(Bitmap bp)
        {
            var colors = new HashSet<int>();
            var cols = new List<Color>();
            for (int i = 0; i < bp.Width; i++)
            {
                for (int j = 0; j < bp.Height; j++)
                {
                    Color c = bp.GetPixel(i, j);
                    if (c.A != 255 || !colors.Add(c.ToArgb())) continue;
                    if (colors.Count > 15)
                        throw new System.IO.InvalidDataException(Language.Ui("Invalid sprite sheet. Use at most 15 opaque colors plus transparency."));
                    var snes = getSNESColor(c);
                    if (!cols.Contains(snes)) cols.Add(snes);
                }
            }

            return cols;
        }

        public static Dictionary<int, byte> GetPalette(Bitmap bp, PaletteId pid)
        {
            var cols = SpriteColors(bp);
            var ret = new Dictionary<int, byte>();
            Color minCol = Color.FromArgb(0, 0, 0, 0);
            float min;
            float cur;

            Color pcol;
            List<byte> findMin = new List<byte>();

            for (byte i = 1; i < 16; i++)
            {
                if (cols.Count <= 0)
                    continue;
                min = float.MaxValue;
                pcol = ColorPalette.GetGlobalColor(i, pid);
                pcol = getSNESColor(pcol);
                foreach (Color col in cols)
                {
                    cur = ColorDist(col, pcol);
                    if (cur < min)
                    {
                        minCol = col;
                        min = cur;
                    }
                }

                if (min == 0 && !ret.ContainsKey(minCol.ToArgb()))
                {
                    ret.Add(minCol.ToArgb(), i);
                    cols.Remove(minCol);
                }
                else
                    findMin.Add(i);
            }
            float cur1, min1;
            byte mini;
            while (findMin.Count > 0)
            {
                min1 = float.MaxValue;
                mini = 255;
                foreach (byte i in findMin)
                {
                    if (cols.Count <= 0)
                        continue;
                    pcol = ColorPalette.GetGlobalColor(i, pid);
                    pcol = getSNESColor(pcol);
                    foreach (Color col in cols)
                    {
                        if (!ret.ContainsKey(col.ToArgb()))
                        {
                            cur1 = ColorDist(col, pcol);
                            if (cur1 < min1)
                            {
                                minCol = col;
                                min1 = cur1;
                                mini = i;
                            }
                        }
                    }

                }
                if (mini == 255)
                    break;
                ret.Add(minCol.ToArgb(), mini);
                cols.Remove(minCol);
                findMin.Remove(mini);
            }

            foreach (KeyValuePair<int,byte> kvp in ret)
            {
                ColorPalette.SetGlobalColor(kvp.Value, Color.FromArgb(kvp.Key),pid);
            }
            
            return ret;
        }
        private static float ColorDist(Color col1, Color col2)
        {
            float r = (col1.R - col2.R) / 248f;
            float r2 = (col1.R + col2.R) / 496f;
            r *= r;
            float g = (col1.G - col2.G) / 248f;
            g *= g;
            float b = (col1.B - col2.B) / 248f;
            b *= b;

            /*float l = col1.GetBrightness() - col2.GetBrightness();
            l *= l;
            float s = col2.GetSaturation() - col1.GetSaturation();
            s *= s;
            float h = HueDist(col1, col2);*/
            //return ((2 + r2) * r) + (4 * g) + ((2 + (1 - r2)) * b);
            return r2 < 0.5 ?
                    (2 * r) + (4 * g) + (3 * b) :
                    (3 * r) + (4 * g) + (2 * b);

        }
        private static float HueDist(Color c1, Color c2)
        {
            float h1 = c1.GetHue();
            float h2 = c2.GetHue();

            float delta = Math.Min(h1 - h2, Math.Min(h1 - h2 - 360, h1 + 360 - h2));
            delta /= 360f;
            return delta * delta;
        }
        internal static Color getSNESColor(Color c)
        {
            if (c.A != 255)
                return Color.FromArgb(0, 0, 0, 0);
            int r = c.R / 4;
            r *= 4;
            if (r % 8 > 3)
                r += 4;
            if (r > 248)
                r = 248;
            int g = c.G / 4;
            g *= 4;
            if (g % 8 > 3)
                g += 4;
            if (g > 248)
                g = 248;
            int b = c.B / 4;
            b *= 4;
            if (b % 8 > 3)
                b += 4;
            if (b > 248)
                b = 248;
            return Color.FromArgb(255, r, g, b);
        }
        public static int CompBright(Color c1, Color c2)
        {
            float b1 = c1.GetBrightness();
            float b2 = c2.GetBrightness();
            if (b1 < b2) return -1;
            if (b1 > b2) return 1;
            return 0;
        }

        public static Frame FillGFX(Bitmap bp, int midx, int midy, PaletteId pid, List<TileOptimizer.Tile> tiles, DynamicSize DZ, Dictionary<Int32, byte> pal, int tiles8x8)
        {
            return FillGFX(bp, midx, midy, pid, tiles, DZ, pal, tiles8x8, CancellationToken.None);
        }

        public static Frame FillGFX(Bitmap bp, int midx, int midy, PaletteId pid, List<TileOptimizer.Tile> tiles, DynamicSize DZ, Dictionary<Int32, byte> pal, int tiles8x8, CancellationToken token)
        {
            Frame f = new Frame()
            {
                Dynamic = true,
                DynSize = DZ,
                MidX = midx,
                MidY = midy
            };
            byte[,] gfx = new byte[128, f.DynSize.Height];


            List<TileOptimizer.Tile> allTiles8x8 = tiles.FindAll(t => t.Width == 8);
            List<TileOptimizer.Tile> allTiles16x16 = tiles.FindAll(t => t.Width == 16);

            allTiles8x8.Sort(tilesorter);

            allTiles16x16.Sort(tilesorter);

            int x;
            int y;
            int i = 0;
            Color c;

            foreach (var tile in allTiles16x16)
            {
                token.ThrowIfCancellationRequested();
                x = (i % 16) * 8;
                y = (i / 16) * 16;

                for (int q = 0; q < 16 && tile.X + q < bp.Width; q++)
                {
                    for (int p = 0; p < 16 && tile.Y + p < bp.Height; p++)
                    {
                        c = bp.GetPixel(tile.X + q, tile.Y + p);
                        c = getSNESColor(c);
                        if (pal.ContainsKey(c.ToArgb()))
                            gfx[x + q,y + p] = pal[c.ToArgb()];
                    }
                }

                f.AddTile(new TileMask(TileSP.SP23, Tile.CreateFromGraphics(gfx, x / 8, y / 8, 16), 2, false, false)
                {
                    XDisp = tile.X * 2,
                    YDisp = tile.Y * 2
                });

                i += 2;
            }

            int alternator = 0;

            foreach (var tile in allTiles8x8)
            {
                token.ThrowIfCancellationRequested();
                x = ((i % 16) * 8) + ((alternator % 2) * 8);
                y = ((i / 16) * 16) + (((alternator % 4) / 2) * 8);

                for (int q = 0; q < 8 && tile.X + q < bp.Width; q++)
                {
                    for (int p = 0; p < 8 && tile.Y + p < bp.Height; p++)
                    {
                        c = bp.GetPixel(tile.X + q, tile.Y + p);
                        c = getSNESColor(c);
                        if (pal.ContainsKey(c.ToArgb()))
                            gfx[x + q, y + p] = pal[c.ToArgb()];
                    }
                }

                f.AddTile(new TileMask(TileSP.SP23, Tile.CreateFromGraphics(gfx, x / 8, y / 8, 8), 2, false, false)
                {
                    XDisp = tile.X * 2,
                    YDisp = tile.Y * 2
                });

                alternator++;

                if (alternator % 4 == 0)
                    i += 2;
            }

            f.GFX = SnesGraphics.GetGFXFromColorMatrix(gfx);
            f.Sort(tilesorter);
            return f;
        }

        public static TileMask[] CopyTilesFromDynamicPose(Frame frame, TileMask[] templates)
        {
            if (frame?.GFX == null || templates == null) return Array.Empty<TileMask>();
            byte[,] colors = SnesGraphics.GenerateGFX(frame.GFX);
            var tiles = new TileMask[templates.Length];
            for (int i = 0; i < templates.Length; i++)
            {
                TileMask template = templates[i];
                int row = Convert.ToInt32(template.Tile.Substring(1, 1), 16);
                int column = Convert.ToInt32(template.Tile.Substring(2, 1), 16);
                tiles[i] = template.CloneWithTile(Tile.CreateFromGraphics(colors, column, row, template.Size));
            }
            return tiles;
        }

        public sealed class TileClipboard
        {
            private readonly TileMask[] tiles;
            private readonly byte[,] graphics;
            public readonly int X, Y, Width, Height;

            public TileClipboard(Frame frame, List<TileMask> selection)
            {
                tiles = selection.Select(t => t.ClipboardCopy()).ToArray();
                foreach (var t in tiles)
                {
                    t.XDisp /= t.Zoom;
                    t.YDisp /= t.Zoom;
                    if (!frame.Dynamic && t.SP == TileSP.SP23) t.UsesGlobalGraphics = true;
                }
                X = tiles.Min(t => t.XDisp);
                Y = tiles.Min(t => t.YDisp);
                Width = tiles.Max(t => t.XDisp + t.Size) - X;
                Height = tiles.Max(t => t.YDisp + t.Size) - Y;
                if (tiles.Any(IsDynamic)) graphics = SnesGraphics.GenerateGFX(frame.GFX);
            }

            private static bool IsDynamic(TileMask t) => t.SP == TileSP.SP23 && !t.UsesGlobalGraphics;
            private static int Slot(TileMask t) => Convert.ToInt32(t.Tile.Substring(1), 16);

            public TileMask[] Paste(Frame frame)
            {
                if (graphics == null) return tiles.Select(t => t.Clone()).ToArray();

                var size = frame.Dynamic ? frame.DynSize : DynamicSize.DynamicSprite112x112;
                var target = frame.Dynamic ? SnesGraphics.GenerateGFX(frame.GFX) : new byte[128, size.Height];
                var used = new bool[16 * size.Height / 8];
                if (frame.Dynamic)
                    foreach (var t in frame.Tiles.Where(IsDynamic))
                        Reserve(Slot(t), t.Size);

                var slots = new Dictionary<TileMask, int>();
                bool changed = !frame.Dynamic;
                foreach (var t in tiles.Where(IsDynamic).OrderByDescending(t => t.Size))
                {
                    int original = Slot(t);
                    int sx = original % 16 * 8, sy = original / 16 * 8;
                    int free = -1, match = -1;
                    for (int i = 0; i < used.Length; i++)
                    {
                        int slot = (original + i) % used.Length;
                        int x = slot % 16 * 8, y = slot / 16 * 8;
                        if (x + t.Size > 128 || y + t.Size > size.Height) continue;
                        bool same = true, empty = free < 0 && x + t.Size <= size.Width;
                        for (int u = 0; u < t.Size && (same || empty); u++)
                        for (int v = 0; v < t.Size && (same || empty); v++)
                        {
                            byte pixel = target[x + u, y + v];
                            same &= pixel == SourcePixel(sx + u, sy + v);
                            empty &= pixel == 0 && !used[slot + u / 8 + 16 * (v / 8)];
                        }
                        if (same) { match = slot; break; }
                        if (empty) free = slot;
                    }
                    if (match < 0)
                    {
                        if (free < 0) return null;
                        match = free;
                        for (int u = 0; u < t.Size; u++)
                        for (int v = 0; v < t.Size; v++)
                            target[free % 16 * 8 + u, free / 16 * 8 + v] = SourcePixel(sx + u, sy + v);
                        changed = true;
                    }
                    Reserve(match, t.Size);
                    slots.Add(t, match);
                }

                var copies = tiles.Select(t => slots.TryGetValue(t, out int slot)
                    ? t.CloneWithTile(Tile.CreateFromGraphics(target, slot % 16, slot / 16, t.Size))
                    : t.Clone()).ToArray();
                if (changed)
                {
                    frame.GFX = SnesGraphics.GetGFXFromColorMatrix(target);
                    if (!frame.Dynamic)
                        foreach (var t in frame.Tiles.Where(IsDynamic)) t.UsesGlobalGraphics = true;
                    frame.Dynamic = true;
                    frame.DynSize = size;
                }
                return copies;

                byte SourcePixel(int x, int y) =>
                    x < 128 && y < graphics.GetLength(1) ? graphics[x, y] : (byte)0;

                void Reserve(int slot, int pixels)
                {
                    for (int y = 0; y < pixels / 8; y++)
                    for (int x = 0; x < pixels / 8; x++)
                        if (slot % 16 + x < 16 && slot + x + 16 * y < used.Length)
                            used[slot + x + 16 * y] = true;
                }
            }
        }

        static readonly int[] space24x16 = { 1, 1, 1 };
        static int tilesorter(TileMask tm1, TileMask tm2)
        {
            if (tm1.XDisp < tm2.XDisp) return -1;
            else if (tm1.XDisp > tm2.XDisp) return 1;

            if (tm1.YDisp < tm2.YDisp) return -1;
            else if (tm1.YDisp > tm2.YDisp) return 1;

            return 0;
        }

        static int tilesorter(TileOptimizer.Tile t1, TileOptimizer.Tile t2)
        {
            if (t1.Y < t2.Y)
                return -1;
            if (t1.Y > t2.Y)
                return 1;
            if (t1.X < t2.X)
                return -1;
            if (t1.X > t2.X)
                return 1;
            return 0;
        }
    }
}
