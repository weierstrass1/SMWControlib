using System;
using System.IO;
using System.Windows.Forms;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class PaletteButton : Button
    {
        private OpenFileDialog open;
        public PaletteBox target;

        public string StartFolder { get; set; } = "";

        public PaletteButton()
        {
            InitializeComponent();
            open = new OpenFileDialog();
            open.Multiselect = false;
            open.Filter = Language.Ui("Palette Files (*.pal)") + "|*.pal";
            open.CheckFileExists = true;
            open.CheckPathExists = true;
            Click += PaletteButton_Click;
        }

        private void PaletteButton_Click(object sender, EventArgs e)
        {
            if (target != null)
            {
                open.InitialDirectory = StartFolder;
                if (open.ShowDialog() == DialogResult.OK)
                {
                    if (File.Exists(open.FileName))
                    {
                        target.LoadPalette(open.FileName);
                    }
                }
            }
        }

        protected override void OnPaint(PaintEventArgs pe)
        {
            base.OnPaint(pe);
        }
    }
}
