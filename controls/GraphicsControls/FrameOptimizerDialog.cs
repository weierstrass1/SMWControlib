using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SearchStatus = TileOptimizer.TileOptimizer.SearchStatus;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class FrameOptimizerDialog : Form
    {
        private static readonly int[] PoseTimeLimits = { 5, 10, 20, 30, 45, 60, 300, 600 };
        private string baseName;
        private Bitmap[] bitmaps;
        private TileReuseIndex reuse;
        private int _currentBP;
        private CancellationTokenSource activeRun;
        private bool closeRequested;
        private readonly List<string> limitedPoses = new List<string>();
        private readonly List<Frame> pendingFrames = new List<Frame>();
        private List<Frame> newFrames;
        int mx, my;
        Dictionary<Int32, byte> pal;
        Stopwatch sw;
        ulong totaltime;
        private int currentBP 
        { 
            get => _currentBP; 
            set

            {
                if (value < bitmaps.Length)
                {
                    _currentBP = value;
                    using (Graphics g = Graphics.FromImage(frameShower.Image))
                    {
                        g.Clear(Color.FromArgb(0, 0, 0, 0));
                        g.DrawImage(bitmaps[currentBP], new Point(
                            (frameShower.Width - bitmaps[currentBP].Width) / 2,
                            (frameShower.Height - bitmaps[currentBP].Height) / 2));
                    }
                    frameShower.Refresh();
                }
            } 
        }
        public FrameOptimizerDialog(Bitmap[] bps, List<Frame> nF, int Mx, int My, Dictionary<Int32, byte> p, string name)
        {
            InitializeComponent();
            for (int i = 0; i < poseSeconds.Items.Count; i++)
                poseSeconds.Items[i] = Language.Ui((string)poseSeconds.Items[i]);
            Tips.Set(hweight, "Ripper.Heuristic");
            Tips.Set(poseSeconds, "Ripper.TimeLimit");
            Tips.Set(acrossPoses, "Ripper.SharedTiles");
            Tips.Set(run, "Ripper.Run");
            Tips.Set(cancel, "Ripper.Cancel");
            Tips.Set(frameCounter, "Ripper.Progress");
            Tips.Set(frameShower, "Ripper.Progress");
            frameShower.Image = new Bitmap(frameShower.Width, frameShower.Height);
            mx = Mx;
            my = My;
            pal = p;
            baseName = name;
            newFrames = nF;
            bitmaps = bps;
            currentBP = 0;

            poseSeconds.SelectedIndex = Array.IndexOf(PoseTimeLimits, 60);
            hweight.SelectedIndex = 0;

            hweight.Enabled = true;

            acrossPoses.CheckedChanged += (_, _) => reuse = null;
            run.Click += runClick;
            frameCounter.Text = Language.Ui("Frame:") + " " + (currentBP + 1) + "/" + bitmaps.Length;
            totaltime = 0;
            sw = new Stopwatch();
            FormClosing += formClosing;
            cancel.Click += cancelClick;
        }

        private void cancelClick(object sender, EventArgs e)
        {
            if (activeRun != null)
                RequestCancellation(close: true);
            else
                Close();
        }

        private void formClosing(object sender, FormClosingEventArgs e)
        {
            if (activeRun != null)
            {
                e.Cancel = true;
                RequestCancellation(close: true);
            }
            else if (DialogResult != DialogResult.OK)
            {
                pendingFrames.Clear();
            }
        }

        private void RequestCancellation(bool close)
        {
            closeRequested |= close;
            run.Enabled = false;
            if (closeRequested) cancel.Enabled = false;
            var source = activeRun;
            if (source != null && !source.IsCancellationRequested)
                source.Cancel();
        }

        private async void runClick(object sender, EventArgs e)
        {
            if (activeRun != null)
            {
                RequestCancellation(close: false);
                return;
            }

            bool finished = false;
            Exception error = null;
            TimeSpan searchTime = TimeSpan.FromSeconds(PoseTimeLimits[poseSeconds.SelectedIndex]);
            float heuristicWeight = 1 + hweight.SelectedIndex / 10f;
            using (var source = new CancellationTokenSource())
            {
                activeRun = source;
                CancellationToken token = source.Token;
                run.Text = Language.Ui("Stop");
                Tips.Set(run, "Ripper.Stop");
                SetParametersEnabled(false);
                try
                {
                    if (reuse == null)
                    {
                        bool shared = acrossPoses.Checked;
                        frameCounter.Text = Language.Ui("Indexing tiles\u2026");
                        Tips.Set(frameCounter, "Ripper.Indexing");
                        var progress = new Progress<int>(count =>
                        {
                            if (activeRun == source && reuse == null && !token.IsCancellationRequested)
                                frameCounter.Text = Language.Ui("Indexing tiles:") + $" {count}/{bitmaps.Length}";
                        });
                        reuse = await Task.Run(() => new TileReuseIndex(bitmaps, pal, token, progress, shared));
                    }
                    Tips.Set(frameCounter, "Ripper.Progress");
                    frameCounter.Text = Language.Ui("Frame:") + $" {currentBP + 1}/{bitmaps.Length}";
                    while (!token.IsCancellationRequested)
                    {
                        var bitmap = bitmaps[currentBP];
                        var name = baseName + currentBP;
                        var size = DynamicSpriteSizeDialog.DynSize;
                        var palette = ColorPalette.SelectedPalette;
                        sw.Restart();
                        var result = await Task.Run(() =>
                        {
                            try
                            {
                                Frame frame = ImageProcessor.FromSpriteSheetToFrames(
                                    bitmap, mx, my, pal, name, size, palette, searchTime, token, out SearchStatus status,
                                    heuristicWeight, reuse, currentBP);
                                return (Frame: frame, Status: status);
                            }
                            catch (OperationCanceledException) when (token.IsCancellationRequested)
                            {
                                return (Frame: (Frame)null, Status: default(SearchStatus));
                            }
                        });
                        // Stop can also arrive after the worker finishes, before the UI resumes.
                        if (token.IsCancellationRequested) break;
                        pendingFrames.Add(result.Frame);
                        if (result.Status == SearchStatus.BestFound)
                            limitedPoses.Add((currentBP + 1).ToString());
                        totaltime += (ulong)sw.ElapsedMilliseconds;
                        if (currentBP == bitmaps.Length - 1)
                        {
                            finished = true;
                            break;
                        }

                        currentBP++;
                        frameCounter.Text = Language.Ui("Frame:") + " " + (currentBP + 1) + "/" + bitmaps.Length +
                            " " + Language.Ui("Estimated:") + " " + ((totaltime * (ulong)(bitmaps.Length - currentBP)) / (ulong)currentBP / 1000) +
                            " s | " + Language.Ui("Limited:") + " " + limitedPoses.Count;
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    frameCounter.Text = Language.Ui("Frame:") + $" {currentBP + 1}/{bitmaps.Length}";
                }
                catch (Exception ex)
                {
                    error = ex;
                    Trace.TraceError(ex.ToString());
                }
                finally
                {
                    sw.Stop();
                    activeRun = null;
                }
            }

            if (closeRequested)
            {
                pendingFrames.Clear();
                DialogResult = DialogResult.Cancel;
                return;
            }
            if (finished)
            {
                if (limitedPoses.Count > 0)
                {
                    int shown = Math.Min(limitedPoses.Count, 12);
                    string summary = string.Join(", ", limitedPoses.GetRange(0, shown));
                    MessageBox.Show(this, Language.Ui("{0} pose(s) reached the search time limit. The best complete coverage was used. Poses: {1}",
                        limitedPoses.Count, summary + (shown < limitedPoses.Count ? ", ..." : "")), Language.Ui("Sprite Ripper"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                newFrames.AddRange(pendingFrames);
                DialogResult = DialogResult.OK;
                return;
            }

            SetParametersEnabled(true);
            run.Enabled = true;
            run.Text = Language.Ui("Continue");
            Tips.Set(run, "Ripper.Continue");
            if (error != null)
                MessageBox.Show(this, error.Message, Language.Ui("Sprite Ripper"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void SetParametersEnabled(bool enabled)
        {
            acrossPoses.Enabled = enabled;
            poseSeconds.Enabled = enabled;
            hweight.Enabled = enabled;
        }

        public static new DialogResult Show(IWin32Window Owner, Bitmap[] bps, List<Frame> nF, int Mx, int My, Dictionary<Int32, byte> p, string name)
        {
            using var fod = new FrameOptimizerDialog(bps, nF, Mx, My, p, name);

            Tips.Localize(fod);
            return fod.ShowDialog(Owner);
        }
    }
}
