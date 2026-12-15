using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Interaction;

namespace SMWControlibBackend.Logic
{
    public sealed partial class SpriteResourceExport
    {
        private readonly string name;
        private readonly string[] drawings;
        private readonly string[] dynamicSizes;
        private readonly List<byte[]> blocks = new();
        private readonly Frame[] frames;
        private readonly bool dynamic, flipX, flipY, dynamicPalette;
        public int GraphicsBytes { get; private set; }
        public int BinaryBytes => Enumerable.Range(0, SectionCount).Sum(i =>
        {
            var (start, end) = BlockRange(i);
            return BinarySize(end - start);
        });

        private static int BinarySize(int count) => ((count + 7) / 8) * 1024;

        private (int Start, int End) BlockRange(int i) =>
            (sections?[i].BlockBase ?? 0, i + 1 < SectionCount ? sections[i + 1].BlockBase : blocks.Count);

        public bool HasSequentialDrawIds => drawings.Select((body, index) => (body, index))
            .GroupBy(pose => pose.body).SelectMany(group => group.Select(pose => pose.index))
            .SequenceEqual(Enumerable.Range(0, drawings.Length));

        public SpriteResourceExport(string name, Frame[] frames, bool dynamic, byte[] sp12, bool flipX, bool flipY,
            bool dynamicPalette = false, byte[] sp34 = null, bool splitSections = false)
        {
            if (frames.Length == 0 || frames.Length > 256)
                throw new InvalidDataException(Language.Ui("Export requires between 1 and 256 poses."));
            this.name = name;
            this.frames = frames;
            this.dynamic = dynamic;
            this.dynamicPalette = dynamicPalette;
            this.flipX = flipX;
            this.flipY = flipY;
            if (dynamic)
            {
                var graphics = ResolveGraphics(frames, sp12, sp34);
                if (splitSections && TryBuildSections(graphics, out var sectionDrawings, out var sectionSizes))
                {
                    drawings = sectionDrawings;
                    dynamicSizes = sectionSizes;
                    return;
                }

                drawings = new string[frames.Length];
                dynamicSizes = new string[frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    var pack = PackGraphics(graphics[i].Distinct());
                    if (pack.Blocks.Count > 64)
                        throw new InvalidDataException(Language.Ui("Pose {0} exceeds Dynamic Xtreme's tile code range.", i));
                    blocks.AddRange(pack.Blocks);
                    GraphicsBytes += pack.Bytes;
                    dynamicSizes[i] = pack.Size;
                    drawings[i] = DrawPose(frames[i], frames[i].Tiles, graphics[i].Select(graphic => pack.Codes[graphic]).ToArray());
                }
            }
            else
            {
                drawings = frames.Select(frame => DrawPose(frame, frame.Tiles, frame.Tiles.Select(GetTileCode).ToArray())).ToArray();
                dynamicSizes = [];
            }
        }

        public void AddFiles(IDictionary<string, byte[]> files, bool hitboxes,
            IReadOnlyDictionary<string, string> properties, string paletteFile,
            bool useCallbacks = false, string spriteFamily = "Normal", bool useHitman = true, string[] paletteFiles = null)
        {
            paletteFiles ??= paletteFile == null ? [] : [paletteFile];
            for (int i = 0; i < SectionCount; i++)
            {
                string file = SectionName(name, i);
                var current = sections?[i];
                var next = i + 1 < SectionCount ? sections[i + 1] : null;
                string draw = BuildDrawInfo(current?.DrawBase ?? 0, next?.DrawBase ?? drawings.Length);
                files.Add(Path.Combine("DynamicXtreme", file + ".drawinfo"), Encoding.UTF8.GetBytes(draw));
                if (!dynamic) continue;

                var (start, end) = BlockRange(i);
                var poses = (current?.GraphicsBase ?? 0)..(next?.GraphicsBase ?? dynamicSizes.Length);
                AddDynamicFiles(files, file, i == 0 ? paletteFiles : [], dynamicSizes.AsSpan(poses),
                    blocks.GetRange(start, end - start));
            }
            if (useHitman) AddHitmanFiles(files, hitboxes, properties, useCallbacks, spriteFamily);
        }

        public void AddHitmanFiles(IDictionary<string, byte[]> files, bool hitboxes,
            IReadOnlyDictionary<string, string> properties, bool useCallbacks, string spriteFamily)
        {
            if (hitboxes) files.Add(Path.Combine("HitmanTool", name + ".hitboxinfo"), Encoding.UTF8.GetBytes(BuildHitboxInfo(files, useCallbacks, spriteFamily)));
            if (spriteFamily == "Normal")
            {
                var effectiveProperties = properties.ToDictionary(property => property.Key, property => property.Value,
                    StringComparer.OrdinalIgnoreCase);
                if (hitboxes) effectiveProperties.TryAdd("HitboxSystem", "03");
                files.Add(Path.Combine("HitmanTool", name + ".hitman.json"), JsonSerializer.SerializeToUtf8Bytes(new
                {
                    Name = name,
                    IsCustom = true,
                    Properties = effectiveProperties.Select(property => new { PropertyName = property.Key, Value = property.Value })
                }, new JsonSerializerOptions { WriteIndented = true }));
            }
        }

        private static void AddDynamicFiles(IDictionary<string, byte[]> files, string name, string[] paletteFiles,
            ReadOnlySpan<string> dynamicSizes, List<byte[]> blocks)
        {
            var info = new StringBuilder().AppendLine("PosesGraphics:").AppendLine(name + ".bin")
                .AppendLine().AppendLine("NumberOf16x16TilesPerPose:");
            for (int i = 0; i < dynamicSizes.Length;)
            {
                int end = i;
                while (end + 1 < dynamicSizes.Length && dynamicSizes[end + 1] == dynamicSizes[i]) end++;
                info.Append(".Pose").Append(i == end ? i.ToString(CultureInfo.InvariantCulture) : $"{i}..{end}")
                    .Append(' ').AppendLine(dynamicSizes[i]);
                i = end + 1;
            }
            var gfx = new byte[BinarySize(blocks.Count)];
            for (int i = 0; i < blocks.Count; i++)
            {
                int top = (i / 8) * 1024 + (i % 8) * 64;
                Buffer.BlockCopy(blocks[i], 0, gfx, top, 64);
                Buffer.BlockCopy(blocks[i], 64, gfx, top + 512, 64);
            }
            if (paletteFiles.Length > 0)
            {
                info.AppendLine().AppendLine("Palettes:");
                // Unassigned versions fall back to the first palette.
                for (int version = 0; version < 16; version++) info.AppendLine(version < paletteFiles.Length ? paletteFiles[version] : paletteFiles[0]);
            }
            files.Add(Path.Combine("DynamicXtreme", name + ".bin"), gfx);
            files.Add(Path.Combine("DynamicXtreme", name + ".dynamicinfo"), Encoding.UTF8.GetBytes(info.ToString()));
        }

        private string DrawPose(Frame frame, IEnumerable<TileMask> tiles, int[] codes, bool multisection = false)
        {
            var text = new StringBuilder().AppendLine($".NumberOfTiles: {codes.Length}");
            if (!dynamic) text.AppendLine(".IsStatic");
            if (codes.Length == 0) return text.ToString();

            AppendField("TileCodes", codes, 0);
            AppendField("Properties", tiles.Select(tile =>
                (tile.FlipX ? 0x40 : 0) | (tile.FlipY ? 0x80 : 0) |
                (multisection ? 0 : (int)tile.Priority | (dynamic ? 0 : (int)tile.SP) |
                    (!dynamicPalette ? ((int)tile.Palette << 1) & 14 : 0))), 0);
            AppendField("XOffsets", tiles.Select(tile => Offset(tile.XDisp / tile.Zoom - 128)), 0);
            AppendField("YOffsets", tiles.Select(tile => Offset(tile.YDisp / tile.Zoom - 112)), 0);
            AppendField("Sizes", tiles.Select(tile => tile.Size == 16 ? 2 : 0), 2);
            if (flipX) text.AppendLine($".XPivot: ${unchecked((byte)frame.MidX):X2}");
            if (flipY) text.AppendLine($".YPivot: ${unchecked((byte)frame.MidY):X2}");
            return text.ToString();

            void AppendField(string name, IEnumerable<int> values, int defaultValue)
            {
                int[] data = values.ToArray();
                if (data.Any(value => value != defaultValue))
                    text.Append('.').Append(name).Append(": ").AppendLine(Bytes(data));
            }
        }

        private string BuildDrawInfo(int start, int end)
        {
            var text = new StringBuilder();
            if (HasDynamicSections)
            {
                for (int i = start; i < end; i++)
                    text.Append("Frame_Pose").Append(i - start).AppendLine(":").AppendLine(drawings[i]);
                return text.ToString();
            }
            foreach (var group in drawings.Select((body, index) => (body, index)).GroupBy(pose => pose.body))
            {
                int[] ids = group.Select(pose => pose.index).ToArray();
                string selector = ids.Length == 1 ? ids[0].ToString(CultureInfo.InvariantCulture) :
                    ids[^1] - ids[0] + 1 == ids.Length ? $"{ids[0]}..{ids[^1]}" : $"[{string.Join(",", ids)}]";
                text.Append("Frame_Pose").Append(selector).AppendLine(":").AppendLine(group.Key);
            }
            return text.ToString();
        }

        public static (string Collision, string NonCollision) ResolveCallbacks(RectangleHitBox hitbox, string spriteFamily)
        {
            string collision = hitbox.OnPlayerCollision ?? (spriteFamily switch
            {
                "Normal" => "CheckBounce",
                "Cluster" => "CheckBounceCluster",
                _ => "Nothing"
            });
            return (collision, hitbox.OnPlayerNonCollision ?? (spriteFamily == "Normal" ? "CheckPlayerIsAbove" : "Nothing"));
        }

        private string BuildHitboxInfo(IDictionary<string, byte[]> files, bool useCallbacks, string spriteFamily)
        {
            var poses = new StringBuilder("HitboxesPerPose:\n");
            var definitions = new StringBuilder();
            var ids = new Dictionary<(int X, int Y, int W, int H, int? PivotX, int? PivotY, string Collision, string NonCollision), int>();
            var customCallbacks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < frames.Length; i++)
            {
                int? pivotX = flipX ? frames[i].MidX : null;
                int? pivotY = flipY ? frames[i].MidY : null;
                var entries = new List<int>();
                foreach (RectangleHitBox hitbox in frames[i].HitBoxes.OfType<RectangleHitBox>())
                {
                    if (hitbox.Width <= 0 || hitbox.Height <= 0 || hitbox.Width > ushort.MaxValue ||
                        hitbox.Height > ushort.MaxValue || hitbox.XOffset < short.MinValue || hitbox.XOffset > short.MaxValue ||
                        hitbox.YOffset < short.MinValue || hitbox.YOffset > short.MaxValue)
                        throw new InvalidDataException(Language.Ui("Invalid hitbox geometry in pose {0}.", i));
                    var (collision, nonCollision) = useCallbacks ? ResolveCallbacks(hitbox, spriteFamily) : (null, null);
                    var geometry = (hitbox.XOffset, hitbox.YOffset, hitbox.Width, hitbox.Height, pivotX, pivotY, collision, nonCollision);
                    if (!ids.TryGetValue(geometry, out int id))
                    {
                        id = ids.Count;
                        ids.Add(geometry, id);
                        definitions.AppendLine().AppendLine($"Hitbox{id}:");
                        definitions.AppendLine($"    .XOffset ${(ushort)hitbox.XOffset:X4}");
                        definitions.AppendLine($"    .YOffset ${(ushort)hitbox.YOffset:X4}");
                        definitions.AppendLine($"    .Width ${hitbox.Width:X4}");
                        definitions.AppendLine($"    .Height ${hitbox.Height:X4}");
                        if (pivotX is int x) definitions.AppendLine($"    .XPivot ${unchecked((ushort)x):X4}");
                        if (pivotY is int y) definitions.AppendLine($"    .YPivot ${unchecked((ushort)y):X4}");
                        if (useCallbacks)
                        {
                            AddCallback("OnPlayerCollision", collision);
                            AddCallback("OnPlayerNonCollision", nonCollision);
                        }
                    }
                    entries.Add(id);
                }
                poses.Append("    .Pose").Append(i);
                if (entries.Count > 0) poses.Append(' ').Append(string.Join(",", entries));
                poses.AppendLine();
            }
            return poses.Append(definitions).ToString();

            void AddCallback(string directive, string callback)
            {
                if (!RectangleHitBox.IsCallbackName(callback))
                    throw new InvalidDataException(Language.Ui("Invalid Hitman callback name: {0}", callback));
                string builtIn = RectangleHitBox.HitmanRoutines.FirstOrDefault(routine =>
                    string.Equals(routine, callback, StringComparison.OrdinalIgnoreCase));
                if (builtIn != null)
                {
                    bool cluster = builtIn.StartsWith("CheckBounceCluster", StringComparison.Ordinal);
                    bool normal = !cluster && (builtIn.StartsWith("CheckBounce", StringComparison.Ordinal) ||
                        builtIn == "CheckPlayerIsAbove" || builtIn.StartsWith("ItemCheck", StringComparison.Ordinal));
                    if (cluster && spriteFamily != "Cluster" || normal && spriteFamily != "Normal")
                        throw new InvalidDataException(Language.Ui("Hitman callback {0} is incompatible with {1} sprites.", builtIn, spriteFamily));
                    callback = builtIn;
                }
                else if (customCallbacks.TryGetValue(callback, out string existing))
                {
                    callback = existing;
                }
                else
                {
                    customCallbacks.Add(callback, callback);
                    files.Add(Path.Combine("Callbacks", callback + ".asm"), Encoding.UTF8.GetBytes(callback + ":\n    RTL\n"));
                }
                definitions.AppendLine($"    .{directive} {callback}");
            }
        }

        private static int GetTileCode(TileMask tile) => Convert.ToInt32(tile.Tile[1..], 16);

        private static int Offset(int value) => value is >= -128 and <= 127
            ? (byte)value : throw new InvalidDataException(Language.Ui("A drawing offset is outside the signed byte range."));

        private static string Bytes(IEnumerable<int> values) => string.Join(",", values.Select(value => $"${value:X2}"));
    }
}
