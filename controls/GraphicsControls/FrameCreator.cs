using System;
using System.Collections.Generic;
using System.Windows.Forms;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class FrameCreator : UserControl
    {
        public event Action<Frame> FrameAdded, FrameDeleted;
        List<Frame> frames;

        public Frame[] Frames
        {
            get
            {
                return frames.ToArray();
            }
        }

        private Frame selectedFrame;
        public Frame SelectedFrame
        {
            get
            {
                return selectedFrame;
            }
            private set
            {
                selectedFrame = value;
                SelectionChanged?.Invoke();
            }
        }
        public event Action SelectionChanged;

        public FrameCreator()
        {
            InitializeComponent();
            Tips.Set(frameSelector, "Frames.Select");
            Tips.Set(create, "Frames.New");
            Tips.Set(delete, "Frames.Delete");
            Tips.Set(settings, "Frames.Info");
            frames = new List<Frame>();
            create.Click += createClick;
            delete.Click += deleteClick;
            settings.Click += settingsClick;
            SelectedFrame = null;
            frameSelector.SelectedIndexChanged += selectedIndexChanged;
        }

        public void LoadProjectFrames(Frame[] projFrames)
        {
            frames.Clear();

            foreach(Frame f in projFrames)
            {
                frames.Add(f);
            }
            SelectedFrame = null;
            refreshFrames();
            if (frames.Count > 0) frameSelector.SelectedIndex = 0;
        }

        public void AddFrames(List<Frame> newFrames, int w, int h, int pivotX = 0, int pivotY = 0)
        {
            foreach(Frame f in newFrames)
            {
                f.MidX = pivotX;
                f.MidY = pivotY;
                foreach (TileMask tm in f.Tiles)
                {
                    tm.XDisp = (tm.XDisp - w) + 136 * 2;
                    tm.YDisp = (tm.YDisp - h) + 120 * 2 + 2;
                }
                frames.Add(f);
            }
            refreshFrames();

            foreach(Frame f in frames)
            {
                SelectedFrame = f;
                SelectedFrame.GetBitmap();
            }

            if (SelectedFrame == null && frames != null && frames.Count > 0) 
                SelectedFrame = frames[0];
        }

        public void ChangeMid(int MidX, int MidY)
        {
            foreach(Frame f in frames)
            {
                f.MidX = MidX;
                f.MidY = MidY;
            }
        }

        private void settingsClick(object sender, EventArgs e)
        {
            if (frames == null || frames.Count <= 0)
            {
                MessageBox.Show(Language.Ui("You must create a frame first."), Language.Ui("Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Frame[] framesArr = frames.ToArray();
            if (FramesSettingsDialog.Show(ParentForm, framesArr)
                == DialogResult.OK)
            {
                frames.Clear();
                for (int i = 0; i < framesArr.Length; i++)
                {
                    frames.Add(framesArr[i]);
                }
                refreshFrames();
            }
        }

        private void selectedIndexChanged(object sender, EventArgs e)
        {
            if (frameSelector.SelectedItem.GetType() == typeof(Frame))
                SelectedFrame = (Frame)frameSelector.SelectedItem;
            else
                SelectedFrame = null;
        }

        private void createClick(object sender, EventArgs e)
        {
            if (NewFrameDialog.Show(ParentForm, frames)
                == DialogResult.OK)
            {
                FrameAdded?.Invoke(frames[frames.Count - 1]);
                refreshFrames();
                if(NewFrameDialog.AutoSelect)
                {
                    frameSelector.SelectedIndex = frames.Count - 1;
                }
            }
        }
        private void deleteClick(object sender, EventArgs e)
        {
            if (SelectedFrame != null)
            {
                int i = frames.IndexOf(SelectedFrame);
                FrameDeleted?.Invoke(SelectedFrame);
                frames.Remove(SelectedFrame);
                if (frames.Count == 0)
                {
                    SelectedFrame = null;
                }
                else
                {
                    if (i >= frames.Count)
                    {
                        i = frames.Count - 1;
                    }
                    SelectedFrame = frames[i];
                }
                refreshFrames();
            }
        }
        private void refreshFrames()
        {
            frameSelector.Items.Clear();
            foreach (Frame f in frames)
            {
                frameSelector.Items.Add(f);
            }
            if (SelectedFrame != null)
                frameSelector.SelectedItem = SelectedFrame;
        }

    }
}
