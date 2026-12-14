using System.Drawing;
using System.Drawing.Drawing2D;

namespace SMWControlibControls.GraphicsControls
{
    public sealed record GridPreviewColors(Color Light, Color Dark, Color ObjectClipping, Color SpriteClipping)
    {
        public static GridPreviewColors Default { get; } = new(
            Color.FromArgb(224, 225, 229), Color.FromArgb(193, 196, 204),
            Color.FromArgb(115, 53, 122), Color.FromArgb(15, 101, 98));

        internal void DrawBackground(Graphics graphics, int width, int height, int zoom)
        {
            int cell = 16 * zoom;
            graphics.Clear(Light);
            using var dark = new SolidBrush(Dark);
            int originX = VanillaClippingOverlay.OriginX * zoom;
            int originY = VanillaClippingOverlay.OriginY * zoom;
            for (int y = originY % cell, row = -originY / cell; y < height; y += cell, row++)
                for (int x = originX % cell + ((row - originX / cell + 1) & 1) * cell; x < width; x += 2 * cell)
                    graphics.FillRectangle(dark, x, y, cell, cell);
        }
    }

    internal static class VanillaClippingOverlay
    {
        public const int OriginX = 128, OriginY = 112;

        // Indices and geometry from the SMW sprite and object clipping list.
        private static readonly (int X, int Y, int Width, int Height)[] SpriteBounds =
        [
            (2, 3, 12, 10), (2, 3, 12, 21), (16, -2, 16, 18),
            (20, 8, 8, 8), (0, -2, 48, 14), (0, -2, 80, 14),
            (1, 2, 14, 24), (8, 8, 40, 48), (-8, -2, 32, 16),
            (-2, 8, 20, 30), (3, 7, 1, 2), (6, 6, 3, 3),
            (1, -2, 13, 22), (0, -4, 15, 16), (6, 6, 20, 20),
            (2, -2, 36, 18), (0, -2, 15, 32), (-24, -24, 64, 64),
            (-4, 16, 8, 52), (-4, 16, 8, 116), (4, 2, 24, 12),
            (0, -2, 15, 14), (-4, -12, 24, 24), (2, 8, 12, 69),
            (2, 19, 12, 58), (2, 35, 12, 42), (2, 51, 12, 26),
            (2, 67, 12, 10), (0, 10, 10, 48), (2, -3, 28, 27),
            (-32, -8, 48, 32), (-16, -4, 48, 18), (-4, -24, 8, 24),
            (-4, 16, 8, 24), (0, 0, 16, 16), (-8, -24, 32, 32),
            (-12, 32, 56, 56), (-14, 4, 60, 20), (0, 88, 32, 8),
            (-4, -4, 24, 24), (-14, -24, 28, 40), (-16, -4, 32, 27),
            (2, -8, 12, 19), (0, 2, 16, 76), (-8, -8, 16, 16),
            (4, 4, 8, 4), (2, -2, 28, 34), (2, -2, 28, 32),
            (8, -14, 16, 28), (0, -2, 48, 18), (0, -2, 48, 18),
            (0, -2, 64, 18), (-4, -4, 8, 8), (3, 0, 18, 32),
            (8, 8, 52, 46), (0, -8, 15, 20), (8, 16, 32, 40),
            (4, 3, 8, 10), (-8, 16, 32, 16), (0, 0, 16, 13)
        ];

        private static readonly ((int X, int Y) Right, (int X, int Y) Left, (int X, int Y) Bottom, (int X, int Y) Top)[] ObjectPoints =
        [
            ((14, 8), (2, 8), (8, 16), (8, 2)),
            ((14, 18), (2, 18), (7, 32), (7, 2)),
            ((7, 7), (7, 7), (7, 7), (7, 7)),
            ((14, 16), (2, 16), (8, 32), (8, 11)),
            ((16, 18), (0, 18), (8, 32), (8, 2)),
            ((13, 24), (2, 24), (8, 32), (8, 16)),
            ((7, 4), (0, 4), (4, 8), (4, 0)),
            ((31, 16), (1, 16), (16, 31), (16, 1)),
            ((15, 8), (0, 8), (8, 15), (8, 0)),
            ((16, 8), (0, 8), (8, 16), (8, 0)),
            ((13, 72), (2, 72), (8, 80), (8, 66)),
            ((14, 4), (2, 4), (8, 8), (8, 0)),
            ((13, 0), (2, 0), (8, 0), (8, 0)),
            ((16, 8), (0, 8), (8, 16), (8, 0)),
            ((31, 8), (0, 8), (16, 16), (16, 0))
        ];

        public static void Draw(Graphics graphics, int zoom, int? objectClipping, int? spriteClipping, GridPreviewColors colors)
        {
            if (spriteClipping is int spriteIndex && spriteIndex >= 0 && spriteIndex < SpriteBounds.Length)
            {
                var bounds = SpriteBounds[spriteIndex];
                int x = (OriginX + bounds.X) * zoom;
                int y = (OriginY + bounds.Y) * zoom;
                using var outline = new Pen(colors.SpriteClipping) { DashStyle = DashStyle.Dash };
                graphics.DrawRectangle(outline, x, y, bounds.Width * zoom, bounds.Height * zoom);
            }

            if (objectClipping is int objectIndex && objectIndex >= 0 && objectIndex < ObjectPoints.Length)
            {
                var points = ObjectPoints[objectIndex];
                int radius = System.Math.Max(2, zoom);
                using var brush = new SolidBrush(colors.ObjectClipping);
                DrawPoint(points.Right);
                DrawPoint(points.Left);
                DrawPoint(points.Bottom);
                DrawPoint(points.Top);

                void DrawPoint((int X, int Y) point)
                {
                    int x = (OriginX + point.X) * zoom;
                    int y = (OriginY + point.Y) * zoom;
                    graphics.FillEllipse(brush, x - radius, y - radius, 2 * radius + 1, 2 * radius + 1);
                }
            }
        }
    }
}
