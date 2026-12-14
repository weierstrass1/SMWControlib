using System.Drawing;
using System.Windows.Forms;

namespace SMWControlibControls.GraphicsControls
{
    partial class NewProjectWindow
    {
        private Button first, second, back;
        private Label heading, firstCaption, secondCaption;
        private Image smw, staticIcon, dynamicIcon;
        private readonly Image[] covers = new Image[3];

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                smw?.Dispose();
                foreach (var cover in covers) cover?.Dispose();
                staticIcon?.Dispose();
                dynamicIcon?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            var resources = new System.ComponentModel.ComponentResourceManager(typeof(NewProjectWindow));
            using var stream = typeof(NewProjectWindow).Assembly.GetManifestResourceStream("Dyxen.SuperMarioWorld.png");
            using var source = Image.FromStream(stream);
            smw = new Bitmap(source);
            for (int i = 0; i < covers.Length; i++)
            {
                using var file = typeof(NewProjectWindow).Assembly.GetManifestResourceStream($"Dyxen.DKC{i + 1}.png");
                using var cover = Image.FromStream(file);
                covers[i] = new Bitmap(cover);
            }
            staticIcon = (Image)resources.GetObject("standard.Image");
            dynamicIcon = (Image)resources.GetObject("dynamic.Image");

            SuspendLayout();
            Font = new Font("MS Reference Sans Serif", 9);
            ForeColor = Color.FromArgb(35, 20, 75);
            BackColor = Color.FromArgb(224, 224, 248);
            Text = "Dyxen";
            Icon = (Icon)resources.GetObject("$this.Icon");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(740, 352);

            heading = new Label {
                Bounds = new Rectangle(16, 12, 580, 40),
                Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            first = new Button { Name = "first", Bounds = new Rectangle(20, 64, 340, 170) };
            second = new Button { Name = "second", Bounds = new Rectangle(380, 64, 340, 170) };
            back = new Button { Name = "back", Text = "Back", Bounds = new Rectangle(626, 16, 94, 32) };
            foreach (var button in new[] { first, second, back })
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = ForeColor;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(105, 60, 224);
                button.BackColor = Color.FromArgb(70, 40, 150);
                button.ForeColor = Color.White;
                button.BackgroundImageLayout = ImageLayout.Zoom;
                button.TextImageRelation = TextImageRelation.ImageAboveText;
                button.Font = new Font(Font.FontFamily, button == back ? 9 : 12, FontStyle.Bold);
            }
            firstCaption = new Label { Bounds = new Rectangle(20, 246, 340, 100), TextAlign = ContentAlignment.TopCenter };
            secondCaption = new Label { Bounds = new Rectangle(380, 246, 340, 100), TextAlign = ContentAlignment.TopCenter };
            Controls.AddRange(new Control[] { first, second, back, heading, firstCaption, secondCaption });
            ResumeLayout(false);
        }
    }
}
