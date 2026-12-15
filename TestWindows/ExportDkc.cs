using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Logic;
using SMWControlibControls.LogicControls;

using SMWControlibControls;

using SMWControlibBackend;

namespace TestWindows;

public partial class testwindows
{
    private string lastDkcName;
    private bool lastDkcPackPoses;

    private Form ExportWindow(string title, int height) => new Form
    {
        Text = title, Icon = Icon, Font = new Font("MS Reference Sans Serif", 9f),
        FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
        AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(520, height),
        BackColor = Color.FromArgb(224, 224, 248), MaximizeBox = false, MinimizeBox = false
    };

    private DialogResult ExportDkc(Frame[] frames)
    {
        using var dialog = ExportWindow("Donkey Kong Country · Export", 476);
        var name = new TextBox { Text = lastDkcName ?? Path.GetFileNameWithoutExtension(projectPath) ?? "Sprite", Bounds = new Rectangle(148, 22, 348, 30) };
        var palette = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(148, 66, 130, 30) };
        var separate = new RadioButton { Text = "Graphics only · Header and positions in ASM", AutoSize = true, Location = new Point(148, 111), Checked = !lastDkcPackPoses };
        var packed = new RadioButton { Text = "Full poses · Header, positions and graphics", AutoSize = true, Location = new Point(148, 141), Checked = lastDkcPackPoses };
        var summary = new Label { Bounds = new Rectangle(24, 182, 472, 214), BackColor = Color.FromArgb(200, 200, 225), Padding = new Padding(12), AutoEllipsis = true };
        var back = new Button { Text = "Back", DialogResult = DialogResult.Retry, Bounds = new Rectangle(24, 420, 100, 34) };
        var export = new Button { Text = "Export", Bounds = new Rectangle(280, 420, 104, 34) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(392, 420, 104, 34) };
        Tips.Set(name, "DKC.Name");
        Tips.Set(palette, "DKC.Palette");
        Tips.Set(separate, "DKC.GraphicsOnly");
        Tips.Set(packed, "DKC.FullPoses");
        Tips.Set(summary, "DKC.Summary", "DKC.Files");
        Tips.Set(export, "DKC.Export");
        Tips.Set(back, "Export.ChangeFolder");
        dialog.Controls.AddRange([
            new Label { Text = "Sprite name", Bounds = new Rectangle(24, 24, 120, 28) }, name,
            new Label { Text = "Palette", Bounds = new Rectangle(24, 68, 120, 28) }, palette,
            new Label { Text = ".bin contents", Bounds = new Rectangle(24, 113, 120, 28) }, separate, packed,
            summary, back, export, cancel
        ]);
        DyxenStyle.ApplyButtons(dialog);
        dialog.AcceptButton = export;
        dialog.CancelButton = cancel;
        var banks = frames.SelectMany(frame => frame.Tiles).Select(tile => tile.Palette).Distinct().Order().ToArray();
        palette.Items.AddRange(Enum.GetValues<PaletteId>().Cast<object>().ToArray());
        var sp12 = spriteGFXBox1.GetGFX();
        var sp34 = spriteGFXBox2.GetGFX();
        SpriteResourceExport.DkcExport package = null;
        string error = null;

        void Preview()
        {
            string id = name.Text;
            bool valid = Regex.IsMatch(id, @"\A[A-Za-z][A-Za-z0-9]*\z") &&
                !Regex.IsMatch(id, @"\A(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\z", RegexOptions.IgnoreCase);
            export.Enabled = valid && package != null;
            summary.ForeColor = export.Enabled ? Color.FromArgb(35, 20, 75) : Color.Firebrick;
            if (!valid) summary.Text = Language.Ui("Enter a valid sprite name. Start with a letter and use letters and digits only.");
            else if (package == null) summary.Text = error ?? Language.Ui("Select a palette to check all poses.");
            else summary.Text = $"{frames.Length} poses   ·   {package.Bytes:N0} {Language.Ui("graphics bytes")}\n" +
                $"1 DMA: {package.OneTransfer}     2 DMA: {package.TwoTransfers}     {Language.Ui("Empty:")} {frames.Length - package.OneTransfer - package.TwoTransfers}\n\n" +
                $"{id}.bin   ·   {(packed.Checked ? package.PackedBytes : package.Bytes):N0} bytes\n{id}Pal.bin\n{id}Tables.asm\n\n{Path.Combine(folderdialog.SelectedPath, id)}";
        }

        name.TextChanged += (_, _) => Preview();
        packed.CheckedChanged += (_, _) => Preview();
        palette.SelectedIndexChanged += (_, _) =>
        {
            package = null;
            try { package = new SpriteResourceExport.DkcExport(frames, sp12, sp34, (PaletteId)palette.SelectedItem); }
            catch (InvalidDataException ex) { error = ex.Message; }
            Preview();
        };
        if (banks.Length <= 1) palette.SelectedItem = banks.Length == 1 ? banks[0] : ColorPalette.SelectedPalette;
        else Preview();
        export.Click += (_, _) =>
        {
            try
            {
                if (!WriteExport(Path.Combine(folderdialog.SelectedPath, name.Text), package.Files(name.Text, packed.Checked))) return;
                lastDkcPackPoses = packed.Checked;
                lastDkcName = name.Text;
                lastExportDirectory = folderdialog.SelectedPath;
                dialog.DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(dialog, ex.Message, Language.Ui("Could not export resources"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        Tips.Localize(dialog);
        return dialog.ShowDialog(this);
    }
}
