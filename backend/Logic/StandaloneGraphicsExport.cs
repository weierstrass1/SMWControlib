using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SMWControlibBackend.Graphics.Frames;

namespace SMWControlibBackend.Logic
{
    public sealed class StandaloneGraphicsExport(string name, Frame[] frames, string family, bool flipX, bool flipY)
    {
        private record struct Tile(int X, int Y, int XFlip, int YFlip, int Code, int Properties, int Size);

        public void AddFiles(IDictionary<string, byte[]> files, string animation,
            bool useHitman = false, bool hitboxes = false, bool useCallbacks = false)
        {
            if (frames.Length is < 1 or > 256 || frames.Any(frame => frame.Tiles.Count > 64))
                throw new InvalidDataException(Language.Ui("Standalone export requires 1–256 poses and at most 64 tiles per pose."));

            string ram = family switch
            {
                "Normal" => "Sprite",
                "Cluster" => "Cluster",
                "Extended" => "Extended",
                _ => throw new InvalidDataException(Language.Ui("Unknown standalone sprite family."))
            };
            bool normal = family == "Normal";
            var asm = new StringBuilder();
            if (hitboxes) asm.AppendLine($";#inchbi \"HitmanTool/{name}.hitboxinfo\"");
            if (useHitman && normal) asm.AppendLine($";#inchmprop \"HitmanTool/{name}.hitman.json\"");
            string[] aliases = ["Started", "PoseIndex", "AnimationIndex", "AnimationPoseIndex", "AnimationTimer"];
            if (normal)
            {
                if (flipX || flipY) asm.AppendLine("!FlipState = !SpriteMiscTable1");
                asm.AppendLine("!PoseIndex = !SpriteMiscTable2");
                asm.AppendLine("!AnimationIndex = !SpriteMiscTable6");
                asm.AppendLine("!AnimationPoseIndex = !SpriteMiscTable4");
                asm.AppendLine("!AnimationTimer = !SpriteMiscTable5");
            }
            else
            {
                for (int i = 0; i < aliases.Length; i++)
                    asm.AppendLine($"!{aliases[i]} = !{ram}MiscTable{i + 1}");
                if (flipX || flipY) asm.AppendLine($"!FlipState = !{ram}MiscTable6");
            }
            asm.AppendLine();
            if (normal) asm.AppendLine("print \"INIT \",pc");
            else asm.AppendLine("; Spawner: clear !Started,x for each new sprite.\nStart:");
            asm.AppendLine("    LDA #$00\n    STA !PoseIndex,x");
            if (hitboxes) asm.AppendLine($"    STA !Hitman{family}PlayerIsAbove,x");
            if (flipX || flipY)
            {
                if (normal && flipX) asm.AppendLine("\n    LDA !extra_bits,x\n    AND #$04");
                asm.AppendLine("    STA !FlipState,x");
            }
            if (!normal) asm.AppendLine("\n    LDA #$01\n    STA !Started,x");
            if (animation.Length > 0) asm.AppendLine("\n    LDA #$00\n    JSR InitWrapperChangeAnimationFromStart");
            if (hitboxes) asm.AppendLine("\n    JSR UpdateHitmanPose");
            if (!normal) asm.AppendLine("\n    %DyxenResetOam200()");
            asm.AppendLine(normal ? "RTL" : "RTS");

            asm.AppendLine("""

                print "MAIN ",pc
                    PHB
                    PHK
                    PLB
                    JSR SpriteCode
                    PLB
                RTL

                SpriteCode:
                """);
            if (!normal) asm.AppendLine("    LDA !Started,x\n    BNE +\n    JSR Start\n+");
            asm.AppendLine("    JSR Draw");
            if (hitboxes) asm.AppendLine("    JSR UpdateHitmanPose");
            if (normal || hitboxes || animation.Length > 0) asm.AppendLine("\n    LDA $9D\n    BNE .Return");
            if (normal) asm.AppendLine("    LDA #$00\n    %SubOffScreen()");
            if (animation.Length > 0) asm.AppendLine("    STZ $8A");
            if (hitboxes) asm.AppendLine("    JSR InteractMarioSprite");
            if (animation.Length > 0) asm.AppendLine("    JSR AnimationRoutine");
            if (normal || hitboxes || animation.Length > 0) asm.AppendLine(".Return");
            asm.AppendLine("RTS\n\nDraw:");

            var tables = new StringBuilder();
            string args = BuildTables(tables);
            asm.AppendLine($"    %DyxenDraw{family}({args})\nRTS");
            if (hitboxes)
            {
                string suffix = useCallbacks ? "" : "WithoutCallback";
                asm.AppendLine("\nUpdateHitmanPose:");
                if (flipX || flipY)
                {
                    int enabledAxes = (flipX ? 1 : 0) | (flipY ? 2 : 0);
                    asm.AppendLine($"    LDA !FlipState,x\n    LSR #2\n    EOR !FlipState,x\n    LSR #2\n    AND #$0{enabledAxes}");
                }
                else asm.AppendLine("    LDA #$00");
                asm.AppendLine($"""
                        STA !Hitman{family}Flip,x

                        REP #$21
                        LDA !PoseIndex,x
                        AND.w #$00FF
                        ADC.w #!{name}HitboxContext
                        SEP #$20
                        STA !Hitman{family}ContextIDLow,x
                        XBA
                        STA !Hitman{family}ContextIDHigh,x
                    RTS

                    InteractMarioSprite:
                        LDA !Hitman{family}Flip,x
                        STA.b !HitmanSprite1Flip

                        LDA !Hitman{family}ContextIDHigh,x
                        XBA
                        LDA !Hitman{family}ContextIDLow,x
                        REP #$20
                        JSL !Hitman_Base_Player{family}SpriteInteraction{suffix}
                        BCS DefaultAction
                    RTS

                    DefaultAction:
                    RTS
                    """);
            }
            if (animation.Length > 0)
            {
                // Preserve the global flip while updating the animation step's local flip.
                string flipCode = """
                        LDA !FlipState,x
                        AND #$CF
                        STA !FlipState,x
                        LDA Flips,y
                        ASL #4
                        ORA !FlipState,x
                        STA !FlipState,x
                    """;
                string flipPair = @"    LDA Flips,y\r?\n    STA !LocalFlip,x";
                asm.AppendLine().Append(System.Text.RegularExpressions.Regex.Replace(animation, flipPair, flipCode));
            }
            asm.AppendLine().AppendLine($"incsrc \"Dyxen/{name}Poses.asm\"");
            files.Add(name + ".asm", Encoding.UTF8.GetBytes(asm.ToString()));
            files.Add(Path.Combine("Dyxen", name + "Poses.asm"), Encoding.UTF8.GetBytes(tables.ToString()));
        }

        private string BuildTables(StringBuilder tables)
        {
            Tile[][] poses = frames.Select(frame => frame.Tiles.Select(tile =>
            {
                int x = tile.XDisp / tile.Zoom - 128;
                int y = tile.YDisp / tile.Zoom - 112;
                int xFlip = flipX ? 2 * frame.MidX - x - tile.Size : x;
                int yFlip = flipY ? 2 * frame.MidY - y - tile.Size : y;
                if (x is < -128 or > 127 || y is < -128 or > 127 ||
                    xFlip is < -128 or > 127 || yFlip is < -128 or > 127)
                    throw new InvalidDataException(Language.Ui("Standalone tile offsets must fit in a signed byte."));
                int prop = (int)tile.SP | (int)tile.Priority | (((int)tile.Palette << 1) & 14);
                if (tile.FlipX) prop |= 0x40;
                if (tile.FlipY) prop |= 0x80;
                return new Tile(x, y, xFlip, yFlip, Convert.ToInt32(tile.Tile[1..], 16), prop, tile.Size == 16 ? 2 : 0);
            }).ToArray()).ToArray();
            Tile[] tiles = poses.SelectMany(pose => pose).ToArray();
            if (tiles.Length == 0) return "0, 0, 0, 0, 0, 0, \"n\", \"n\"";

            string count = Constant(poses.Select(pose => pose.Length), "PoseTileCounts");
            if (count != "1")
            {
                int start = 0;
                var starts = new List<int>();
                foreach (Tile[] pose in poses)
                {
                    starts.Add(start);
                    start += pose.Length;
                }
                Table("PoseStarts", starts, words: true);
            }

            string code = Constant(tiles.Select(tile => tile.Code), "Tiles");
            string prop = Constant(tiles.Select(tile => tile.Properties), "Properties");
            string size = Constant(tiles.Select(tile => tile.Size), "Sizes");
            string x = Constant(tiles.Select(tile => tile.X), "XOffset");
            string y = Constant(tiles.Select(tile => tile.Y), "YOffset");
            string xf = flipX ? Constant(tiles.Select(tile => tile.XFlip), "XOffsetFlip") : "n";
            string yf = flipY ? Constant(tiles.Select(tile => tile.YFlip), "YOffsetFlip") : "n";
            return string.Join(", ", new[] { count, code, prop, size, x, y, xf, yf }
                .Select(value => value is "s" or "n" ? $"\"{value}\"" : value));

            string Constant(IEnumerable<int> values, string label)
            {
                int[] data = values.ToArray();
                if (data.All(value => value == data[0])) return data[0].ToString(System.Globalization.CultureInfo.InvariantCulture);
                Table(label, data);
                return "s";
            }

            void Table(string label, IEnumerable<int> values, bool words = false)
            {
                tables.AppendLine(label + ":");
                foreach (int[] row in values.Chunk(16))
                    tables.AppendLine((words ? "    dw " : "    db ") + string.Join(",", row.Select(value =>
                        "$" + (words ? unchecked((ushort)value).ToString("X4") : unchecked((byte)value).ToString("X2")))));
                tables.AppendLine();
            }
        }
    }
}
