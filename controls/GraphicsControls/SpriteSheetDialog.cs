using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class SpriteSheetDialog : Form
    {
        Bitmap[] bps;
        Bitmap ss;
        int mx, my;
        PaletteId? loadedPalette;
        public static List<Frame> NewFrames { get; private set; } = new List<Frame>();
        public static int FrameWidth { get; private set; } = 0;
        public static int FrameHeight { get; private set; } = 0;
        public SpriteSheetDialog()
        {
            InitializeComponent();
            Tips.Set(w, "Ripper.Width");
            Tips.Set(h, "Ripper.Height");
            Tips.Set(lss, "Ripper.LoadSheet");
            Tips.Set(pictureBox1, "Ripper.OK.NoSheet");
            Tips.Set(panel1, "Ripper.OK.NoSheet");
            Tips.Set(frameSelector, "Ripper.Frame");
            Tips.Set(name, "Ripper.Name");
            Tips.Set(paletteBox1, "Ripper.Palette");
            Tips.Set(lfs, "Ripper.LoadPalette");
            Tips.Set(lff, "Ripper.LoadFrame");
            Tips.Set(noLoad, "Ripper.DontLoad");
            Tips.Set(accept, "Ripper.OK");
            accept.Enabled = false;
            Disposed += (_, _) => ClearSheet();
            accept.Click += Accept_Click;
            lss.Click += Lss_Click;
            noLoad.CheckedChanged += noLoad_CheckedChanged;
            openFileDialog1.Filter = Language.Ui("Image Files") + "|*.png;*.bmp;*.jpg";
            openFileDialog1.FileName = "";
            lfs.Click += Lfs_Click;
            frameSelector.SelectedIndexChanged += FrameSelector_SelectedIndexChanged;
        }

        private void noLoad_CheckedChanged(object sender, EventArgs e)
        {
            lfs.Enabled = !noLoad.Checked;
            lff.Enabled = !noLoad.Checked;
        }

        private void FrameSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (frameSelector.SelectedIndex >= 0) Preview(bps[frameSelector.SelectedIndex]);
        }

        private void Preview(Bitmap image)
        {
            pictureBox1.Width = Math.Max(1, image.Width * pictureBox1.Height / image.Height);
            pictureBox1.Image?.Dispose();
            pictureBox1.Image = new Bitmap(pictureBox1.Width, pictureBox1.Height);
            using var g = Graphics.FromImage(pictureBox1.Image);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.DrawImage(image, 0, 0, pictureBox1.Width, pictureBox1.Height);
        }

        private void Lfs_Click(object sender, EventArgs e)
        {
            if (ss == null)
            {
                MessageBox.Show(Language.Ui("Load a Sprite Sheet First."), Language.Ui("Sprite Sheet not loaded."), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            ValidateSheet(loadPalette: true);
        }

        private bool ValidateSheet(bool loadPalette)
        {
            try
            {
                if (loadPalette)
                {
                    ImageProcessor.GetPalette(ss, ColorPalette.SelectedPalette);
                    loadedPalette = ColorPalette.SelectedPalette;
                }
                else ImageProcessor.SpriteColors(ss);
                return true;
            }
            catch (System.IO.InvalidDataException ex)
            {
                accept.Enabled = false;
                Tips.Set(pictureBox1, "Ripper.OK.Invalid");
                Tips.Set(panel1, "Ripper.OK.Invalid");
                MessageBox.Show(this, ex.Message, Language.Ui("Sprite Ripper"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void Lss_Click(object sender, EventArgs e)
        {
            if ((w.Value <= 16 || h.Value <= 16) && MessageBox.Show(this,
                Language.Ui("The frame width or height is 16 or less. Continue?"), Language.Ui("Uncommon Frame Size"),
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            if (openFileDialog1.ShowDialog(this) != DialogResult.OK) return;
            using var image = Image.FromFile(openFileDialog1.FileName);
            LoadSheet(new Bitmap(image));
        }

        private void ClearSheet()
        {
            ss?.Dispose();
            if (bps != null) foreach (var frame in bps) frame.Dispose();
            var preview = pictureBox1.Image;
            if (!pictureBox1.IsDisposed) pictureBox1.Image = null;
            preview?.Dispose();
        }

        private void LoadSheet(Bitmap sheet)
        {
            ClearSheet();
            ss = sheet;
            loadedPalette = null;
            bps = ImageProcessor.GetFrames(ss, (int)w.Value, (int)h.Value);
            accept.Enabled = bps.Length > 0;
            Tips.Set(pictureBox1, accept.Enabled ? "Ripper.Preview" : "Ripper.OK.NoSheet");
            Tips.Set(panel1, accept.Enabled ? "Ripper.Preview" : "Ripper.OK.NoSheet");
            frameRefresh();
            Preview(ss);
        }

        void frameRefresh()
        {
            frameSelector.Items.Clear();
            if (bps == null || bps.Length <= 0)
            {
                frameSelector.Refresh();
                return;
            }
            for (int i = 0; i < bps.Length; i++)
            {
                frameSelector.Items.Add(i);
            }
            frameSelector.SelectedIndex = 0;
            frameSelector.Refresh();
        }

        private void Accept_Click(object sender, EventArgs e)
        {
            if (!accept.Enabled || ss == null) return;
            if (loadedPalette != ColorPalette.SelectedPalette)
            {
                if (!ValidateSheet(loadPalette: false)) return;
                if (MessageBox.Show(this, Language.Ui("The current palette was not loaded from this sprite sheet. Some colors may be missing. Continue with the current palette?"), Language.Ui("Sprite Ripper"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }
            var pal = new Dictionary<int, byte>();
            for (byte i = 1; i < 16; i++)
                pal.TryAdd(ColorPalette.GetGlobalColor(i).ToArgb(), i);
            NewFrames.Clear();

            if (FrameOptimizerDialog.Show(this, bps, NewFrames, mx, my, pal, name.Text) == DialogResult.OK)
            {

                DialogResult = DialogResult.OK;
                FrameWidth = (int)w.Value;
                FrameHeight = (int)h.Value;
            }
        }

        public static new DialogResult Show(IWin32Window Owner, int midx, int midy)
        {
            using var ssd = new SpriteSheetDialog
            {
                mx = midx,
                my = midy
            };
            Tips.Localize(ssd);
            return ssd.ShowDialog(Owner);
        }
    }
}
