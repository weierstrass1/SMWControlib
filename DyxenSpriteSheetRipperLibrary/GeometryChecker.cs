using System;
using System.Collections.Generic;
using System.Text;

namespace DyxenSpriteSheetRipperLibrary;
public class GeometryChecker
{
    public static Tile? FindCorner(int x, int y, int width, int height, int tileSize, bool[] trimmed)
    {
        int radius = tileSize / 2;
        int xlimit = Math.Min(x + tileSize, width);
        int ylimit = Math.Min(y + tileSize, height) * width;
        int yMin = Math.Max(y - tileSize + 1, 0) * width;

        int index;
        int left = width;
        int right = 0;
        int top = height;
        int bottom = 0;
        for (int i = Math.Max(x - tileSize + 1, 0); i < xlimit; i++)
        {
            for (int j = yMin, j1 = yMin / width; j < ylimit; j += width, j1++)  
            {
                index = j + i;
                if (!trimmed[index])
                    continue;
                if(left > i) left = i;
                if (right < i) right = i;
                if (top > j1) top = j1;
                if (bottom < j1) bottom = j1;
            }
        }
        if (right < left || bottom < top)
            return null;

        Tile? best = null;
        int bestCount = 0;
        for (int sideY = 0; sideY < 2; sideY++)
        for (int sideX = 0; sideX < 2; sideX++)
        {
            bool north = sideY == 0, west = sideX == 0;
            int tileY = north ? top : bottom - tileSize + 1;
            int tileX = west ? left : right - tileSize + 1;
            if (x < tileX || x >= tileX + tileSize || y < tileY || y >= tileY + tileSize)
                continue;

            int edgeX = west ? tileX : tileX + tileSize - 1;
            int edgeY = north ? tileY : tileY + tileSize - 1;
            int outsideX = west ? tileX - radius : tileX + tileSize;
            int outsideY = north ? tileY - radius : tileY + tileSize;
            int span = tileSize + 2 * radius;
            if (IsFreeSpace(edgeX, tileY, 1, tileSize, width, height, trimmed) ||
                IsFreeSpace(tileX, edgeY, tileSize, 1, width, height, trimmed) ||
                !IsFreeSpace(outsideX, tileY - radius, radius, span, width, height, trimmed) ||
                !IsFreeSpace(tileX - radius, outsideY, span, radius, width, height, trimmed))
                continue;

            int count = 0;
            for (int row = Math.Max(0, tileY); row < Math.Min(height, tileY + tileSize); row++)
            for (int col = Math.Max(0, tileX); col < Math.Min(width, tileX + tileSize); col++)
                if (trimmed[row * width + col]) count++;

            if (count <= bestCount) continue;
            bestCount = count;
            best = new Tile { X = tileX, Y = tileY, Width = tileSize, Height = tileSize };
        }
        return best;
    }

    private static bool IsFreeSpace(int x, int y, int w, int h, int width, int height, bool[] trimmed)
    {
        int minI = Math.Max(x, 0);
        int minJ = Math.Max(y, 0);
        int maxI = Math.Min(x + w, width);
        int maxJ = Math.Min(y + h, height);
        for (int i = minI; i < maxI; i++)
        {
            for(int j = minJ; j < maxJ; j++)
            {
                if (trimmed[(j * width) + i])
                    return false;
            }
        }
        return true;
    }

    public static IReadOnlyList<Tile> GetCornerTiles(Tile corner, int width, int height,
        int smallSize, bool[] pending, int smallLimit = int.MaxValue, CancellationToken token = default)
    {
        var pixels = new List<(int X, int Y)>();
        for (int y = Math.Max(0, corner.Y); y < Math.Min(height, corner.Y + corner.Height); y++)
        for (int x = Math.Max(0, corner.X); x < Math.Min(width, corner.X + corner.Width); x++)
            if (pending[y * width + x]) pixels.Add((x, y));
    
        var tiles = new List<Tile>(3);
        int maxSmall = Math.Min(smallLimit, Math.Min(3, (corner.Width * corner.Height - 1) / (smallSize * smallSize)));
        for (int limit = 1; limit <= maxSmall; limit++)
            if (Cover(pixels, limit)) return tiles;
    
        return [corner];
    
        bool Cover(List<(int X, int Y)> remaining, int slots)
        {
            token.ThrowIfCancellationRequested();
            if (remaining.Count == 0) return true;
            if (slots == 0 || remaining.Count > slots * smallSize * smallSize) return false;
    
            int minX = remaining.Min(p => p.X), minY = remaining.Min(p => p.Y);
            var first = remaining[0];
            for (int y = Math.Max(minY, first.Y - smallSize + 1); y <= first.Y; y++)
            for (int x = Math.Max(minX, first.X - smallSize + 1); x <= first.X; x++)
            {
                var rest = remaining.FindAll(p => p.X < x || p.X >= x + smallSize ||
                    p.Y < y || p.Y >= y + smallSize);
                tiles.Add(new Tile { X = x, Y = y, Width = smallSize, Height = smallSize });
                if (Cover(rest, slots - 1)) return true;
                tiles.RemoveAt(tiles.Count - 1);
            }
            return false;
        }
    }
}
