using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;

namespace SMWControlibBackend.Logic
{
    public sealed partial class SpriteResourceExport
    {
        private sealed record Graphic(int Id, byte[] Data, TileSP SourceBank, int SourceCode, bool FromPose);
        private sealed record PackedGraphics(Dictionary<Graphic, int> Codes, List<byte[]> Blocks, string Size, int Bytes);
        private sealed record DrawRun(int Section, int Offset);
        private sealed record Section(int GraphicsBase, int DrawBase, int BlockBase, int[] Variants, string Hash, string Storage);
        private Section[] sections;
        private DrawRun[][] drawPlans;
        private int[] fixedDrawOrder;

        public bool HasDynamicSections => sections != null;
        public bool HasExtraSections => sections?.Length > 1;
        public int SectionCount => sections?.Length ?? 1;
        public string SectionName(string prefix, int index) => HasExtraSections ? $"{prefix}Section{index}" : prefix;
        private string UploadLabel(int section) => DirectSectionUpload ? "PoseManagement" : $"LoadSection{section}";
        private bool DirectSectionUpload => sections?.Length == 1 && frames.Length < 256 &&
            !sections[0].Variants.Contains(-1);

        private static Graphic[][] ResolveGraphics(Frame[] frames, byte[] sp12, byte[] sp34)
        {
            var known = new Dictionary<string, Graphic>(StringComparer.Ordinal);
            var result = new Graphic[frames.Length][];
            for (int pose = 0; pose < frames.Length; pose++)
            {
                Frame frame = frames[pose];
                if (frame.Tiles.Count > 128)
                    throw new InvalidDataException($"Pose {pose} has more than 128 drawing tiles.");

                var tiles = new Graphic[frame.Tiles.Count];
                for (int i = 0; i < tiles.Length; i++)
                {
                    TileMask tile = frame.Tiles[i];
                    int code = GetTileCode(tile);
                    int cells = tile.Size == 16 ? 4 : 1;
                    bool fromPose = tile.SP == TileSP.SP23 && frame.Dynamic && !tile.UsesGlobalGraphics;
                    byte[] source = tile.SP == TileSP.SP01 ? sp12 : fromPose ? frame.GFX : sp34 ?? frame.GFX;
                    var data = new byte[cells * 32];
                    for (int cell = 0; cell < cells; cell++)
                    {
                        int sourceTile = code + cell % 2 + cell / 2 * 16;
                        if (source == null || (sourceTile + 1) * 32 > source.Length)
                            throw new InvalidDataException($"Pose {pose}, tile ${code:X2}: graphics are outside the selected source.");
                        Buffer.BlockCopy(source, sourceTile * 32, data, cell * 32, 32);
                    }

                    string key = fromPose ? Convert.ToHexString(data) : $"{tile.SP}:{code}:{cells}";
                    if (!known.TryGetValue(key, out Graphic graphic))
                    {
                        graphic = new Graphic(known.Count, data, tile.SP, code, fromPose);
                        known.Add(key, graphic);
                    }
                    tiles[i] = graphic;
                }
                result[pose] = tiles;
            }
            return result;
        }

        private static PackedGraphics PackGraphics(IEnumerable<Graphic> graphics)
        {
            Graphic[] ordered = graphics.OrderByDescending(graphic => graphic.Data.Length)
                .ThenBy(graphic => graphic.SourceBank).ThenBy(graphic => graphic.SourceCode).ThenBy(graphic => graphic.Id).ToArray();
            var codes = new Dictionary<Graphic, int>();
            var quarters = new Dictionary<string, int>(StringComparer.Ordinal);
            var blocks = new List<byte[]>();
            int small = 0, large = 0;
            foreach (Graphic graphic in ordered)
            {
                bool big = graphic.Data.Length == 128;
                if (!big && quarters.TryGetValue(Convert.ToHexString(graphic.Data), out int existing))
                {
                    codes.Add(graphic, existing);
                    continue;
                }

                int quarter = big ? 0 : small % 4;
                if (quarter == 0) blocks.Add(new byte[128]);
                int slot = blocks.Count - 1;
                int code = (slot / 8) * 32 + (slot % 8) * 2 + (quarter / 2) * 16 + quarter % 2;
                codes.Add(graphic, code);
                Buffer.BlockCopy(graphic.Data, 0, blocks[^1], quarter * 32, graphic.Data.Length);
                if (big)
                {
                    for (int cell = 0; cell < 4; cell++)
                        quarters.TryAdd(Convert.ToHexString(graphic.Data.AsSpan(cell * 32, 32)), code + cell % 2 + cell / 2 * 16);
                    large++;
                }
                else small++;
            }

            if (blocks.Count == 0) blocks.Add(new byte[128]);
            string[] suffixes = ["", "q", "h", "q3"];
            int bytes = Math.Max(32, large * 128 + small * 32);
            string size = (bytes / 128).ToString(CultureInfo.InvariantCulture) + suffixes[(bytes / 32) % 4];
            return new PackedGraphics(codes, blocks, size, bytes);
        }

        private bool TryBuildSections(Graphic[][] poses, string family, out string[] sectionDrawings, out string[] sectionSizes)
        {
            sectionDrawings = sectionSizes = null;
            string[] hashes = family switch
            {
                "Normal" => ["!LastPoseHashIndex", "!SpriteMiscTable13", "!SpriteMiscTable14", "!SpriteMiscTable15",
                    "!SpriteMiscTable16", "!SpriteMiscTable17"],
                "Cluster" => ["!LastPoseHashIndex", "!ClusterMiscTable2", "!ClusterMiscTable3", "!ClusterMiscTable4", "!ClusterMiscTable5", "!ClusterMiscTable6", "!ClusterMiscTable7", "!ClusterMiscTable8", "!ClusterMiscTable9"],
                "Extended" => ["!LastPoseHashIndex", "!ExtendedMiscTable2"],
                _ => []
            };
            if (hashes.Length < 2 || poses.Length < 2) return false;

            var groups = SeparateLegacySections(poses, out var aliases);
            if (groups.Count == 0) return false;

            // Use the original lead-section preference. DX/PIXI exposes a finite set
            // of per-slot bytes, so combine the tail only when that family needs it.
            int lead = Enumerable.Range(0, groups.Count)
                .OrderByDescending(index => groups[index].Count)
                .ThenByDescending(index => groups[index].Average(group => group.ByteCount)).First();
            var primary = groups[lead];
            groups.RemoveAt(lead);
            groups.Insert(0, primary);
            while (groups.Count > hashes.Length)
            {
                var extra = groups[^1];
                int first = 0, leastGrowth = int.MaxValue;
                for (int i = 0; i < groups.Count - 1; i++)
                {
                    int growth = SectionPayloadBytes(groups[i].Concat(extra)) - SectionPayloadBytes(groups[i]);
                    if (growth >= leastGrowth) continue;
                    (first, leastGrowth) = (i, growth);
                }
                groups[first].AddRange(extra);
                groups.RemoveAt(groups.Count - 1);
            }

            var sectionByGraphic = groups.SelectMany((section, index) =>
                section.SelectMany(group => group.Graphics.Select(graphic => (graphic, index))))
                .ToDictionary(entry => entry.graphic, entry => entry.index);
            foreach (var (small, big) in aliases) sectionByGraphic.Add(small, sectionByGraphic[big]);
            int[][] dependencies = GetDrawDependencies(poses, sectionByGraphic, groups.Count);
            var allDependencies = new int[groups.Count];
            foreach (int[] pose in dependencies)
                for (int i = 0; i < allDependencies.Length; i++) allDependencies[i] |= pose[i];
            int[] commonOrder = FindDrawOrder(allDependencies);
            int[][] drawingIndices = poses.Select((graphics, pose) =>
            {
                var indices = Enumerable.Range(0, graphics.Length);
                int[] order = commonOrder ?? FindDrawOrder(dependencies[pose]);
                return order == null ? indices.ToArray() :
                    indices.OrderBy(index => Array.IndexOf(order, sectionByGraphic[graphics[index]])).ToArray();
            }).ToArray();
            var coveredQuarters = aliases.ToLookup(pair => pair.Value, pair => pair.Key);
            var packed = new List<PackedGraphics>();
            var drawings = new List<string>();
            var plannedSections = new Section[groups.Count];
            var runs = poses.Select(_ => new List<(int Start, DrawRun Run)>()).ToArray();
            var residentBlocks = new int[poses.Length];
            int blockCount = 0;
            for (int section = 0; section < groups.Count; section++)
            {
                int graphicsBase = packed.Count;
                int blockBase = blockCount;
                int drawBase = drawings.Count;
                var offsets = new Dictionary<string, int>(StringComparer.Ordinal);
                var drawOffsets = new Dictionary<string, int>(StringComparer.Ordinal);
                int[] variants = new int[poses.Length];
                for (int pose = 0; pose < poses.Length; pose++)
                {
                    Graphic[] graphics = poses[pose];
                    Graphic[] members = groups[section].Where(group => group.Poses.Contains(pose))
                        .SelectMany(group => group.Graphics).Distinct().OrderBy(graphic => graphic.Id).ToArray();
                    if (members.Length == 0 && (section != 0 || poses.Length < 256))
                    {
                        variants[pose] = -1;
                        continue;
                    }

                    string key = string.Join(",", members.Select(graphic => graphic.Id));
                    if (!offsets.TryGetValue(key, out int offset))
                    {
                        if (offsets.Count == 256) return false;
                        var pack = PackGraphics(members.Concat(members.SelectMany(graphic => coveredQuarters[graphic])));
                        if (pack.Blocks.Count > 64) return false;
                        offset = offsets.Count;
                        offsets.Add(key, offset);
                        packed.Add(pack);
                        blockCount += pack.Blocks.Count;
                    }
                    variants[pose] = offset;
                    var variant = packed[graphicsBase + offset];
                    residentBlocks[pose] += variant.Blocks.Count;
                    int[] indices = drawingIndices[pose];
                    for (int start = 0; start < indices.Length;)
                    {
                        int end = start + 1;
                        int owner = sectionByGraphic[graphics[indices[start]]];
                        while (end < indices.Length && sectionByGraphic[graphics[indices[end]]] == owner) end++;
                        if (owner == section)
                        {
                            var run = indices.AsSpan(start, end - start).ToArray();
                            string draw = DrawPose(frames[pose], run.Select(index => frames[pose].Tiles[index]),
                                run.Select(index => variant.Codes[graphics[index]]).ToArray(),
                                multisection: true);
                            if (!drawOffsets.TryGetValue(draw, out int drawOffset))
                            {
                                if (drawOffsets.Count == 256) return false;
                                drawOffset = drawOffsets.Count;
                                drawOffsets.Add(draw, drawOffset);
                                drawings.Add(draw);
                            }
                            runs[pose].Add((start, new DrawRun(section, drawOffset)));
                        }
                        start = end;
                    }
                }
                if (offsets.Count == 256 && variants.Contains(-1)) return false;
                plannedSections[section] = new Section(graphicsBase, drawBase, blockBase, variants,
                    section == 0 ? hashes[0] : $"!Section{section}LastPoseHashIndex", hashes[section]);
            }

            // The ordinary upload path stays compact when every pose has its own graphics.
            if (groups.Count == 1 && packed.Count == poses.Length) return false;

            // Dynamic Xtreme exposes only one page of dynamic tile codes per allocation.
            if (residentBlocks.Any(count => count > 64)) return false;
            sections = plannedSections;
            drawPlans = runs.Select(pose => pose.OrderBy(run => run.Start).Select(run => run.Run).ToArray()).ToArray();
            fixedDrawOrder = commonOrder;
            sectionDrawings = drawings.ToArray();
            sectionSizes = packed.Select(pose => pose.Size).ToArray();
            GraphicsBytes = packed.Sum(pose => pose.Bytes);
            blocks.AddRange(packed.SelectMany(pose => pose.Blocks));
            return true;
        }

        private int[][] GetDrawDependencies(Graphic[][] poses, Dictionary<Graphic, int> sectionByGraphic, int count)
        {
            var dependencies = new int[poses.Length][];
            for (int pose = 0; pose < poses.Length; pose++)
            {
                var predecessors = dependencies[pose] = new int[count];
                var layers = new Dictionary<(int X, int Y), List<(int Section, int Color)>>();
                for (int i = 0; i < poses[pose].Length; i++)
                {
                    Graphic graphic = poses[pose][i];
                    TileMask tile = frames[pose].Tiles[i];
                    int section = sectionByGraphic[graphic];
                    int left = unchecked((sbyte)(tile.XDisp / tile.Zoom - 128));
                    int top = unchecked((sbyte)(tile.YDisp / tile.Zoom - 112));
                    for (int y = 0; y < tile.Size; y++)
                    for (int x = 0; x < tile.Size; x++)
                    {
                        int cell = x / 8 + y / 8 * 2;
                        int row = cell * 32 + y % 8 * 2;
                        int shift = 7 - x % 8;
                        int color = ((graphic.Data[row] >> shift) & 1) |
                            (((graphic.Data[row + 1] >> shift) & 1) << 1) |
                            (((graphic.Data[row + 16] >> shift) & 1) << 2) |
                            (((graphic.Data[row + 17] >> shift) & 1) << 3);
                        if (color == 0) continue;
                        var point = (left + (tile.FlipX ? tile.Size - 1 - x : x),
                            top + (tile.FlipY ? tile.Size - 1 - y : y));
                        if (!layers.TryGetValue(point, out var previous))
                            layers[point] = previous = new();
                        foreach (var (other, otherColor) in previous)
                            if (other != section && otherColor != color)
                                predecessors[section] |= 1 << other;
                        previous.Add((section, color));
                    }
                }
            }
            return dependencies;
        }

        private static int[] FindDrawOrder(int[] predecessors)
        {
            int count = predecessors.Length;
            var order = new int[count];
            int remaining = (1 << count) - 1;
            for (int i = 0; i < count; i++)
            {
                int section = 0;
                while (section < count &&
                    ((remaining & (1 << section)) == 0 || (predecessors[section] & remaining) != 0))
                    section++;
                if (section == count) return null;
                order[i] = section;
                remaining &= ~(1 << section);
            }
            return order;
        }

        private sealed record UsageGroup(List<Graphic> Graphics, HashSet<int> Poses)
        {
            public int ByteCount => Graphics.Sum(graphic => graphic.Data.Length);
            public int SmallCount => Graphics.Count(graphic => graphic.Data.Length == 32);
        }

        private static string PoseKey(IEnumerable<int> poses) => string.Join(",", poses.Order());

        private static int SectionPayloadBytes(IEnumerable<UsageGroup> section)
        {
            return section.SelectMany(group => group.Poses.Select(pose => (pose, group.Graphics)))
                .GroupBy(entry => entry.pose)
                .Select(pose => pose.SelectMany(entry => entry.Graphics).Distinct().OrderBy(graphic => graphic.Id).ToArray())
                .DistinctBy(variant => string.Join(",", variant.Select(graphic => graphic.Id)))
                .Sum(variant => PackGraphics(variant).Bytes);
        }

        // Port of GetDynamicSections in GraphicTablesSeparator. Keep its candidate
        // ordering and scores so existing sprites retain their section layout.
        private static List<List<UsageGroup>> SeparateLegacySections(Graphic[][] poses, out Dictionary<Graphic, Graphic> aliases)
        {
            var uses = poses.SelectMany((pose, index) => pose.Distinct().Select(graphic => (graphic, index)))
                .GroupBy(entry => entry.graphic)
                .ToDictionary(group => group.Key, group => group.Select(entry => entry.index).ToHashSet());

            aliases = new Dictionary<Graphic, Graphic>();
            Graphic[] big = uses.Keys.Where(graphic => graphic.Data.Length == 128).ToArray();
            foreach (Graphic small in uses.Keys.Where(graphic => graphic.Data.Length == 32).ToArray())
            {
                foreach (Graphic parent in big)
                {
                    if (small.SourceBank != parent.SourceBank || small.FromPose != parent.FromPose) continue;
                    int delta = small.SourceCode - parent.SourceCode;
                    int quarter = delta switch { 0 => 0, 1 => 1, 16 => 2, 17 => 3, _ => -1 };
                    if (quarter < 0 || !parent.Data.AsSpan(quarter * 32, 32).SequenceEqual(small.Data)) continue;
                    uses[parent].UnionWith(uses[small]);
                    uses.Remove(small);
                    aliases.Add(small, parent);
                    break;
                }
            }

            var remaining = uses.GroupBy(pair => PoseKey(pair.Value))
                .ToDictionary(group => group.Key,
                    group => new UsageGroup(group.Select(pair => pair.Key).ToList(), group.First().Value));
            FillLegacyPartialBlocks(remaining);

            var sections = new List<List<UsageGroup>>();
            while (remaining.Count > 0)
            {
                // The original updates the threshold with the serialized pose key's
                // length after finding a group with fewer tiles.
                int threshold = int.MaxValue;
                string seed = null;
                foreach (var (key, group) in remaining)
                {
                    if (group.Graphics.Count >= threshold) continue;
                    seed = key;
                    threshold = key.Length;
                }

                UsageGroup target = remaining[seed];
                remaining.Remove(seed);
                var section = new List<UsageGroup> { target };
                var active = new HashSet<int>(target.Poses);
                while (true)
                {
                    string best = null;
                    int bestDelta = int.MaxValue;
                    int bestPoseCount = int.MinValue;
                    foreach (var (key, candidate) in remaining)
                    {
                        if (active.Overlaps(candidate.Poses)) continue;
                        int delta = Math.Abs(target.ByteCount - candidate.ByteCount);
                        if (delta > bestDelta || delta == target.ByteCount && candidate.Poses.Count < bestPoseCount) continue;
                        best = key;
                        bestDelta = delta;
                        bestPoseCount = candidate.Poses.Count;
                    }

                    if (best == null) break;
                    UsageGroup addition = remaining[best];
                    active.UnionWith(addition.Poses);
                    section.Add(addition);
                    remaining.Remove(best);
                }
                sections.Add(section.OrderBy(group => group.Poses.Min()).ToList());
            }
            return sections;
        }

        private static void FillLegacyPartialBlocks(Dictionary<string, UsageGroup> groups)
        {
            var available = groups.Keys.Where(key => groups[key].SmallCount is > 0 and < 4)
                .OrderByDescending(key => 4 - groups[key].SmallCount % 4).ToList();
            var candidates = available.Where(key => groups[key].Graphics.Count == groups[key].SmallCount)
                .OrderByDescending(key => groups[key].Graphics.Count).ToList();

            while (candidates.Count > 0 && available.Count > 0)
            {
                string key = candidates[0];
                candidates.RemoveAt(0);
                if (!groups.TryGetValue(key, out var source)) continue;
                string best = null;
                int bestFill = int.MinValue;
                int bestPoseCount = int.MinValue;
                bool bestExtendsUsage = false;
                foreach (string option in available)
                {
                    if (option == key || !groups.TryGetValue(option, out var target)) continue;
                    int fill = target.SmallCount % 4 + source.Graphics.Count;
                    if (fill > 4) continue;
                    bool extendsUsage = !source.Poses.IsSubsetOf(target.Poses);
                    if (fill <= bestFill && (fill != bestFill || target.Poses.Count <= bestPoseCount)
                        && (!bestExtendsUsage || extendsUsage)) continue;
                    best = option;
                    bestFill = fill;
                    bestPoseCount = target.Poses.Count;
                    bestExtendsUsage = extendsUsage;
                }
                if (best == null) continue;

                UsageGroup destination = groups[best];
                destination.Graphics.AddRange(source.Graphics);
                available.RemoveAll(item => item == key);
                groups.Remove(key);

                if (bestExtendsUsage)
                {
                    available.RemoveAll(item => item == best);
                    candidates.RemoveAll(item => item == best);
                    groups.Remove(best);
                    var combined = new HashSet<int>(destination.Poses);
                    combined.UnionWith(source.Poses);
                    string combinedKey = PoseKey(combined);
                    if (groups.TryGetValue(combinedKey, out var existing))
                        existing.Graphics.AddRange(destination.Graphics);
                    else
                        groups.Add(combinedKey, new UsageGroup(destination.Graphics, combined));
                    if (groups[combinedKey].SmallCount % 4 != 0)
                    {
                        if (!available.Contains(combinedKey)) available.Add(combinedKey);
                        if (!candidates.Contains(combinedKey)) candidates.Add(combinedKey);
                    }
                }
                else if (destination.SmallCount % 4 == 0)
                {
                    available.RemoveAll(item => item == best);
                    candidates.RemoveAll(item => item == best);
                }

                available = available.OrderByDescending(item => 4 - groups[item].SmallCount % 4).ToList();
            }
        }

        public void AppendSectionInvalidation(StringBuilder asm)
        {
            foreach (var section in sections.Skip(1))
                asm.AppendLine($"    STA {section.Hash},x");
        }

        public void AppendSectionDefines(StringBuilder asm)
        {
            foreach (var section in sections.Skip(1))
                asm.AppendLine($"{section.Hash} = {section.Storage}");
            if (sections.Length > 1) asm.AppendLine();
        }

        public void AppendDynamicSectionAsm(StringBuilder asm, string dxName, string family)
        {
            // The standard upload uses $FF as its initial pose sentinel.
            bool standardUpload = frames.Length < 256;
            if (!DirectSectionUpload) AppendSectionManagement(asm, standardUpload);

            for (int index = 0; index < sections.Length; index++)
            {
                var section = sections[index];
                string baseId = $"!DynamicPoseID{SectionName(dxName, index)}000";
                asm.AppendLine($"\n{UploadLabel(index)}:");
                bool mapped = HasGraphicsMapper(section);
                bool constant = section.Variants.All(variant => variant == 0);
                bool primary = index == 0 && standardUpload;
                if (constant || primary && !mapped)
                    asm.AppendLine($"    REP #$20\n    LDA.w #{baseId}");
                else
                {
                    asm.AppendLine("    LDA !PoseIndex,x");
                    if (mapped) asm.AppendLine("    TAY\n    LDA .Mapper,y");
                    if (section.Variants.Contains(-1))
                    {
                        asm.AppendLine($"    CMP #$FF\n    BNE +\n    STA {section.Hash},x");
                        if (primary)
                            asm.AppendLine("""
                                    LDA DX_Timer
                                    STA !SafeFrameLowByte,x
                                    LDA DX_Timer+1
                                    STA !SafeFrameHighByte,x
                                    LDA !PoseIndex,x
                                    STA !LastPoseIndex,x
                                """);
                        asm.AppendLine("    SEC\nRTS\n+");
                    }
                    asm.AppendLine($"    REP #$21\n    AND #$00FF\n    ADC #{baseId}");
                }
                if (primary)
                {
                    if (!constant && !mapped) asm.AppendLine("    !Upload");
                    else if (family == "Extended") asm.AppendLine("    %StandardSpriteUpload(1, \"Extended\")");
                    else asm.AppendLine("    !UploadWithoutPoseOffset");
                    if (!constant && !mapped || family != "Extended") asm.AppendLine("RTS");
                }
                else
                {
                    string safeLow = standardUpload ? "$02" : "!SafeFrameLowByte,x";
                    string safeHigh = standardUpload ? "$03" : "!SafeFrameHighByte,x";
                    asm.AppendLine($"    %Upload(2, 0, 0, 0, 1, \"{safeLow}\", \"{safeHigh}\", \"!PoseIndex,x\", \"!LastPoseIndex,x\", \"{section.Hash},x\", $00, $00, $00)");
                }
                if (mapped) AppendByteTable(asm, ".Mapper", section.Variants);
            }

            AppendDrawDispatch(asm, dxName, family);
        }

        private const string DrawProperties = "    STZ !PropParam\n    LDA #$02\n    STA !MaxTilePriorityParam";

        private void AppendSectionDraw(StringBuilder asm, string dxName, string family, int section)
        {
            asm.AppendLine($"""

                    REP #$21
                    AND #$00FF
                    ADC #!PoseID{SectionName(dxName, section)}_Frame0
                """);
            if (section == 0)
                asm.AppendLine("    !DXDraw\nRTS");
            else
                asm.AppendLine($"    %Draw(0, 1, \"{sections[section].Hash},x\", \"!LastFlip,x\", \"!Palette,x\", \"!{family}XLow,x\", \"!{family}XHigh,x\", \"!{family}YLow,x\", \"!{family}YHigh,x\")");
        }

        private static bool HasGraphicsMapper(Section section) =>
            section.Variants.Any(variant => variant != 0) &&
            section.Variants.Where((variant, pose) => variant != pose).Any();

        private void AppendDrawDispatch(StringBuilder asm, string dxName, string family)
        {
            bool twoSectionOrder = fixedDrawOrder == null && sections.Length == 2 &&
                drawPlans.All(runs => runs.Length < 2 || runs.Length == 2 && runs[0].Section != runs[1].Section);
            if (fixedDrawOrder != null || twoSectionOrder)
            {
                var tables = (fixedDrawOrder ?? new[] { 0, 1 }).Select(section => (Section: section,
                    Offsets: drawPlans.Select(runs => runs.FirstOrDefault(run => run.Section == section)?.Offset ?? -1).ToArray()))
                    .Where(table => table.Offsets.Any(offset => offset >= 0)).ToArray();
                if (tables.All(table => !table.Offsets.Contains(-1) || !table.Offsets.Contains(255)))
                {
                    asm.AppendLine("\nDraw:");
                    if (twoSectionOrder)
                    {
                        asm.AppendLine("""
                                LDA !LastPoseIndex,x
                                TAY
                                LDA ReverseSections,y
                                BNE .Reverse
                                JSR DrawSection0ForPose
                                JSR DrawSection1ForPose
                            RTS
                            .Reverse
                                JSR DrawSection1ForPose
                                JSR DrawSection0ForPose
                            RTS
                            """);
                        AppendByteTable(asm, "ReverseSections",
                            drawPlans.Select(runs => runs.Length == 2 && runs[0].Section == 1 ? 1 : 0).ToArray());
                    }
                    if (!twoSectionOrder && sections.Length > 1)
                    {
                        foreach (var (section, _) in tables)
                            asm.AppendLine($"    JSR DrawSection{section}ForPose");
                        asm.AppendLine("RTS");
                    }
                    foreach (var (section, offsets) in tables)
                    {
                        if (sections.Length > 1) asm.AppendLine($"\nDrawSection{section}ForPose:");
                        asm.AppendLine(DrawProperties).AppendLine();
                        bool constant = offsets.All(offset => offset == offsets[0]);
                        bool identity = !offsets.Where((offset, pose) => offset != pose).Any();
                        bool reuse = HasGraphicsMapper(sections[section]) && offsets.SequenceEqual(sections[section].Variants);
                        if (constant)
                            asm.AppendLine($"    LDA.b #${offsets[0]:X2}");
                        else
                        {
                            asm.AppendLine("    LDA !LastPoseIndex,x");
                            if (!identity)
                                asm.AppendLine($"    TAY\n    LDA {(reuse ? $"{UploadLabel(section)}_Mapper" : ".Mapper")},y");
                        }
                        if (offsets.Contains(-1)) asm.AppendLine("    CMP #$FF\n    BNE +\nRTS\n+");
                        AppendSectionDraw(asm, dxName, family, section);
                        if (!constant && !identity && !reuse) AppendByteTable(asm, ".Mapper", offsets);
                    }
                    return;
                }
            }

            var groups = drawPlans.Select((runs, pose) => (runs, pose))
                .GroupBy(plan => string.Join(",", plan.runs.Select(run => run.Section))).ToArray();
            if (groups.Length == 1)
                asm.AppendLine("\nDraw:");
            else
            {
                asm.AppendLine("\nDraw:\n    LDA !LastPoseIndex,x\n    TAY\n    REP #$30\n    LDA DrawOrderByPose,y\n    AND.w #$00FF\n    ASL A\n    TAX\n    SEP #$20\n    JMP (DrawOrderPointers,x)");
                var orders = new int[drawPlans.Length];
                for (int i = 0; i < groups.Length; i++)
                    foreach (var plan in groups[i]) orders[plan.pose] = i;
                // The dispatcher reads a word and masks off the next byte.
                AppendByteTable(asm, "DrawOrderByPose", orders);
                asm.AppendLine("\nDrawOrderPointers:");
                asm.AppendLine("    dw " + string.Join(",", Enumerable.Range(0, groups.Length).Select(i => $"DrawOrder{i}")));
            }

            for (int order = 0; order < groups.Length; order++)
            {
                var group = groups[order].ToArray();
                DrawRun[] runs = group[0].runs;
                if (groups.Length > 1)
                    asm.AppendLine($"\nDrawOrder{order}:\n    SEP #$10\n    LDX !SpriteIndex");

                var tables = new List<(string Label, int[] Offsets)>();
                var calls = new List<string>();
                for (int run = 0; run < runs.Length; run++)
                {
                    int offset = runs[run].Offset;
                    string load;
                    if (group.All(plan => plan.runs[run].Offset == offset))
                        load = $"    LDA.b #${offset:X2}";
                    else
                    {
                        string label = $"DrawOrder{order}Offsets{run}";
                        int[] offsets = new int[drawPlans.Length];
                        foreach (var plan in group) offsets[plan.pose] = plan.runs[run].Offset;
                        tables.Add((label, offsets));
                        load = $"    LDA !LastPoseIndex,x\n    TAY\n    LDA {label},y";
                    }
                    calls.Add($"{load}\n    JSR DrawSection{runs[run].Section}");
                }
                foreach (string call in calls) asm.AppendLine(call);
                asm.AppendLine("RTS");
                foreach (var table in tables) AppendByteTable(asm, table.Label, table.Offsets);
            }

            for (int section = 0; section < sections.Length; section++)
            {
                asm.AppendLine($"\nDrawSection{section}:\n    PHA").AppendLine(DrawProperties).AppendLine("    PLA");
                AppendSectionDraw(asm, dxName, family, section);
            }
        }

        private void AppendSectionManagement(StringBuilder asm, bool standardUpload)
        {
            // Pose $FF is a valid index in a full 256-pose project.
            string validity = frames.Length < 256 ? "!LastPoseIndex" : "!LastPoseHashIndex";
            string forcePrepare = frames.Length == 256
                ? "    LDA !LastPoseHashIndex,x\n    CMP #$FF\n    BEQ .Prepare\n" : "";
            asm.AppendLine($"""

                PoseManagement:
                    %DXAllowedGamemode()
                    BEQ .UseLast

                    LDA DX_Timer
                    CMP !SafeFrameLowByte,x
                    BNE .CheckPose
                    LDA DX_Timer+1
                    CMP !SafeFrameHighByte,x
                    BEQ .UseLast

                .CheckPose
                {forcePrepare}    LDA !PoseIndex,x
                    CMP !LastPoseIndex,x
                    BNE .Prepare

                .UseLast
                    LDA {validity},x
                    CMP #$FF
                    BNE +
                    CLC
                RTS
                +
                    LDA !PoseIndex,x
                    CMP !LastPoseIndex,x
                    BNE +
                    LDA !GlobalFlip,x
                    EOR !LocalFlip,x
                    STA !LastFlip,x
                +
                    SEC
                RTS
                """);

            // Count instruction sizes conservatively where a RAM alias can assemble long.
            // Each request is a three-byte JSR, so no macro expansion is crossed here.
            var flow = new SectionBranches();
            flow.Label(".UseLast");
            flow.Size(4 + 2 + 2 + 1 + 1 + 4 + 4 + 2 + 4 + 4 + 4 + 1 + 1);
            flow.Line(".Prepare", 0);
            if (!standardUpload)
            {
                flow.Line("    LDA DX_Timer", 4);
                flow.Line("    STA !SafeFrameLowByte,x", 4);
                flow.Line("    LDA DX_Timer+1", 4);
                flow.Line("    STA !SafeFrameHighByte,x", 4);
            }

            bool savePose = standardUpload && sections.Length > 1;
            if (savePose)
            {
                flow.Line("    LDA !LastPoseIndex,x", 4);
                flow.Line("    PHA", 1);
                flow.Line("    LDA !LastFlip,x", 4);
                flow.Line("    PHA", 1);
            }

            for (int section = 0; section < sections.Length; section++)
            {
                flow.Line($"    LDA {sections[section].Hash},x", 4);
                flow.Line("    PHA", 1);
                flow.Line($"    JSR LoadSection{section}", 3);
                flow.Failure($".Restore{section}");
            }

            int stackBytes = sections.Length + (savePose ? 2 : 0);
            if (stackBytes <= 3)
                for (int i = 0; i < stackBytes; i++) flow.Line("    PLA", 1);
            else
            {
                flow.Line("    REP #$21", 2);
                flow.Line("    TSC", 1);
                flow.Line($"    ADC #${stackBytes:X4}", 3);
                flow.Line("    TCS", 1);
                flow.Line("    SEP #$20", 2);
            }
            if (!standardUpload)
            {
                flow.Line("    LDA !PoseIndex,x", 4);
                flow.Line("    STA !LastPoseIndex,x", 4);
            }
            flow.Jump(".UseLast");

            for (int i = sections.Length - 1; i >= 0; i--)
            {
                flow.Label($".Restore{i}");
                flow.Line($".Restore{i}", 0);
                flow.Line("    PLA", 1);
                flow.Line($"    STA {sections[i].Hash},x", 4);
            }
            if (savePose)
            {
                flow.Line("    PLA", 1);
                flow.Line("    STA !LastFlip,x", 4);
                flow.Line("    PLA", 1);
                flow.Line("    STA !LastPoseIndex,x", 4);
            }
            flow.Jump(".UseLast");
            flow.Write(asm);
        }

        private sealed class SectionBranches
        {
            private sealed record Item(string Text, int Size, string Target = null, bool Conditional = false)
            {
                public bool Short { get; set; }
                public int Length => Short ? 2 : Size;
            }

            private readonly List<Item> instructions = new();
            private readonly Dictionary<string, int> labels = new();
            public void Line(string text, int size) => instructions.Add(new Item(text, size));
            public void Size(int size) => Line(null, size);
            public void Label(string label) => labels.Add(label, instructions.Count);
            public void Jump(string target) => instructions.Add(new Item(null, 3, target));
            public void Failure(string target) => instructions.Add(new Item(null, 5, target, true));

            public void Write(StringBuilder asm)
            {
                bool changed;
                do
                {
                    changed = false;
                    for (int i = 0; i < instructions.Count; i++)
                    {
                        var jump = instructions[i];
                        if (jump.Target == null || jump.Short) continue;
                        int target = labels[jump.Target];
                        int distance = target > i
                            ? instructions.Skip(i + 1).Take(target - i - 1).Sum(item => item.Length)
                            : -2 - instructions.Skip(target).Take(i - target).Sum(item => item.Length);
                        if (distance is < -128 or > 127) continue;
                        jump.Short = changed = true;
                    }
                } while (changed);

                foreach (var item in instructions)
                {
                    if (item.Text != null) asm.AppendLine(item.Text);
                    else if (item.Target == null) continue;
                    else if (item.Conditional)
                    {
                        if (item.Short) asm.AppendLine($"    BCC {item.Target}");
                        else asm.AppendLine($"    BCS +\n    JMP {item.Target}\n+");
                    }
                    else asm.AppendLine($"    {(item.Short ? "BRA" : "JMP")} {item.Target}");
                }
            }
        }

        private static void AppendByteTable(StringBuilder asm, string label, int[] values)
        {
            asm.AppendLine($"\n{label}:");
            foreach (int[] row in values.Chunk(16))
                asm.AppendLine("    db " + string.Join(",", row.Select(value => $"${unchecked((byte)value):X2}")));
        }
    }
}
