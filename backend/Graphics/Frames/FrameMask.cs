using System;
using System.Drawing;
using System.Linq;

namespace SMWControlibBackend.Graphics.Frames
{
    public class FrameMask
    {
        public Frame Frame;
        public int Time = 4;
        public int Index { get; internal set; }
        public FrameMask Next;
        public bool FlipX, FlipY;

        public Bitmap GetBitmap()
        {
            if (Frame.Tiles == null || Frame.TilesLenght <= 0) return null;
            if (Frame.Tiles.Any(tile => FlipX && tile.MirroredXOffset.HasValue || FlipY && tile.MirroredYOffset.HasValue))
                return GetBitmapWithMirroredOffsets();
            Bitmap bp = Frame.GetBitmap();
            int pivotX = 128 + Frame.MidX;
            int pivotY = 112 + Frame.MidY;
            int x = Frame.MinX - pivotX;
            int y = Frame.MinY - pivotY;
            int halfWidth = Math.Max(Math.Abs(x), Math.Abs(x + bp.Width));
            int halfHeight = Math.Max(Math.Abs(y), Math.Abs(y + bp.Height));
            var bp2 = new Bitmap(Math.Max(1, halfWidth * 2), Math.Max(1, halfHeight * 2));

            using (var graphics = System.Drawing.Graphics.FromImage(bp2))
            {
                graphics.DrawImageUnscaled(bp, halfWidth + x, halfHeight + y);
            }

            if (FlipX && FlipY)
                bp2.RotateFlip(RotateFlipType.RotateNoneFlipXY);
            else if (FlipX)
                bp2.RotateFlip(RotateFlipType.RotateNoneFlipX);
            else if (FlipY)
                bp2.RotateFlip(RotateFlipType.RotateNoneFlipY);

            return bp2;
        }

        private Bitmap GetBitmapWithMirroredOffsets()
        {
            var tiles = Frame.Tiles.Select(tile =>
            {
                int x = tile.XDisp / tile.Zoom - 128;
                int y = tile.YDisp / tile.Zoom - 112;
                if (FlipX) x = tile.MirroredXOffset ?? 2 * Frame.MidX - x - tile.Size;
                if (FlipY) y = tile.MirroredYOffset ?? 2 * Frame.MidY - y - tile.Size;
                return (Tile: tile, X: x, Y: y);
            }).ToArray();
            int centerX = tiles.Max(item => Math.Max(Math.Abs(item.X - Frame.MidX),
                Math.Abs(item.X + item.Tile.Size - Frame.MidX)));
            int centerY = tiles.Max(item => Math.Max(Math.Abs(item.Y - Frame.MidY),
                Math.Abs(item.Y + item.Tile.Size - Frame.MidY)));
            var bitmap = new Bitmap(Math.Max(1, centerX * 2), Math.Max(1, centerY * 2));
            using var graphics = System.Drawing.Graphics.FromImage(bitmap);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            foreach (var item in tiles)
            {
                Bitmap image = item.Tile.GetBitmap();
                if (image == null) continue;
                int size = item.Tile.Size;
                int x = item.X + centerX - Frame.MidX;
                int y = item.Y + centerY - Frame.MidY;
                var corners = new[]
                {
                    new Point(x + (FlipX ? size : 0), y + (FlipY ? size : 0)),
                    new Point(x + (FlipX ? 0 : size), y + (FlipY ? size : 0)),
                    new Point(x + (FlipX ? size : 0), y + (FlipY ? 0 : size))
                };
                graphics.DrawImage(image, corners);
            }
            return bitmap;
        }
    }
}
