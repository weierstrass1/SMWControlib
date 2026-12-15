using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class NewProjectWindow : Form
    {
        public static string ProjectName = "";
        public static ProjectType ProjectType = 0;
        public static bool DonkeyKongCountry { get; private set; }

        private enum Step { Project, Game, Sprite }
        private Step step;

        public NewProjectWindow()
        {
            InitializeComponent();
            bool hovering = false;
            first.MouseEnter += (_, _) => { hovering = true; first.Invalidate(); };
            first.MouseLeave += (_, _) => { hovering = false; first.Invalidate(); };
            first.Paint += (_, e) =>
            {
                if (step != Step.Game || !hovering) return;
                using var highlight = new SolidBrush(Color.FromArgb(48, Color.White));
                e.Graphics.FillRectangle(highlight, Rectangle.Inflate(first.ClientRectangle, -1, -1));
            };
            second.Paint += DrawDkcCovers;
            first.Click += (_, _) =>
            {
                if (step == Step.Sprite) CreateProject(false, ProjectType.Standard);
                else ShowStep(step + 1);
            };
            second.Click += (_, _) =>
            {
                if (step == Step.Project) DialogResult = DialogResult.Yes;
                else CreateProject(step == Step.Game, ProjectType.Dynamic);
            };
            back.Click += (_, _) => ShowStep(step - 1);
            ShowStep(Step.Project);
        }

        private void DrawDkcCovers(object sender, PaintEventArgs e)
        {
            if (step != Step.Game) return;

            var g = e.Graphics;
            var state = g.Save();
            g.ScaleTransform(second.ClientSize.Width / 340f, second.ClientSize.Height / 170f);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            DrawCover(0, 78, -12);
            DrawCover(2, 262, 12);
            DrawCover(1, 170, 0);
            g.Restore(state);

            void DrawCover(int index, int center, int angle)
            {
                var transform = g.Save();
                g.TranslateTransform(center, 85);
                g.RotateTransform(angle);
                g.DrawImage(covers[index], -64, -56, 128, 112);
                g.Restore(transform);
            }
        }

        private void CreateProject(bool dkc, ProjectType type)
        {
            DonkeyKongCountry = dkc;
            ProjectType = type;
            DialogResult = DialogResult.OK;
        }

        private void ShowStep(Step next)
        {
            step = next;
            back.Visible = step != Step.Project;
            first.BackgroundImage = step == Step.Game ? smw : null;
            first.Image = step == Step.Sprite ? staticIcon : null;
            second.Image = step == Step.Sprite ? dynamicIcon : null;
            firstCaption.Text = secondCaption.Text = "";
            switch (step)
            {
                case Step.Project:
                    Tips.Set(first, "Start.New");
                    Tips.Set(second, "Start.Open");
                    heading.Text = Language.Ui("Start a project");
                    first.Text = Language.Ui("New Project");
                    second.Text = Language.Ui("Open Project…");
                    firstCaption.Text = Language.Ui("Choose a game and create a sprite.");
                    secondCaption.Text = Language.Ui("Open an existing Dyxen project (.dyx).");
                    break;
                case Step.Game:
                    Tips.Set(first, "Start.SMW");
                    Tips.Set(second, "Start.DKC");
                    heading.Text = Language.Ui("Choose a game");
                    first.Text = "";
                    second.Text = "";
                    firstCaption.Text = Language.Ui("Choose a static or dynamic sprite.");
                    secondCaption.Text = Language.Ui("Create and export sprites for Donkey Kong Country 1, 2 and 3.");
                    break;
                case Step.Sprite:
                    Tips.Set(first, "Start.Static");
                    Tips.Set(second, "Start.Dynamic");
                    heading.Text = "Super Mario World";
                    first.Text = Language.Ui("Static Sprite");
                    second.Text = Language.Ui("Dynamic Sprite");
                    firstCaption.Text = Language.Ui("Use preloaded SP1–SP4 tiles without dynamic space or sprite sheet ripping. Standalone export works without Dynamic Xtreme or Hitman Tool.");
                    secondCaption.Text = Language.Ui("Rip a sprite sheet and load different graphics for each pose with Dynamic Xtreme.");
                    break;
            }
            first.AccessibleName = step == Step.Game ? "Super Mario World" : Tips.FullText(first);
            second.AccessibleName = step == Step.Game ? "Donkey Kong Country 1, 2 and 3" : Tips.FullText(second);
            ActiveControl = first;
        }

        public static new DialogResult Show(IWin32Window Owner)
        {
            using var npw = new NewProjectWindow {
                StartPosition = Owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent
            };
            Tips.Localize(npw);
            return npw.ShowDialog(Owner);
        }
    }
    public class ProjectType
    {
        int value;
        public static ProjectType Standard = new ProjectType(0);
        public static ProjectType Dynamic = new ProjectType(1);
        public static ProjectType SemiDynamic = new ProjectType(2);
        public static ProjectType Player = new ProjectType(3);

        ProjectType(int v)
        {
            value = v;
        }

        public static implicit operator ProjectType(int i)
        {
            switch (i)
            {
                case 0:
                    return Standard;
                case 1:
                    return Dynamic;
                case 2:
                    return SemiDynamic;
                default:
                    return Player;
            }
        }

        public static implicit operator int(ProjectType pt)
        {
            return pt.value;
        }
    }
}
