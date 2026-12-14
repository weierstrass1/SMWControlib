using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace SMWControlibControls.LogicControls
{
    internal static class HitmanOptions
    {
        private static readonly string[] Events = ["Shell or item impact", "Sprite contact", "Explosion", "Mario fireball",
            "Yoshi fireball", "Quake", "Cape dive", "Post-interaction item notification"];
        private static readonly string[] HitboxSystems = ["Disabled", "SMW clipping", "8-bit RAM box", "Boxes by pose", "16-bit RAM box"];

        public static bool IsKnown(string name) => name is "HitboxSystem" or "SkipVanillaCarriedDraw" or "VanillaEventMask" or "VanillaResponseMask";

        public static string Describe(string name, string hex, bool singleHitboxPerPose = false)
        {
            byte.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte value);
            return name switch
            {
                "HitboxSystem" when value == 3 && singleHitboxPerPose => "Up to one box per pose",
                "HitboxSystem" when value < HitboxSystems.Length => HitboxSystems[value],
                "SkipVanillaCarriedDraw" => value == 0 ? "Default drawing" : "Skip carried drawing",
                "VanillaEventMask" or "VanillaResponseMask" => value == 0 ? "No events" :
                    string.Join(", ", Events.Where((_, index) => (value & (1 << index)) != 0)),
                _ => hex
            };
        }

        public static string Edit(IWin32Window owner, string name, string hex, bool singleHitboxPerPose = false)
        {
            byte.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte initial);
            using var dialog = new Form { Text = name, StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
                ClientSize = new Size(340, name.StartsWith("Vanilla", StringComparison.Ordinal) ? 280 : 118) };
            var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, Padding = new Padding(12) };
            var choices = new ComboBox { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            var flags = new CheckBox[name == "VanillaResponseMask" ? 7 : 8];
            if (name == "HitboxSystem")
            {
                choices.Items.AddRange(HitboxSystems.Select((_, index) =>
                    (object)Describe(name, index.ToString("X2", CultureInfo.InvariantCulture), singleHitboxPerPose)).ToArray());
                choices.SelectedIndex = initial < HitboxSystems.Length ? initial : 1;
                layout.Controls.Add(choices);
            }
            else if (name == "SkipVanillaCarriedDraw")
            {
                choices.Items.AddRange(["Use the default carried drawing", "Skip carried drawing"]);
                choices.SelectedIndex = initial == 0 ? 0 : 1;
                layout.Controls.Add(choices);
            }
            else
            {
                for (int i = 0; i < flags.Length; i++)
                {
                    flags[i] = new CheckBox { Text = Events[i], Checked = (initial & (1 << i)) != 0, AutoSize = true };
                    layout.Controls.Add(flags[i]);
                }
            }
            var buttons = new FlowLayoutPanel { AutoSize = true };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            buttons.Controls.AddRange([ok, cancel]);
            layout.Controls.Add(buttons);
            dialog.Controls.Add(layout);
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(owner) != DialogResult.OK) return null;
            int value = choices.SelectedIndex >= 0 ? choices.SelectedIndex :
                flags.Select((flag, index) => flag.Checked ? 1 << index : 0).Sum();
            return value.ToString("X2", CultureInfo.InvariantCulture);
        }
    }
}
