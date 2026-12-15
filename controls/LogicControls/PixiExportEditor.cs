using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using SMWControlibBackend.Logic;

using SMWControlibBackend;

namespace SMWControlibControls.LogicControls
{
    internal sealed class PixiExportEditor : UserControl
    {
        private readonly Dictionary<string, Control> settings = new();
        private const string ClearCount = "Additional Byte Count (extra bit clear)";
        private const string SetCount = "Additional Byte Count (extra bit set)";
        private JsonObject source = new();
        public int? ObjectClipping { get; set; }
        public int? SpriteClipping { get; set; }

        public PixiExportEditor()
        {
            var tabs = new TabControl { Dock = DockStyle.Fill };
            var general = AddTab("General");
            var interaction = AddTab("Interaction");
            var behavior = AddTab("Behavior");
            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(tabs, 0, 0);
            layout.Controls.Add(tools, 0, 1);
            Controls.Add(layout);

            FlowLayoutPanel AddTab(string title)
            {
                var tab = new TabPage(title) { BackColor = Color.FromArgb(224, 224, 248) };
                var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
                var content = new FlowLayoutPanel
                {
                    AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Location = new Point(12, 12),
                    FlowDirection = FlowDirection.TopDown, WrapContents = false
                };
                viewport.Controls.Add(content);
                tab.Controls.Add(viewport);
                tabs.TabPages.Add(tab);
                return content;
            }

            var import = new Button { Text = "Load PIXI JSON…", AutoSize = true };
            Tips.Set(import, "PIXI.Load");
            import.Click += (_, _) =>
            {
                using var dialog = new OpenFileDialog { Filter = Language.Ui("PIXI JSON (*.json)") + "|*.json" };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { LoadJson(File.ReadAllText(dialog.FileName)); }
                catch (Exception ex) when (ex is IOException || ex is JsonException || ex is InvalidOperationException)
                {
                    MessageBox.Show(this, ex.Message, Language.Ui("Invalid PIXI JSON"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            tools.Controls.Add(import);
            var lunarMagic = new Button { Text = "Lunar Magic data…", AutoSize = true };
            Tips.Set(lunarMagic, "PIXI.LunarMagic");
            lunarMagic.Click += (_, _) => EditLunarMagic();
            tools.Controls.Add(lunarMagic);

            var bytes = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
            foreach (var (field, title, count) in new[]
            {
                ("ActLike", "Act like", false),
                ("Extra Property Byte 1", "Extra property byte 1", false),
                ("Extra Property Byte 2", "Extra property byte 2", false),
                (ClearCount, "Extra bytes with Extra Bit clear", true),
                (SetCount, "Extra bytes with Extra Bit set", true)
            })
            {
                NumericUpDown number = count ? new NumericUpDown { Maximum = 12, Width = 66 } : new HexByteInput();
                bytes.Controls.Add(new Label { Text = title, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 3, 18, 3) });
                bytes.Controls.Add(number);
                settings.Add(field, number);
                Tips.Set(number, field switch
                {
                    "ActLike" => "PIXI.ActLike",
                    "Extra Property Byte 1" => "PIXI.Property1",
                    "Extra Property Byte 2" => "PIXI.Property2",
                    ClearCount => "PIXI.Clear",
                    _ => "PIXI.Set"
                });
            }
            general.Controls.Add(bytes);

            foreach (var (group, fields) in PixiSpriteConfig.TweakerGroups)
            {
                var (page, title) = group switch
                {
                    "$1656" => (interaction, "Jump and shell"),
                    "$1662" => (behavior, "Death animation"),
                    "$166E" => (general, "Graphics and damage"),
                    "$167A" => (interaction, "Mario and sprite processing"),
                    "$1686" => (behavior, "World and other sprites"),
                    _ => (behavior, "Level and damage rules")
                };
                page.Controls.Add(new Label
                {
                    Text = title, AutoSize = true, ForeColor = Color.FromArgb(70, 40, 150),
                    Margin = new Padding(0, 8, 0, 4)
                });
                foreach (string field in fields)
                {
                    if (field is "Object Clipping" or "Sprite Clipping") continue;
                    string key = group + "/" + field;
                    if (field == "Palette")
                    {
                        var selector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
                        selector.Items.AddRange(Enumerable.Range(8, 8).Select(value => (object)(Language.Ui("Palette") + $" {value:X}")).ToArray());
                        selector.SelectedIndex = 0;
                        settings.Add(key, selector);
                        page.Controls.Add(selector);
                    }
                    else
                    {
                        var flag = new CheckBox { Text = field, AutoSize = true };
                        settings.Add(key, flag);
                        page.Controls.Add(flag);
                    }
                    Tips.Set(settings[key], field switch
                    {
                        "Can be jumped on" => "PIXI.1656.Jump",
                        "Dies when jumped on" => "PIXI.1656.Stomp",
                        "Hop in/kick shell" => "PIXI.1656.Shell",
                        "Disappears in cloud of smoke" => "PIXI.1656.Smoke",
                        "Use shell as death frame" => "PIXI.1662.Shell",
                        "Fall straight down when killed" => "PIXI.1662.Fall",
                        "Use second graphics page" => "PIXI.166E.Page",
                        "Palette" => "PIXI.166E.Palette",
                        "Disable fireball killing" => "PIXI.166E.Fire",
                        "Disable cape killing" => "PIXI.166E.Cape",
                        "Disable water splash" => "PIXI.166E.Splash",
                        "Don't interact with Layer 2" => "PIXI.166E.Layer2",
                        "Don't disable cliping when starkilled" => "PIXI.167A.Star",
                        "Invincible to star/cape/fire/bounce blk." => "PIXI.167A.Invincible",
                        "Process when off screen" => "PIXI.167A.Offscreen",
                        "Don't change into shell when stunned" => "PIXI.167A.Stunned",
                        "Can't be kicked like shell" => "PIXI.167A.Kick",
                        "Process interaction with Mario every frame" => "PIXI.167A.EveryFrame",
                        "Gives power-up when eaten by yoshi" => "PIXI.167A.PowerUp",
                        "Don't use default interaction with Mario" => "PIXI.167A.Custom",
                        "Inedible" => "PIXI.1686.Inedible",
                        "Stay in Yoshi's mouth" => "PIXI.1686.Mouth",
                        "Weird ground behaviour" => "PIXI.1686.Ground",
                        "Don't interact with other sprites" => "PIXI.1686.Sprites",
                        "Don't change direction if touched" => "PIXI.1686.Direction",
                        "Don't turn into coin when goal passed" => "PIXI.1686.GoalCoin",
                        "Spawn a new sprite" => "PIXI.1686.Spawn",
                        "Don't interact with objects" => "PIXI.1686.Objects",
                        "Make platform passable from below" => "PIXI.190F.Platform",
                        "Don't erase when goal passed" => "PIXI.190F.Goal",
                        "Can't be killed by sliding" => "PIXI.190F.Slide",
                        "Takes 5 fireballs to kill" => "PIXI.190F.FireCount",
                        "Can be jumped on with upwards Y speed" => "PIXI.190F.Upward",
                        "Death frame two tiles high" => "PIXI.190F.Height",
                        "Don't turn into a coin with silver POW" => "PIXI.190F.Silver",
                        "Don't get stuck in walls (carryable sprites)" => "PIXI.190F.Walls",
                        _ => ""
                    });
                }
            }
        }

        private sealed class HexByteInput : NumericUpDown
        {
            public HexByteInput()
            {
                Hexadecimal = true;
                Maximum = 255;
                Width = 66;
                UpdateEditText();
            }

            protected override void UpdateEditText()
            {
                base.UpdateEditText();
                string hex = ((int)Value).ToString("X2");
                if (Text == hex) return;
                ChangingText = true;
                Text = hex;
            }
        }

        private void EditLunarMagic()
        {
            using var dialog = new Form { Text = "Lunar Magic data", Width = 530, Height = 390,
                StartPosition = FormStartPosition.CenterParent };
            string[] keys = ["Map16", "Displays", "Collection", "DisplayType"];
            var data = new JsonObject();
            foreach (string key in keys)
                if (source[key] is JsonNode value) data[key] = value.DeepClone();
            var editor = new TextBox { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false,
                Dock = DockStyle.Fill, Text = data.ToJsonString() };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
            var save = new Button { Text = "Apply" };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            buttons.Controls.AddRange([save, cancel]);
            dialog.Controls.Add(editor);
            dialog.Controls.Add(buttons);
            dialog.CancelButton = cancel;
            Tips.Set(editor, "PIXI.Editor");
            Tips.Set(save, "PIXI.Apply");
            save.Click += (_, _) =>
            {
                try
                {
                    var changes = JsonNode.Parse(editor.Text) as JsonObject ?? throw new JsonException(Language.Ui("Expected a JSON object."));
                    foreach (var (key, value) in changes)
                    {
                        if (!keys.Contains(key)) throw new JsonException(Language.Ui("Unknown Lunar Magic field:") + " " + key);
                        if (key is "Displays" or "Collection" ? value is not JsonArray : value?.GetValueKind() != JsonValueKind.String)
                            throw new JsonException(Language.Ui("Invalid value for") + " " + key + ".");
                    }
                    foreach (var (key, value) in changes) source[key] = value.DeepClone();
                    dialog.DialogResult = DialogResult.OK;
                }
                catch (JsonException ex)
                {
                    MessageBox.Show(dialog, ex.Message, Language.Ui("Invalid Lunar Magic data"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            Tips.Localize(dialog);
            dialog.ShowDialog(this);
        }

        public void LoadJson(string json)
        {
            var input = JsonNode.Parse(json) as JsonObject ?? throw new JsonException(Language.Ui("Expected a PIXI JSON object."));
            RestoreTweakerName("$1656", "kick shell", "Hop in/kick shell");
            RestoreTweakerName("$167A", "bounce blk.", "Invincible to star/cape/fire/bounce blk.");
            source = input;
            foreach (var (key, control) in settings)
            {
                var path = key.Split('/', 2);
                JsonNode value = path.Length == 1 ? source[key] : (source[path[0]] as JsonObject)?[path[1]];
                if (control is CheckBox flag)
                    flag.Checked = value is JsonValue boolean && boolean.TryGetValue<bool>(out bool enabled) && enabled;
                else
                {
                    int number = value is JsonValue scalar && scalar.TryGetValue<int>(out int parsed) ? parsed : 0;
                    if (control is ComboBox combo) combo.SelectedIndex = Math.Clamp(number, 0, combo.Items.Count - 1);
                    if (control is NumericUpDown digits) digits.Value = Math.Clamp(number, digits.Minimum, digits.Maximum);
                }
            }

            void RestoreTweakerName(string group, string oldName, string name)
            {
                if (input[group] is JsonObject flags && flags.TryGetPropertyValue(oldName, out var value))
                {
                    flags[name] ??= value?.DeepClone();
                    flags.Remove(oldName);
                }
            }
        }

        public void SetDynamicPalette(bool enabled)
        {
            ((NumericUpDown)settings[ClearCount]).Minimum = enabled ? 1 : 0;
            ((NumericUpDown)settings[SetCount]).Minimum = enabled ? 1 : 0;
        }

        public void SetDefaultPalette(SMWControlibBackend.Graphics.PaletteId bank)
        {
            ((ComboBox)settings["$166E/Palette"]).SelectedIndex = (int)bank & 7;
        }

        public string ExportJson(string asmFile, bool dynamicPalette = false)
        {
            var result = (JsonObject)source.DeepClone();
            foreach (var (key, control) in settings)
            {
                var parts = key.Split('/', 2);
                var parent = result;
                if (parts.Length > 1)
                {
                    if (result[parts[0]] is not JsonObject) result[parts[0]] = new JsonObject();
                    parent = (JsonObject)result[parts[0]];
                }
                parent[parts[^1]] = control switch
                {
                    CheckBox flag => JsonValue.Create(flag.Checked),
                    ComboBox combo => JsonValue.Create(combo.SelectedIndex),
                    NumericUpDown number => JsonValue.Create((int)number.Value),
                    _ => throw new InvalidOperationException()
                };
            }
            if (dynamicPalette)
                foreach (string key in new[] { ClearCount, SetCount })
                    if (result[key].GetValue<int>() == 0) result[key] = 1;
            ((JsonObject)result["$1656"])["Object Clipping"] ??= 0;
            ((JsonObject)result["$1662"])["Sprite Clipping"] ??= 0;
            if (ObjectClipping is int objectIndex) result["$1656"]["Object Clipping"] = objectIndex;
            if (SpriteClipping is int spriteIndex) result["$1662"]["Sprite Clipping"] = spriteIndex;
            result["AsmFile"] = asmFile;
            result["Type"] = 1;
            result["Map16"] ??= "";
            result["Displays"] ??= new JsonArray();
            result["Collection"] ??= new JsonArray();
            result["DisplayType"] ??= "XY";
            return result.ToJsonString(new JsonSerializerOptions { WriteIndented = true, TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver() });
        }
    }
}
