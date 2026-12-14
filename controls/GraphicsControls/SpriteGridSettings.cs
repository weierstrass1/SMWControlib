using System;
using System.Drawing;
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

        private SpriteGridSettings(bool showClipping)
        {
            InitializeComponent();
            accept.Click += click;
            pictureBox1.DoubleClick += doubleClick;
            pictureBox2.DoubleClick += doubleClick;
            pictureBox3.DoubleClick += doubleClick;
            pictureBox4.DoubleClick += doubleClick;
            pictureBox5.Visible = false;
            label9.Visible = false;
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
                Controls.Add(swatch);
                Controls.Add(new Label { Text = labels[i], AutoSize = true, Location = new Point(label9.Left, y + 2) });
            }
            int extraHeight = showClipping ? 88 : 38;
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

            var result = settings.ShowDialog(Owner);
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
