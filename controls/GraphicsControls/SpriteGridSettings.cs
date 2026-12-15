using System;
using System.Drawing;
using System.Linq;
using SMWControlibBackend;
using System.Windows.Forms;

namespace SMWControlibControls.GraphicsControls
{
    public partial class SpriteGridSettings : Form
    {
        public static Color GridColor { get; private set; }
        public static Color CenterSquareColor { get; private set; }
        public static Color SelectionRectangleColor { get; private set; }
        public static Color SelectedTilesColor { get; private set; }
        private readonly Button[] previewSwatches = new Button[4];
        public static bool EnableCenterSquare { get; private set; }
        public static GridType Type { get; private set; }

        private readonly ComboBox language = new() { DropDownStyle = ComboBoxStyle.DropDownList };

        private SpriteGridSettings(bool showClipping)
        {
            InitializeComponent();
            Tips.Set(pictureBox1, "Grid.ColorLines");
            Tips.Set(pictureBox2, "Grid.ColorCenter");
            Tips.Set(pictureBox3, "Grid.ColorRectangle");
            Tips.Set(pictureBox4, "Grid.ColorSelected");
            Tips.Set(checkBox1, "Grid.Center");
            Tips.Set(dot, "Grid.Dotted");
            Tips.Set(line, "Grid.Lined");
            Tips.Set(dash, "Grid.Dashed");
            accept.Click += click;
            pictureBox1.DoubleClick += doubleClick;
            pictureBox2.DoubleClick += doubleClick;
            pictureBox3.DoubleClick += doubleClick;
            pictureBox4.DoubleClick += doubleClick;
            pictureBox5.Visible = false;
            label9.Visible = false;
            string[] colorTips = ["Grid.ColorLight", "Grid.ColorDark", "Grid.ColorObject", "Grid.ColorSprite"];
            string[] labels = ["Checkerboard light", "Checkerboard dark", "Object clipping points", "Sprite clipping outline"];
            for (int i = 0; i < labels.Length; i++)
            {
                int y = label9.Top + i * 25;
                var swatch = new Button
                {
                    Location = new Point(pictureBox5.Left, y), Size = new Size(19, 19),
                    AccessibleName = labels[i], FlatStyle = FlatStyle.Flat
                };
                swatch.Click += (_, _) =>
                {
                    colorDialog1.Color = swatch.BackColor;
                    if (colorDialog1.ShowDialog(this) == DialogResult.OK)
                        swatch.BackColor = colorDialog1.Color;
                };
                previewSwatches[i] = swatch;
                if (!showClipping && i >= 2) continue;
                Tips.Set(swatch, colorTips[i]);
                Controls.Add(swatch);
                Controls.Add(new Label { Text = labels[i], AutoSize = true, Location = new Point(label9.Left, y + 2) });
            }
            int extraHeight = showClipping ? 88 : 38;
            foreach (string column in Language.Names)
                language.Items.Add(column == "Spanish" ? "Español" : column);
            language.SelectedIndex = Language.Names.ToList().IndexOf(Language.Current);
            language.SetBounds(ClientSize.Width - 158, accept.Top + extraHeight, 144, 28);
            var caption = new Label { AutoSize = true, Text = "Language", Location = new Point(14, language.Top + 4) };
            Controls.AddRange([caption, language]);
            Tips.Set(language, "Settings.Language");
            Tips.Set(caption, "Settings.Language");
            extraHeight += language.Height + 12;
            accept.Top += extraHeight;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + extraHeight);
            checkBox1.CheckedChanged += checkedChanged;
            line.CheckedChanged += rButtonCheckedChanged;
            dot.CheckedChanged += rButtonCheckedChanged;
            dash.CheckedChanged += rButtonCheckedChanged;
        }

        private void rButtonCheckedChanged(object sender, EventArgs e)
        {
            if (dot.Checked) setType(0);
            else if (line.Checked) setType(1);
            else setType(2);
        }

        private void checkedChanged(object sender, EventArgs e)
        {
            setEnableCenterSquare(checkBox1.Checked);
        }

        private void doubleClick(object sender, EventArgs e)
        {
            PictureBox pb = (PictureBox)sender;
            colorDialog1.Color = pb.BackColor;
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                if (pb == pictureBox1)
                    setGridColor(colorDialog1.Color);
                else if (pb == pictureBox2)
                    setCenterSquareColor(colorDialog1.Color);
                else if (pb == pictureBox3)
                    setSelectionRectangleColor(colorDialog1.Color);
                else if (pb == pictureBox4)
                    setSelectedTilesColor(colorDialog1.Color);
            }
        }

        private void click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
        }

        public static DialogResult Show(IWin32Window Owner,
            Color GridColor,
            Color CenterSquareColor, Color SelectionRectangleColor,
            Color SelectedTilesColor, GridPreviewColors colors, bool EnableCenterSquare,
            int Type, out GridPreviewColors selectedColors, bool showClipping = true)
        {
            using var settings = new SpriteGridSettings(showClipping);

            settings.setGridColor(GridColor);
            settings.setCenterSquareColor(CenterSquareColor);
            settings.setSelectionRectangleColor(SelectionRectangleColor);
            settings.setSelectedTilesColor(SelectedTilesColor);
            settings.setEnableCenterSquare(EnableCenterSquare);
            settings.previewSwatches[0].BackColor = colors.Light;
            settings.previewSwatches[1].BackColor = colors.Dark;
            settings.previewSwatches[2].BackColor = colors.ObjectClipping;
            settings.previewSwatches[3].BackColor = colors.SpriteClipping;
            settings.checkBox1.Checked = EnableCenterSquare;
            settings.setType(Type);

            Tips.Localize(settings);
            var result = settings.ShowDialog(Owner);
            if (result == DialogResult.OK)
            {
                string selected = Language.Names.ElementAt(settings.language.SelectedIndex);
                if (Language.Current != selected) Tips.SetLanguage(selected);
            }
            var swatches = settings.previewSwatches;
            selectedColors = result == DialogResult.OK
                ? new(swatches[0].BackColor, swatches[1].BackColor, swatches[2].BackColor, swatches[3].BackColor)
                : colors;
            return result;
        }

        private void setGridColor(Color C)
        {
            GridColor = C;
            pictureBox1.BackColor = C;
        }
        private void setCenterSquareColor(Color C)
        {
            CenterSquareColor = C;
            pictureBox2.BackColor = C;
        }
        private void setSelectionRectangleColor(Color C)
        {
            SelectionRectangleColor = C;
            pictureBox3.BackColor = C;
        }
        private void setSelectedTilesColor(Color C)
        {
            SelectedTilesColor = C;
            pictureBox4.BackColor = C;
        }
        private void setEnableCenterSquare(bool B)
        {
            EnableCenterSquare = B;
        }
        private void setType(int type)
        {
            switch(type)
            {
                case 0:
                    Type = GridType.Dotted;
                    if (!dot.Checked) dot.Checked = true;
                    break;
                case 1:
                    Type = GridType.Lined;
                    if (!line.Checked) line.Checked = true;
                    break;
                default:
                    Type = GridType.Dashed;
                    if (!dash.Checked) dash.Checked = true;
                    break;
            }
        }
    }
}
