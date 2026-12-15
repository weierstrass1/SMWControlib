using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;

namespace SMWControlibBackend.Logic;

public sealed partial class SpriteResourceExport
{
    public sealed class DkcExport
    {
        private readonly byte[] data;
        private readonly byte[] palette;
        private sealed record Pose(int Start, int End, byte[] Header, byte[] Coordinates);
        private readonly Pose[] poses;
        public int TwoTransfers { get; }
        public int OneTransfer { get; }
        public int Bytes => data.Length;
        public int PackedBytes => Bytes + poses.Sum(p => p == null ? 0 : p.Header.Length + p.Coordinates.Length);

        public DkcExport(Frame[] frames, byte[] sp12, byte[] sp34, PaletteId bank)
        {
            if (frames.Length == 0) throw new InvalidDataException(Language.Ui("Add a pose before exporting."));
            palette = ColorPalette.SaveSpritePalette(bank);
            var graphics = ResolveGraphics(frames, sp12, sp34);
            using var output = new MemoryStream();
            poses = new Pose[frames.Length];
            for (int pose = 0; pose < frames.Length; pose++)
            {
                if (graphics[pose].Length == 0) continue;
                poses[pose] = WritePose(output, frames[pose], graphics[pose], pose, bank);
                if (poses[pose].Header[7] != 0) TwoTransfers++;
                else OneTransfer++;
            }
            data = output.ToArray();
        }

        public Dictionary<string, byte[]> Files(string name, bool packPoses = false)
        {
            using var packed = packPoses ? new MemoryStream(PackedBytes) : null;
            var table = new StringBuilder();
            table.AppendLine("; Local indices. Map null entries to game pose 0.");
            table.AppendLine($"{name}Poses:");
            for (int i = 0; i < poses.Length; i++)
                table.AppendLine(poses[i] == null ? "    dl $000000" : $"    dl {name}Pose{i}");

            for (int i = 0; i < poses.Length; i++)
            {
                var pose = poses[i];
                if (pose == null) continue;
                table.AppendLine().AppendLine($"{name}Pose{i}:");
                if (packPoses)
                {
                    long start = packed.Position;
                    packed.Write(pose.Header);
                    packed.Write(pose.Coordinates);
                    packed.Write(data, pose.Start, pose.End - pose.Start);
                    table.AppendLine($"    incbin \"{name}.bin\":${start:X6}..${packed.Position:X6}");
                }
                else AppendPoseTable(table, name, pose);
                table.AppendLine($"    assert bank({name}Pose{i}) == bank(pc()-1), \"Pose {i} crosses a bank boundary\"");
            }
            table.AppendLine().AppendLine($"{name}Palette:").AppendLine($"    incbin \"{name}Pal.bin\"");
            return new Dictionary<string, byte[]>
            {
                [name + ".bin"] = packed?.ToArray() ?? data,
                [name + "Pal.bin"] = palette,
                [name + "Tables.asm"] = Encoding.UTF8.GetBytes(table.ToString())
            };
        }

        private static void AppendPoseTable(StringBuilder table, string name, Pose pose)
        {
            var h = pose.Header;
            table.AppendLine(".Header");
            table.AppendLine($"    db ${h[0]:X2}       ; 16x16 count");
            table.AppendLine($"    db ${h[1]:X2},${h[2]:X2}   ; 8x8 group 1: count, first tile");
            table.AppendLine($"    db ${h[3]:X2},${h[4]:X2}   ; 8x8 group 2: count, first tile");
            table.AppendLine($"    db ${h[5]:X2}       ; DMA 1: tile count ({h[5] * 32} bytes)");
            table.AppendLine($"    db ${h[6]:X2},${h[7]:X2}   ; DMA 2: destination, tile count ({h[7] * 32} bytes)");

            AppendPositions(table, ".Tiles16x16", pose.Coordinates, 0, h[0], 0, true);
            AppendPositions(table, ".Tiles8x8Group1", pose.Coordinates, h[0], h[1], h[2], false);
            AppendPositions(table, ".Tiles8x8Group2", pose.Coordinates, h[0] + h[1], h[3], h[4], false);

            int split = pose.Start + h[5] * 32;
            table.AppendLine().AppendLine(".GraphicsDMA1");
            table.AppendLine($"    incbin \"{name}.bin\":${pose.Start:X6}..${split:X6}");
            if (h[7] != 0)
            {
                table.AppendLine().AppendLine(".GraphicsDMA2");
                table.AppendLine($"    incbin \"{name}.bin\":${split:X6}..${pose.End:X6}");
            }
        }

        private static void AppendPositions(StringBuilder table, string label, byte[] coordinates,
            int start, int count, int firstCode, bool large)
        {
            if (count == 0) return;
            table.AppendLine().AppendLine(label);
            table.AppendLine("    ;  X,  Y     Tile     Offset X, Y");
            for (int i = 0; i < count; i++)
            {
                int code = large ? i / 8 * 32 + i % 8 * 2 : firstCode + i;
                int x = coordinates[(start + i) * 2];
                int y = coordinates[(start + i) * 2 + 1];
                table.AppendLine($"    db ${x:X2},${y:X2}   ; ${code:X2}      {x - 128,4}, {y - 128,4}");
            }
        }

        private Pose WritePose(Stream output, Frame frame, Graphic[] graphics, int pose, PaletteId bank)
        {
            var tiles = frame.Tiles.ToArray();
            int large = tiles.Count(tile => tile.Size == 16);
            int small = tiles.Length - large;
            // Each complete pair of VRAM rows contains eight large pieces.
            int rows = large / 8 * 32;
            int top = large % 8 * 2;
            int first = top == 0 ? small : Math.Min(small, 16 - top);
            int second = small - first;
            int gap = top != 0 && top + first < 16 ? top : 0;
            int dma1 = large * 4 + small - gap;
            int smallStart = rows + top;
            int bottom = rows + 16;
            if (dma1 > 255 || bottom + top > 256 && top > 0 || smallStart + first > 256)
                throw new InvalidDataException(Language.Ui("Pose {0} exceeds DKC1 tile addressing or DMA limits.", pose));

            var header = new byte[] { (byte)large, (byte)first, (byte)(first == 0 ? 0 : smallStart),
                (byte)second, (byte)(second == 0 ? 0 : bottom + top), (byte)dma1,
                (byte)(gap == 0 ? 0 : bottom), (byte)gap };

            var cells = new byte[256][];
            var original = new Dictionary<(int, int), int>();
            var grouped = new Dictionary<(int, int), int>();
            var mappings = new Dictionary<PaletteId, int[]>();
            int bigIndex = 0, smallIndex = 0;
            var coordinates = new byte[tiles.Length * 2];
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                int x = tile.XDisp / tile.Zoom;
                int y = tile.YDisp / tile.Zoom + 16;
                if ((uint)x > 255 || (uint)y > 255 || tile.Size is not (8 or 16))
                    throw new InvalidDataException(Language.Ui("Pose {0}, tile {1}: invalid size or position ({2}, {3}).", pose, i, x, y));

                int order, code;
                if (tile.Size == 16)
                {
                    order = bigIndex++;
                    code = order / 8 * 32 + order % 8 * 2;
                }
                else
                {
                    order = large + smallIndex;
                    code = smallIndex < first ? smallStart + smallIndex : bottom + top + smallIndex - first;
                    smallIndex++;
                }
                coordinates[order * 2] = (byte)x;
                coordinates[order * 2 + 1] = (byte)y;
                if (!mappings.TryGetValue(tile.Palette, out var map))
                {
                    map = new int[16];
                    byte[] source = ColorPalette.SaveSpritePalette(tile.Palette);
                    for (int j = 1; j < 16; j++)
                        map[j] = tile.Palette == bank ? j : FindColor(source, j);
                    mappings.Add(tile.Palette, map);
                }

                var bytes = graphics[i].Data;
                for (int v = 0; v < tile.Size; v++)
                for (int u = 0; u < tile.Size; u++)
                {
                    int sx = tile.FlipX ? tile.Size - 1 - u : u;
                    int sy = tile.FlipY ? tile.Size - 1 - v : v;
                    int row = (sy / 8 * 2 + sx / 8) * 32 + sy % 8 * 2;
                    int index = 0;
                    for (int plane = 0; plane < 4; plane++)
                        index |= ((bytes[row + plane / 2 * 16 + plane % 2] >> (7 - sx % 8)) & 1) << plane;
                    int color = map[index];
                    if (color < 0)
                        throw new InvalidDataException(Language.Ui("Pose {0}, tile {1}: {2} lacks color {3:X} from {4}.", pose, i, bank, index, tile.Palette));
                    var cell = cells[code + v / 8 * 16 + u / 8] ??= new byte[32];
                    if (color == 0) continue;
                    for (int plane = 0; plane < 4; plane++)
                        if ((color & (1 << plane)) != 0)
                            cell[v % 8 * 2 + plane / 2 * 16 + plane % 2] |= (byte)(128 >> (u % 8));

                    var point = (x + u, y + v);
                    original[point] = color;
                    grouped[point] = Math.Max(grouped.GetValueOrDefault(point), order * 16 + color);
                }
            }
            if (original.Any(pixel => pixel.Value != grouped[pixel.Key] % 16))
                throw new InvalidDataException(Language.Ui("Pose {0}: grouping large tiles first changes visible overlap.", pose));
            int start = (int)output.Position;
            foreach (var cell in cells)
                if (cell != null) output.Write(cell);
            return new Pose(start, (int)output.Position, header, coordinates);
        }

        private int FindColor(byte[] source, int index)
        {
            for (int i = 0; i < palette.Length; i += 2)
                if (palette[i] == source[index * 2 - 2] && palette[i + 1] == source[index * 2 - 1])
                    return i / 2 + 1;
            return -1;
        }
    }
}
