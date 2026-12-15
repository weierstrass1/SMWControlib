using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using DynamicXtremeLibrary.Infos;
using DynamicXtremeLibrary.Readers;
using HitmanFormatReader;
using LogRegister;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Interaction;

namespace SMWControlibBackend.Logic
{
    public sealed class SpriteFolderImport
    {
        private const int BankSize = 4096;
        private const int PageSize = 8192;
        private static readonly Regex IndexedPose = new(@"^(?:Frame|Pose)([0-9]+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex HitmanPropertiesDirective = new(
            """^\s*;#inchmprop\s+"(?<path>[^"]+)"\s*(?:;.*)?$""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly DrawInfo[] draws;
        private readonly HitboxInfo hitboxes;
        private readonly byte[][] dynamicPages;
        private readonly byte[][] banks = new byte[4][];
        private readonly int[] requiredBanks;
        private readonly byte[] palette;
        private readonly byte[] dynamicPalette;
        private readonly JsonObject pixi;
        private readonly HitmanSpriteProperty[] hitmanProperties;

        public string Name { get; }
        public bool IsDynamic => dynamicPages != null;
        public string Warning { get; }
        public IEnumerable<int> MissingGraphicsBanks => requiredBanks.Where(bank => banks[bank - 1] == null);

        private SpriteFolderImport(string path, string[] files, DrawInfo[] draws, HitboxInfo hitboxes,
            byte[][] dynamicPages, byte[] dynamicPalette, JsonObject pixi, HitmanSpriteProperty[] hitmanProperties,
            string warning)
        {
            Name = Path.GetFileNameWithoutExtension(path);
            this.draws = draws;
            this.hitboxes = hitboxes;
            this.dynamicPages = dynamicPages;
            this.dynamicPalette = dynamicPalette;
            this.pixi = pixi;
            this.hitmanProperties = hitmanProperties;
            Warning = warning;
            requiredBanks = IsDynamic ? [] : draws.SelectMany(draw => Enumerable.Range(0, TileCount(draw))
                .SelectMany(index => RequiredBanks(draw, index))).Distinct().Order().ToArray();
            foreach (int bank in requiredBanks)
            {
                string[] candidates = NamedFiles(files, $"{Name}SP{bank}.bin");
                if (candidates.Length == 1)
                    SetGraphicsBank(bank, candidates[0]);
            }

            string[] palettes = NamedFiles(files, Name + ".pal");
            if (palettes.Length == 0) palettes = NamedFiles(files, Name + "Palette.pal");
            if (palettes.Length == 1)
            {
                palette = File.ReadAllBytes(palettes[0]);
                if (palette.Length != 768)
                    throw new InvalidDataException(Language.Ui("Palette {0} does not have 256 RGB colors.", Path.GetFileName(palettes[0])));
            }
        }

        public static SpriteFolderImport Read(string directory)
        {
            string[] files = Directory.GetFiles(directory, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
                IgnoreInaccessible = false
            });
            string drawPath = FindResource(files, ".drawinfo", required: true);
            string name = Path.GetFileNameWithoutExtension(drawPath);
            string dynamicPath = FindResource(files, ".dynamicinfo");
            string hitboxPath = FindResource(files, ".hitboxinfo") ?? FindSharedHitbox(directory, name);
            var logs = new LogRegisterSystem();
            var reader = new ReadInfo(logs);
            var draws = reader.ReadDrawInfo(drawPath, 0, out bool valid);
            if (!valid || draws.Length == 0 || !draws.All(draw => draw.Validate(logs)))
                throw new InvalidDataException(ReaderError(drawPath, logs));
            if (draws.Length > 256)
                throw new InvalidDataException(Language.Ui("The editor supports up to 256 poses."));
            if (draws.Select(draw => draw.ContextName).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any())
                throw new InvalidDataException(Language.Ui("DrawInfo contains more than one drawing context."));
            draws = OrderPoses(draws);

            bool dynamic = draws[0].IsDynamic;
            if (draws.Any(draw => draw.IsDynamic != dynamic))
                throw new InvalidDataException(Language.Ui("DrawInfo mixes static and dynamic poses."));
            if (dynamic != (dynamicPath != null))
                throw new InvalidDataException(dynamic ? Language.Ui("DynamicInfo is missing for dynamic poses.")
                    : Language.Ui("DrawInfo is static but the folder contains a DynamicInfo file."));

            byte[] previewPalette = null;
            byte[][] pages = dynamic ? ReadDynamicPages(reader, logs, dynamicPath, draws, out previewPalette) : null;
            HitboxInfo hitboxes = hitboxPath == null ? null
                : HitboxInfoReader.ReadHitboxInfo(File.ReadAllText(hitboxPath), hitboxPath);
            string warning = null;
            if (hitboxes != null && hitboxes.PosesHitboxes.Count != draws.Length)
            {
                warning = Language.Ui("HitboxInfo was skipped because the pose counts differ ({0} hitbox poses and {1} drawing poses).", hitboxes.PosesHitboxes.Count, draws.Length);
                hitboxes = null;
            }

            JsonObject pixi = null;
            try
            {
                // JSON takes precedence because CFG cannot store Lunar Magic metadata.
                string config = FindPixiConfig(files, name, new DirectoryInfo(directory).Name);
                if (config != null) pixi = PixiSpriteConfig.Read(config);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or OverflowException or JsonException)
            {
                string configWarning = Language.Ui("Could not load PIXI settings. {0}", ex.Message);
                warning = warning == null ? configWarning : warning + Environment.NewLine + configWarning;
            }

            HitmanSpriteProperty[] hitmanProperties = null;
            try
            {
                string filename = FindHitmanProperties(directory, files, name);
                if (filename != null)
                    hitmanProperties = ReadHitmanProperties(filename);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or JsonException)
            {
                string configWarning = Language.Ui("Could not load Hitman properties. {0}", ex.Message);
                warning = warning == null ? configWarning : warning + Environment.NewLine + configWarning;
            }

            return new SpriteFolderImport(drawPath, files, draws, hitboxes, pages, previewPalette, pixi, hitmanProperties, warning);
        }

        private static string FindHitmanProperties(string directory, string[] files, string name)
        {
            string[] names = [name, new DirectoryInfo(directory).Name];
            foreach (string candidate in names.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string[] assembly = NamedFiles(files, candidate + ".asm");
                if (assembly.Length != 1) continue;
                var linked = File.ReadLines(assembly[0]).Select(line => HitmanPropertiesDirective.Match(line))
                    .Where(match => match.Success).ToArray();
                if (linked.Length > 1)
                    throw new InvalidDataException(Language.Ui("Multiple ;#inchmprop directives in {0}.", Path.GetFileName(assembly[0])));
                if (linked.Length == 0) continue;
                string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(assembly[0]), linked[0].Groups["path"].Value));
                if (!Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
                    throw new InvalidDataException(Language.Ui("Hitman JSON referenced by ;#inchmprop in {0} was not found.", Path.GetFileName(assembly[0])));
                return path;
            }

            foreach (string candidate in names.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string[] local = NamedFiles(files, candidate + ".hitman.json");
                if (local.Length > 1)
                    throw new InvalidDataException(Language.Ui("Multiple {0}.hitman.json files found.", candidate));
                if (local.Length == 1) return local[0];
            }

            for (DirectoryInfo parent = new(directory); parent != null; parent = parent.Parent)
                foreach (string candidate in names.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    string shared = Path.Combine(parent.FullName, "HitmanTool", "CustomProperties", "PerSprite", candidate + ".json");
                    if (File.Exists(shared)) return shared;
                }
            return null;
        }

        private static HitmanSpriteProperty[] ReadHitmanProperties(string path)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                !json.RootElement.TryGetProperty("Properties", out JsonElement entries) || entries.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException(Language.Ui("{0} does not contain a Hitman property list.", Path.GetFileName(path)));

            var properties = new List<HitmanSpriteProperty>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonElement entry in entries.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object ||
                    !entry.TryGetProperty("PropertyName", out JsonElement property) || property.ValueKind != JsonValueKind.String ||
                    !entry.TryGetProperty("Value", out JsonElement value) || value.ValueKind != JsonValueKind.String ||
                    !byte.TryParse(value.GetString(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte hex))
                    throw new InvalidDataException(Language.Ui("{0} contains a property with an invalid name or hexadecimal byte.", Path.GetFileName(path)));
                string name = property.GetString();
                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                    throw new InvalidDataException(Language.Ui("{0} contains an empty or duplicate property.", Path.GetFileName(path)));
                properties.Add(new HitmanSpriteProperty { PropertyName = name, Value = hex.ToString("X2", CultureInfo.InvariantCulture) });
            }
            return properties.ToArray();
        }

        private static string FindSharedHitbox(string directory, string name)
        {
            for (DirectoryInfo parent = new(directory); parent != null; parent = parent.Parent)
            {
                string candidate = Path.Combine(parent.FullName, "HitmanTool", "HitboxInfo", name + ".hitboxinfo");
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static string FindPixiConfig(string[] files, string name, string folderName)
        {
            foreach (string extension in new[] { ".json", ".cfg" })
                foreach (string candidate in new[] { name, folderName }.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    string[] matches = NamedFiles(files, candidate + extension);
                    if (matches.Length > 1)
                        throw new InvalidDataException(Language.Ui("Multiple {0}{1} files found.", candidate, extension));
                    if (matches.Length == 1) return matches[0];
                }
            return null;
        }

        private static string FindResource(IEnumerable<string> files, string extension, bool required = false)
        {
            string[] matches = files.Where(file => string.Equals(Path.GetExtension(file), extension, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length > 1)
                throw new InvalidDataException(Language.Ui("Multiple {0} files found.", extension));
            if (matches.Length == 0 && required)
                throw new InvalidDataException(Language.Ui("Missing file {0}.", extension));
            return matches.SingleOrDefault();
        }

        private static string[] NamedFiles(IEnumerable<string> files, string name) =>
            files.Where(file => string.Equals(Path.GetFileName(file), name, StringComparison.OrdinalIgnoreCase)).ToArray();

        private static string ReaderError(string path, LogRegisterSystem logs)
        {
            var last = logs.GetRegisters().LastOrDefault();
            string detail = last == null ? "" : string.Join(" · ", last.Parameters.Values);
            return $"Dynamic Xtreme no pudo leer {Path.GetFileName(path)}." +
                (string.IsNullOrWhiteSpace(detail) ? "" : $" {detail}");
        }

        private static DrawInfo[] OrderPoses(DrawInfo[] draws)
        {
            var indices = draws.Select(pose => IndexedPose.Match(pose.Name)).ToArray();
            if (indices.Any(match => !match.Success)) return draws;
            var ordered = draws.Zip(indices, (pose, index) => (Pose: pose, Index: int.Parse(index.Groups[1].Value)))
                .OrderBy(item => item.Index).ToArray();
            if (ordered.Where((item, index) => item.Index != index).Any())
                throw new InvalidDataException(Language.Ui("DrawInfo indices must be consecutive starting at pose 0."));
            return ordered.Select(item => item.Pose).ToArray();
        }

        private static byte[][] ReadDynamicPages(ReadInfo reader, LogRegisterSystem logs, string path, DrawInfo[] draws,
            out byte[] palette)
        {
            var temporary = Directory.CreateTempSubdirectory("dyxen-import-");
            try
            {
                string folder = Path.GetDirectoryName(path);
                var info = reader.ReadDynamicInfo(path, folder, temporary.FullName, out bool valid);
                if (!valid || info == null || !info.Validate(folder, logs))
                    throw new InvalidDataException(ReaderError(path, logs));
                if (info.PoseLength != draws.Length)
                    throw new InvalidDataException(Language.Ui("DrawInfo has {0} poses and DynamicInfo has {1}.", draws.Length, info.PoseLength));

                var graphics = info.GetPosesData(0);
                if (graphics.Count != draws.Length)
                    throw new InvalidDataException(Language.Ui("The graphics resource count does not match the DrawInfo poses."));

                var lastRows = info.GetLastRow();
                var pages = new byte[draws.Length][];
                for (int pose = 0; pose < pages.Length; pose++)
                {
                    var packed = graphics[pose].Data;
                    int first = info.PosesChunksSizes[pose * 2] * 32;
                    int second = info.PosesChunksSizes[pose * 2 + 1] * 32;
                    // DX's second-line offset is expressed in VRAM words.
                    int bottom = lastRows[pose] * 2;
                    if (first + second != packed.Length || first > PageSize ||
                        second > 0 && (bottom < first || bottom + second > PageSize))
                        throw new InvalidDataException(Language.Ui("Graphics for pose {0} do not fit on a Dyxen page.", pose));

                    var page = new byte[PageSize];
                    packed.AsSpan(0, first).CopyTo(page);
                    if (second > 0) packed.AsSpan(first, second).CopyTo(page.AsSpan(bottom));
                    for (int index = 0; index < TileCount(draws[pose]); index++)
                        foreach (int code in TileCells(draws[pose], index))
                        {
                            int address = code * 32;
                            if (address >= first && (second == 0 || address < bottom || address >= bottom + second))
                                throw new InvalidDataException(Language.Ui("Pose {0} uses tile ${1:X2} without graphics in DynamicInfo.", pose, code));
                        }
                    pages[pose] = page;
                }
                palette = DynamicInfo.GetPaletteData([info]).FirstOrDefault()?.Data;
                return pages;
            }
            finally
            {
                temporary.Delete(recursive: true);
            }
        }

        private static int TileCount(DrawInfo pose) => pose.Tiles is { Length: 0 } &&
            pose.Properties is { Length: 0 } && pose.XDisplacements is { Length: 0 } &&
            pose.YDisplacements is { Length: 0 } && pose.Sizes is { Length: 0 } ? 0 : pose.GetLength();

        private static int Value(int[] values, int index, int fallback = 0) => values is { Length: > 0 } ? values[index] : fallback;

        private static int TileSize(DrawInfo draw, int index) => Value(draw.Sizes, index, 2) == 2 ? 16 : 8;

        private static IEnumerable<int> TileCells(DrawInfo draw, int index)
        {
            int code = Value(draw.Tiles, index);
            bool big = TileSize(draw, index) == 16;
            if (code is < 0 or > 255 || big && (code >= 240 || (code & 15) == 15))
                throw new InvalidDataException(Language.Ui("Tile ${0:X2} in {1} is outside its graphics page.", code, draw.Name));
            yield return code;
            if (big)
            {
                yield return code + 1;
                yield return code + 16;
                yield return code + 17;
            }
        }

        private static IEnumerable<int> RequiredBanks(DrawInfo draw, int index)
        {
            int start = 1 + (Value(draw.Properties, index) & 1) * 2;
            return TileCells(draw, index).Select(code => start + code / 128);
        }

        public void SetGraphicsBank(int bank, string path)
        {
            if (bank is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(bank));
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length != BankSize)
                throw new InvalidDataException(Language.Ui("SP{0} requires a 4096-byte file.", bank));
            banks[bank - 1] = bytes;
        }

        public ProjectContainer CreateProject(byte[] defaultPalette)
        {
            int missing = MissingGraphicsBanks.FirstOrDefault();
            if (missing > 0)
                throw new InvalidDataException(Language.Ui("Missing graphics for SP{0}.", missing));

            int pivotX = FindPivot(horizontal: true);
            int pivotY = FindPivot(horizontal: false);
            return new ProjectContainer
            {
                Version = 1,
                Dynamic = IsDynamic,
                PivotX = pivotX,
                PivotY = pivotY,
                PixiJson = pixi?.ToJsonString(),
                HitmanProperties = hitmanProperties,
                ObjectClipping = ReadClipping(pixi?["$1656"], "Object Clipping"),
                SpriteClipping = ReadClipping(pixi?["$1662"], "Sprite Clipping"),
                SP12 = JoinBanks(0),
                SP34 = JoinBanks(2),
                Frames = draws.Select((draw, pose) => CreateFrame(draw, pose, pivotX, pivotY)).ToArray(),
                Animations = [],
                Hitboxes = hitboxes?.Hitboxes.Select((box, index) => CreateHitbox(box, index, pivotX, pivotY)).ToArray() ?? [],
                InteractionPoints = [],
                ActionNames = [],
                GlobalPalette = CreatePalette(palette ?? defaultPalette, palette == null ? dynamicPalette : null),
                UseHitmanCallbacks = hitboxes?.Hitboxes.Any(box => box.PlayerAction1 != "Nothing" || box.PlayerAction2 != "Nothing") == true
            };
        }

        private static int ReadClipping(JsonNode group, string property) =>
            group is JsonObject fields && fields[property] is JsonValue value && value.TryGetValue<int>(out int clipping)
                ? clipping : 0;

        private byte[] JoinBanks(int first)
        {
            var page = new byte[PageSize];
            banks[first]?.CopyTo(page, 0);
            banks[first + 1]?.CopyTo(page, BankSize);
            return page;
        }

        private int FindPivot(bool horizontal)
        {
            var pivots = new HashSet<int>();
            foreach (var draw in draws)
            {
                int[] normal = horizontal ? draw.XDisplacements : draw.YDisplacements;
                int[] mirror = horizontal ? draw.FlipXDisplacements : draw.FlipYDisplacements;
                if (mirror == null || mirror.Length == 0) continue;
                for (int index = 0; index < TileCount(draw); index++)
                {
                    int twicePivot = (sbyte)Value(normal, index) + (sbyte)mirror[index] + TileSize(draw, index);
                    if (twicePivot % 2 != 0) return 8;
                    pivots.Add(twicePivot / 2);
                }
            }
            return pivots.Count == 1 ? pivots.Single() : 8;
        }

        private FrameContainer CreateFrame(DrawInfo draw, int pose, int pivotX, int pivotY) => new()
        {
            Name = draw.Name,
            MidX = pivotX,
            MidY = pivotY,
            Dynamic = IsDynamic,
            DynamicSizeId = IsDynamic ? (int)DynamicSize.ImportedPage : 0,
            DynamicGraphics = IsDynamic ? dynamicPages[pose] : null,
            InteractionPointsNames = [],
            HitboxesNames = hitboxes?.PosesHitboxes[pose].Hitboxes.Select(index => $"Hitbox{index}").ToArray() ?? [],
            TileMasks = Enumerable.Range(0, TileCount(draw)).Select(index =>
            {
                int x = (sbyte)Value(draw.XDisplacements, index);
                int y = (sbyte)Value(draw.YDisplacements, index);
                int properties = Value(draw.Properties, index);
                int size = TileSize(draw, index);
                return new TileMaskContainer
                {
                    Tile = $"${Value(draw.Tiles, index):X2}",
                    Size = size,
                    XDisp = (128 + x) * 2,
                    YDisp = (112 + y) * 2,
                    SP = IsDynamic ? 1 : properties & 1,
                    PalId = 8 + ((properties >> 1) & 7),
                    Priority = properties & 0x30,
                    FlipX = (properties & 0x40) != 0,
                    FlipY = (properties & 0x80) != 0,
                    MirroredXOffset = MirrorOverride(draw.FlipXDisplacements, index, x, size, pivotX),
                    MirroredYOffset = MirrorOverride(draw.FlipYDisplacements, index, y, size, pivotY)
                };
            }).ToArray()
        };

        private static int? MirrorOverride(int[] offsets, int index, int normal, int size, int pivot)
        {
            int mirrored = (sbyte)Value(offsets, index, normal);
            return mirrored == 2 * pivot - normal - size ? null : mirrored;
        }

        private static RectangleHitboxContainer CreateHitbox(Hitbox box, int index, int pivotX, int pivotY)
        {
            int x = (short)box.XOffset, y = (short)box.YOffset;
            int flipX = (short)box.XOffsetFlip, flipY = (short)box.YOffsetFlip;
            return new RectangleHitboxContainer
            {
                Type = (int)HitBoxType.Rectangle,
                Name = $"Hitbox{index}",
                XOffset = x, YOffset = y, Width = box.Width, Height = box.Height,
                MirroredXOffset = flipX == 2 * pivotX - x - box.Width ? null : flipX,
                MirroredYOffset = flipY == 2 * pivotY - y - box.Height ? null : flipY,
                ActionName = "DefaultAction",
                OnPlayerCollision = box.PlayerAction1,
                OnPlayerNonCollision = box.PlayerAction2,
                BorderColorA = 255, BorderColorR = 255, FrontColorA = 60, FrontColorR = 255
            };
        }

        private static GlobalColorPaletteContainer CreatePalette(byte[] rgb, byte[] previewPalette)
        {
            if (rgb == null || rgb.Length != 768)
                throw new InvalidDataException(Language.Ui("The project palette must have 256 RGB colors."));
            var result = new GlobalColorPaletteContainer
            {
                Palettes = Enumerable.Range(0, 16).Select(bank => new ColorPaletteContainer
                {
                    Red = Enumerable.Range(0, 16).Select(color => rgb[(bank * 16 + color) * 3]).ToArray(),
                    Green = Enumerable.Range(0, 16).Select(color => rgb[(bank * 16 + color) * 3 + 1]).ToArray(),
                    Blue = Enumerable.Range(0, 16).Select(color => rgb[(bank * 16 + color) * 3 + 2]).ToArray()
                }).ToArray()
            };
            if (previewPalette?.Length == 30)
            {
                var bank = result.Palettes[8];
                for (int color = 1; color < 16; color++)
                {
                    int offset = (color - 1) * 2;
                    int bgr = previewPalette[offset] | previewPalette[offset + 1] << 8;
                    bank.Red[color] = (byte)((bgr & 31) << 3);
                    bank.Green[color] = (byte)((bgr >> 5 & 31) << 3);
                    bank.Blue[color] = (byte)((bgr >> 10 & 31) << 3);
                }
            }
            return result;
        }
    }
}
