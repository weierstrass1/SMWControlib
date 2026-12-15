using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SMWControlibBackend.Logic
{
    public static class PixiSpriteConfig
    {
        public static readonly (string Name, string[] Fields)[] TweakerGroups =
        [
            ("$1656", ["Object Clipping", "Can be jumped on", "Dies when jumped on", "Hop in/kick shell", "Disappears in cloud of smoke"]),
            ("$1662", ["Sprite Clipping", "Use shell as death frame", "Fall straight down when killed"]),
            ("$166E", ["Use second graphics page", "Palette", "Disable fireball killing", "Disable cape killing", "Disable water splash", "Don't interact with Layer 2"]),
            ("$167A", ["Don't disable cliping when starkilled", "Invincible to star/cape/fire/bounce blk.", "Process when off screen", "Don't change into shell when stunned", "Can't be kicked like shell", "Process interaction with Mario every frame", "Gives power-up when eaten by yoshi", "Don't use default interaction with Mario"]),
            ("$1686", ["Inedible", "Stay in Yoshi's mouth", "Weird ground behaviour", "Don't interact with other sprites", "Don't change direction if touched", "Don't turn into coin when goal passed", "Spawn a new sprite", "Don't interact with objects"]),
            ("$190F", ["Make platform passable from below", "Don't erase when goal passed", "Can't be killed by sliding", "Takes 5 fireballs to kill", "Can be jumped on with upwards Y speed", "Death frame two tiles high", "Don't turn into a coin with silver POW", "Don't get stuck in walls (carryable sprites)"]),
        ];

        public static JsonObject Read(string path)
        {
            string text = File.ReadAllText(path);
            if (!Path.GetExtension(path).Equals(".cfg", StringComparison.OrdinalIgnoreCase))
                return JsonNode.Parse(text) as JsonObject ?? throw new InvalidDataException(Language.Ui("Expected a PIXI JSON object."));

            string[] lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lines.Length < 3)
                throw new InvalidDataException(Language.Ui("The PIXI CFG is missing the type, Act Like or the six tweakers."));

            byte[] tweakers = ReadBytes(lines[2], 6);
            byte[] properties = lines.Length >= 4 ? ReadBytes(lines[3], 2) : [0, 0];
            byte[] counts = lines.Length >= 6 && lines[5].Contains(':') ? ReadBytes(lines[5], 2, ':') : [0, 0];
            var configuration = new JsonObject
            {
                ["Type"] = ReadBytes(lines[0], 1)[0],
                ["ActLike"] = ReadBytes(lines[1], 1)[0],
                ["AsmFile"] = lines.Length >= 5 ? lines[4] : "",
                ["Extra Property Byte 1"] = properties[0],
                ["Extra Property Byte 2"] = properties[1],
                ["Additional Byte Count (extra bit clear)"] = Math.Min(12, (int)counts[0]),
                ["Additional Byte Count (extra bit set)"] = Math.Min(12, (int)counts[1])
            };
            for (int group = 0; group < TweakerGroups.Length; group++)
            {
                var (name, fields) = TweakerGroups[group];
                var flags = new JsonObject();
                for (int field = 0, bit = 0; field < fields.Length; field++)
                {
                    int width = fields[field] switch { "Object Clipping" => 4, "Sprite Clipping" => 6, "Palette" => 3, _ => 1 };
                    int value = tweakers[group] >> bit & ((1 << width) - 1);
                    flags[fields[field]] = width == 1 ? JsonValue.Create(value != 0) : JsonValue.Create(value);
                    bit += width;
                }
                configuration[name] = flags;
            }
            return configuration;
        }

        private static byte[] ReadBytes(string line, int count, char? separator = null)
        {
            var values = line.Split(separator == ':' ? [':'] : [' ', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (values.Length != count)
                throw new InvalidDataException($"Se esperaban {count} valores hexadecimales en el CFG.");
            return values.Select(value => byte.Parse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToArray();
        }
    }
}
