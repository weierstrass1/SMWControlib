using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Interaction;
using SMWControlibBackend.Graphics;
using System.Text.RegularExpressions;
using SMWControlibBackend.Logic;
using System.Text;

using SMWControlibBackend;

namespace SMWControlibControls.InteractionControls
{
    public partial class InteractionMenu : UserControl
    {
        List<Frame> frames;
        Frame selectedFrame;
        List<HitBox> shareWithAllList = new List<HitBox>();
        List<HitBox> shareWithTemp;
        Frame latestSharewith;
        public Frame SelectedFrame
        {
            get
            {
                return selectedFrame;
            }
            private set
            {
                selectedFrame = value;
                if (selectedFrame != null && selectedFrame.HitBoxes != null &&
                    selectedFrame.HitBoxes.Count > 0)
                {
                    SelectedHitBox = selectedFrame.HitBoxes[0];
                }
                else
                {
                    SelectedHitBox = null;
                }
                FrameSelectionChanged?.Invoke();
            }
        }
        HitBox selectedHitBox;
        public HitBox SelectedHitBox
        {
            get
            {
                return selectedHitBox;
            }
            private set
            {
                selectedHitBox = value;
                RefreshCallbacks();
                HitboxSelectionChanged?.Invoke();
            }
        }
        InteractionPoint selectedInteractionPoint;
        public InteractionPoint SelectedInteractionPoint
        {
            get
            {
                return selectedInteractionPoint;
            }
            private set
            {
                selectedInteractionPoint = value;
                InteractionPointSelectionChanged?.Invoke();
            }
        }

        public event Action FrameSelectionChanged,
            HitboxSelectionChanged, InteractionPointSelectionChanged;
        public event Action<bool> OptionChanged;
        public event Action<Color> BorderColorChanged, FillColorChanged,
            IPColorChanged;
        public event Action<int> ZoomChanged, CellSizeChanged;
        public event Action<string> AddText, DelText;

        public InteractionMenu()
        {
            InitializeComponent();
            Tips.Set(frameSelector, "Interaction.Frame");
            Tips.Set(hbSelector, "Interaction.Hitbox");
            Tips.Set(dontShareRadioButton, "Interaction.Independent");
            Tips.Set(shareAllRadioButton, "Interaction.ShareAll");
            Tips.Set(shareWithRadioButton, "Interaction.ShareWith");
            Tips.Set(shareSelector, "Interaction.Source");
            Tips.Set(createHB, "Interaction.New");
            Tips.Set(deleteHB, "Interaction.Delete");
            Tips.Set(zoom, "Interaction.Zoom");
            Tips.Set(cellSize, "Interaction.CellSize");
            Tips.Set(borderC, "Interaction.Border");
            Tips.Set(fillC, "Interaction.Fill");
            Tips.Set(useCallbacks, "Interaction.Callbacks");
            Tips.Set(collisionCallback, "Interaction.Collision", "Interaction.NewCallback");
            Tips.Set(nonCollisionCallback, "Interaction.NonCollision", "Interaction.NewCallback");
            Tips.Set(grid, "Canvas.Grid");
            actionSelectorHB.SelectedIndex = 0;
            actionSelectorHB.SelectedIndexChanged += actionSelectorHBSelectedIndexChanged;
            frameSelector.SelectedIndexChanged += frameSelectorSelectedIndexChanged;
            hbSelector.SelectedIndexChanged += hbSelectorSelectedIndexChanged;
            ipSelector.SelectedIndexChanged += ipSelectorSelectedIndexChanged;
            createHB.Click += createHBClick;
            createIP.Click += createIPClick;
            tabControl1.SelectedIndexChanged += tabSelectedIndexChanged;
            borderC.DoubleClick += borderCDoubleClick;
            fillC.DoubleClick += fillCDoubleClick;
            ipColor.DoubleClick += ipColorDoubleClick;
            newAct.Click += newActClick;
            delAct.Click += delActClick;
            dontShareRadioButton.CheckedChanged += dontShareRadioButtonCheckedChanged;
            shareAllRadioButton.CheckedChanged += shareAllRadioButtonCheckedChanged;
            shareWithRadioButton.CheckedChanged += shareWithRadioButtonCheckedChanged;
            shareSelector.SelectedIndexChanged += shareSelectorSelectedIndexChanged;
            deleteHB.Click += deleteHBClick;

            zoom.SelectedIndexChanged += zoomSelectedIndexChanged;
            cellSize.SelectedIndexChanged += cellSizeSelectedIndexChanged;
            ipType.SelectedIndex = 1;
            zoom.SelectedIndex = 2;
            cellSize.SelectedIndex = 3;
            tabControl1.TabPages.Remove(tabPage2);
            AddCallbackControls();
        }

        private readonly CheckBox useCallbacks = new() { Text = "Use callbacks", AutoSize = true };
        private readonly ComboBox collisionCallback = new() { Width = 184 };
        private readonly ComboBox nonCollisionCallback = new() { Width = 184 };
        private bool updatingCallbacks;
        private const string DefaultCollision = "(Default: CheckBounce)";
        private const string DefaultNonCollision = "(Default: CheckPlayerIsAbove)";
        private const string NewCallback = "Create callback…";

        public bool UseHitmanCallbacks
        {
            get => useCallbacks.Checked;
            set => useCallbacks.Checked = value;
        }

        private void AddCallbackControls()
        {
            actionSelectorHB.Visible = newAct.Visible = delAct.Visible = renameAct.Visible = label2.Visible = false;
            useCallbacks.Location = new Point(11, 151);
            tabPage1.Controls.Add(useCallbacks);
            AddCallbackSelector(collisionCallback, "On player collision", DefaultCollision, 175);
            AddCallbackSelector(nonCollisionCallback, "On player non-collision", DefaultNonCollision, 224);
            foreach (Control control in new Control[] { label4, label23, checkBox7, label6, checkBox1, label5,
                checkBox8, label7, checkBox2, label24, checkBox3, label8, onlyOnce, label9, radioButton1, label25 })
                control.Top += 36;
            useCallbacks.CheckedChanged += (_, _) => RefreshCallbacks();
            RefreshCallbacks();
        }

        private void AddCallbackSelector(ComboBox combo, string caption, string defaultValue, int top)
        {
            tabPage1.Controls.Add(new Label { Text = caption, AutoSize = true, Location = new Point(11, top) });
            combo.Location = new Point(11, top + 19);
            combo.MaxLength = 80;
            combo.Items.Add(defaultValue);
            combo.Items.AddRange(RectangleHitBox.HitmanRoutines);
            combo.Items.Add(NewCallback);
            combo.FormattingEnabled = true;
            combo.Format += (_, e) =>
            {
                if (Equals(e.ListItem, NewCallback)) e.Value = Language.Ui(NewCallback);
            };
            combo.DropDown += (_, _) =>
            {
                if (frames == null) return;
                foreach (var box in frames.SelectMany(frame => frame.HitBoxes).OfType<RectangleHitBox>())
                {
                    AddCallbackChoice(combo, box.OnPlayerCollision);
                    AddCallbackChoice(combo, box.OnPlayerNonCollision);
                }
            };
            combo.Validating += (_, args) =>
            {
                if (!combo.Enabled || combo.Text == defaultValue || Equals(combo.SelectedItem, NewCallback) || string.IsNullOrWhiteSpace(combo.Text) ||
                    RectangleHitBox.IsCallbackName(combo.Text.Trim())) return;
                args.Cancel = true;
                MessageBox.Show(this, Language.Ui("Use an ASM label with letters, digits or underscores."), Language.Ui("Invalid callback"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            void SaveSelection()
            {
                if (updatingCallbacks || !combo.Enabled || Equals(combo.SelectedItem, NewCallback) || SelectedHitBox is not RectangleHitBox box) return;
                string value = combo.Text.Trim();
                if (value == defaultValue || value.Length == 0) value = null;
                if (value != null && !RectangleHitBox.IsCallbackName(value)) return;
                if (combo == collisionCallback) box.OnPlayerCollision = value;
                else box.OnPlayerNonCollision = value;
                AddCallbackChoice(combo, value);
            }
            combo.Validated += (_, _) => SaveSelection();
            combo.SelectedIndexChanged += (_, _) => SaveSelection();
            combo.SelectionChangeCommitted += (_, _) =>
            {
                if (!Equals(combo.SelectedItem, NewCallback)) return;
                RefreshCallbacks();
                string callback = PromptForCallback();
                if (callback == null) return;
                AddCallbackChoice(combo, callback);
                combo.SelectedItem = callback;
                SaveSelection();
            };
            tabPage1.Controls.Add(combo);
        }

        private static void AddCallbackChoice(ComboBox combo, string name)
        {
            if (RectangleHitBox.IsCallbackName(name) && !combo.Items.Contains(name))
                combo.Items.Insert(combo.Items.Count - 1, name);
        }

        private string PromptForCallback()
        {
            using var dialog = new Form
            {
                Text = "New Hitman callback", StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(320, 112), FormBorderStyle = FormBorderStyle.FixedDialog,
                ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false
            };
            var label = new Label { Text = "ASM label (letters, digits or underscores)", AutoSize = true, Location = new Point(12, 10) };
            var name = new TextBox { MaxLength = 80, Width = 296, Location = new Point(12, 33) };
            var create = new Button { Text = "Create", Enabled = false, DialogResult = DialogResult.OK, Location = new Point(152, 72) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(233, 72) };
            Tips.Set(name, "Interaction.CallbackName");
            Tips.Set(create, "Interaction.CreateCallback");
            name.TextChanged += (_, _) => create.Enabled = RectangleHitBox.IsCallbackName(name.Text.Trim()) &&
                !RectangleHitBox.HitmanRoutines.Contains(name.Text.Trim(), StringComparer.OrdinalIgnoreCase);
            dialog.Controls.AddRange(new Control[] { label, name, create, cancel });
            dialog.AcceptButton = create;
            dialog.CancelButton = cancel;
            Tips.Localize(dialog);
            return dialog.ShowDialog(this) == DialogResult.OK ? name.Text.Trim() : null;
        }

        private void RefreshCallbacks()
        {
            updatingCallbacks = true;
            var box = SelectedHitBox as RectangleHitBox;
            collisionCallback.Enabled = nonCollisionCallback.Enabled = UseHitmanCallbacks && box != null;
            collisionCallback.Text = box?.OnPlayerCollision ?? DefaultCollision;
            nonCollisionCallback.Text = box?.OnPlayerNonCollision ?? DefaultNonCollision;
            updatingCallbacks = false;
        }

        private void actionSelectorHBSelectedIndexChanged(object sender, EventArgs e)
        {
            if (SelectedHitBox != null)
                SelectedHitBox.ActionName = 
                    actionSelectorHB.SelectedItem.ToString();
        }

        public string GetActionString(string Code)
        {
            GetActions(Code);
            string[] s = GetActionNames();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append("dw " + s[i] + "\n\t");
            }
            return sb.ToString();
        }

        private bool syncingSharing;
        internal bool SharingAll => shareAllRadioButton.Checked;

        internal void SyncSharing(bool all, List<HitBox> boxes)
        {
            syncingSharing = true;
            try
            {
                shareWithTemp = null;
                latestSharewith = null;
                shareWithAllList = all ? boxes : null;
                canChange = false;
                if (all) shareAllRadioButton.Checked = true;
                else dontShareRadioButton.Checked = true;
            }
            finally { syncingSharing = false; }
        }

        private void dontShareRadioButtonCheckedChanged(object sender, EventArgs e)
        {
            if (syncingSharing) return;
            if (selectedFrame != null) selectedFrame.MustShare = false;
        }

        private void deleteHBClick(object sender, EventArgs e)
        {
            if (selectedFrame != null && SelectedHitBox != null) 
            {
                int ind = hbSelector.SelectedIndex;
                if (selectedFrame.HitBoxes.Contains(SelectedHitBox))
                {
                    selectedFrame.HitBoxes.Remove(SelectedHitBox);
                }

                hbSelector.Items.Clear();
                foreach (HitBox hb in selectedFrame.HitBoxes)
                {
                    hbSelector.Items.Add(hb);
                }
                if (hbSelector.Items.Count > 0)
                {
                    if (hbSelector.Items.Count <= ind)
                    {
                        ind = hbSelector.Items.Count - 1;
                    }
                    hbSelector.SelectedIndex = ind;
                }
                else
                {
                    SelectedHitBox = null;
                }
            }
        }

        private void shareSelectorSelectedIndexChanged(object sender, EventArgs e)
        {
            if (shareSelector.Enabled && selectedFrame != null && 
                shareSelector.SelectedItem != null)  
            {
                if (shareWithTemp != null && latestSharewith != null) 
                {
                    latestSharewith.HitBoxes = shareWithTemp;
                }
                shareWithTemp = ((Frame)shareSelector.SelectedItem).HitBoxes;
                selectedFrame.ShareWith = (Frame)shareSelector.SelectedItem;
                latestSharewith = (Frame)shareSelector.SelectedItem;
            }
        }

        private void shareAllRadioButtonCheckedChanged(object sender, EventArgs e)
        {
            if (syncingSharing) return;
            if (shareAllRadioButton.Checked)
            {
                if (selectedFrame != null && frames != null && frames.Count > 0)
                {
                    foreach (Frame f in frames)
                    {
                        f.HitBoxes = selectedFrame.HitBoxes;
                        f.ShareWith = null;
                        f.MustShare = false;
                    }
                    shareWithAllList = selectedFrame.HitBoxes;
                }
            }
            else
            {
                if (selectedFrame != null && frames != null && frames.Count > 0)
                {
                    foreach (Frame f in frames)
                    {
                        if (f != selectedFrame)
                        {
                            f.HitBoxes = new List<HitBox>();
                            foreach (HitBox h in selectedFrame.HitBoxes)
                            {
                                f.HitBoxes.Add(h.Clone());
                            }
                            f.ShareWith = null;
                        }
                    }
                }
            }
        }

        private void delActClick(object sender, EventArgs e)
        {
            string str = "";
            if (actionSelectorHB.SelectedItem.GetType() == typeof(string))
                str = (string)actionSelectorHB.SelectedItem;
            else
                str = ((HitBoxAction)actionSelectorHB.SelectedItem).Name;

            DelText?.Invoke(str);
        }

        public string[] GetActionNames()
        {
            string[] names = new string[actionSelectorHB.Items.Count];
            int i = 0;
            foreach (var ob in actionSelectorHB.Items)
            {
                if (ob.GetType() == typeof(string)) names[i] = (string)ob;
                else names[i] = ((HitBoxAction)ob).Name;
                i++;
            }
            return names;
        }

        private const string ActionTemplate = "\n\n;>Action\n;### Action rep1 ###\nrep1:\n\tLDX !SpriteIndex\n"+
            ";Here you can write your action code\nRTS\n;>End Action\n";

        public static string BuildActionCode(string name) => ActionTemplate.Replace("rep1", name);

        private void newActClick(object sender, EventArgs e)
        {
            string[] names = GetActionNames();
            if (NewHitboxInteractionActionDialog.Show(ParentForm, names) == DialogResult.OK)
            {
                AddText?.Invoke(BuildActionCode(NewHitboxInteractionActionDialog.NewName));
                if (NewHitboxInteractionActionDialog.Autoselect) 
                {
                    foreach(var ob in actionSelectorHB.Items)
                    {
                        if (ob.GetType() == typeof(string)) 
                        {
                            if ((string)ob == NewHitboxInteractionActionDialog.NewName)
                            {
                                actionSelectorHB.SelectedIndex = actionSelectorHB.Items.IndexOf(ob);
                                break;
                            }
                        }
                        else if (((HitBoxAction)ob).Name == NewHitboxInteractionActionDialog.NewName)
                        {
                            actionSelectorHB.SelectedIndex = actionSelectorHB.Items.IndexOf(ob);
                            break;
                        }
                    }
                }
            }
        }

        string actionDetector = @";>Action( |\t)*(\r\n|\n)(|.*(\r\n|\n))*[a-zA-Z_]+[a-zA-Z_\d.]*\:( |\t)*(\r\n|\n)(|.*(\r\n|\n))*;>End Action";
        public void GetActions(string code)
        {
            int ind = actionSelectorHB.SelectedIndex;
            MatchCollection ms = Regex.Matches(code, actionDetector);
            actionSelectorHB.Items.Clear();
            actionSelectorHB.Items.Add("DefaultAction");
            foreach (Match m in ms)
            {
                actionSelectorHB.Items.Add(new HitBoxAction(m));
            }

            string[] names = new string[actionSelectorHB.Items.Count];
            int i = 0;
            foreach (var ob in actionSelectorHB.Items)
            {
                if (ob.GetType() == typeof(string)) names[i] = (string)ob;
                else names[i] = ((HitBoxAction)ob).Name;
                i++;
            }

            if (ind >= actionSelectorHB.Items.Count) ind = actionSelectorHB.Items.Count - 1;

            actionSelectorHB.SelectedIndex = ind;

            if (frames == null || frames.Count <= 0) return;
            bool found = false;
            foreach (Frame f in frames)
            {
                foreach (HitBox hb in f.HitBoxes)
                {
                    found = false;
                    for (i = 0; i < names.Length; i++)
                    {
                        if (hb.ActionName == names[i])
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        hb.ActionName = (string)actionSelectorHB.Items[0];
                    }
                }
            }
        }

        Zoom[] cellSizes = { 1, 2, 4, 8, 16 };
        private void cellSizeSelectedIndexChanged(object sender, EventArgs e)
        {
            CellSizeChanged?.Invoke(cellSizes[cellSize.SelectedIndex]);
        }

        private void zoomSelectedIndexChanged(object sender, EventArgs e)
        {
            ZoomChanged?.Invoke(zoom.SelectedIndex + 1);
        }

        bool canChange = false;
        private void shareWithRadioButtonCheckedChanged(object sender, EventArgs e)
        {
            shareSelector.Enabled = shareWithRadioButton.Checked;
            if (syncingSharing) return;
            if (shareWithRadioButton.Checked && selectedFrame != null
                && shareSelector.SelectedItem != null)
            {
                if (selectedFrame.ShareWith == null)
                    selectedFrame.ShareWith = (Frame)shareSelector.SelectedItem;
                latestSharewith = (Frame)shareSelector.SelectedItem;
                shareWithTemp = ((Frame)shareSelector.SelectedItem).HitBoxes;
                selectedFrame.MustShare = true;
                ((Frame)shareSelector.SelectedItem).HitBoxes = selectedFrame.HitBoxes;
                canChange = true;
            }
            else if (!shareWithRadioButton.Checked && selectedFrame != null
                && shareSelector.SelectedItem != null && canChange)
            {
                selectedFrame.HitBoxes = new List<HitBox>();
                selectedFrame.MustShare = false;
                foreach (HitBox hb in ((Frame)shareSelector.SelectedItem).HitBoxes)
                {
                    selectedFrame.HitBoxes.Add(hb.Clone());
                }
                canChange = false;
            }
        }

        private void ipColorDoubleClick(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog(ParentForm) == DialogResult.OK)
            {
                if (colorDialog1.Color == Color.FromArgb(1, 1, 1))
                    colorDialog1.Color = Color.FromArgb(0, 0, 0);

                ipColor.BackColor = colorDialog1.Color;
                IPColorChanged?.Invoke(ipColor.BackColor);
            }
        }

        private void fillCDoubleClick(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog(ParentForm) == DialogResult.OK)
            {
                if (colorDialog1.Color == Color.FromArgb(1, 1, 1))
                    colorDialog1.Color = Color.FromArgb(0, 0, 0);

                fillC.BackColor = colorDialog1.Color;
                FillColorChanged?.Invoke(fillC.BackColor);
            }
        }

        private void borderCDoubleClick(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog(ParentForm) == DialogResult.OK)
            {
                if (colorDialog1.Color == Color.FromArgb(1, 1, 1))
                    colorDialog1.Color = Color.FromArgb(0, 0, 0);

                borderC.BackColor = colorDialog1.Color;
                BorderColorChanged?.Invoke(borderC.BackColor);
            }
        }

        private void tabSelectedIndexChanged(object sender, EventArgs e)
        {
            OptionChanged?.Invoke(tabControl1.SelectedIndex == 0);
        }

        private void ipSelectorSelectedIndexChanged(object sender, EventArgs e)
        {
            if (SelectedFrame == null) return;
            if (ipSelector.SelectedItem.GetType() == typeof(InteractionPoint))
                SelectedInteractionPoint = (InteractionPoint)ipSelector.SelectedItem;
            else
                SelectedInteractionPoint = null;
        }

        private void createIPClick(object sender, EventArgs e)
        {
            if (SelectedFrame == null)
            {
                MessageBox.Show(Language.Ui("You must create a frame first."),
                       Language.Ui("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (NewInteractionPointDialog.Show(ParentForm, SelectedFrame)
                == DialogResult.OK)
            {
                refreshIP();
                HitBox h = selectedFrame.InteractionPoints[SelectedFrame.InteractionPoints.Count - 1];
                h.FrontColor = Color.FromArgb(120, ipColor.BackColor);
                if (NewInteractionPointDialog.AutoSelect)
                {
                    ipSelector.SelectedIndex = SelectedFrame.InteractionPoints.Count - 1;
                }
            }
        }

        private void frameSelectorSelectedIndexChanged(object sender, EventArgs e)
        {
            canChange = false;
            latestSharewith = null;
            shareWithTemp = null;
            if (frameSelector.SelectedItem.GetType() == typeof(Frame))
            {
                SelectedFrame = (Frame)frameSelector.SelectedItem;
                if (!selectedFrame.MustShare)
                {
                    if (shareWithRadioButton.Checked)
                        dontShareRadioButton.Checked = true;
                    selectedFrame.ShareWith = null;
                }
            }
            else
                SelectedFrame = null;
            refreshHB();
            if (SelectedFrame.HitBoxes.Count > 0)
                hbSelector.SelectedIndex = 0;
            refreshIP();
            if (SelectedFrame.InteractionPoints.Count > 0)
                ipSelector.SelectedIndex = 0;

            shareSelector.Items.Clear();
            if (frameSelector.Items == null || frameSelector.Items.Count <= 0)
            {
                shareWithRadioButton.Enabled = false;
                label22.Enabled = false;
                shareSelector.Enabled = false;
                if (shareWithRadioButton.Checked) 
                    dontShareRadioButton.Checked = true;
                selectedFrame.ShareWith = null;
                return;
            }
            foreach(Frame f in frameSelector.Items)
            {
                if (f != SelectedFrame)
                {
                    shareSelector.Items.Add(f);
                }
            }

            if (shareSelector.Items == null || shareSelector.Items.Count <= 0)
            {
                shareWithRadioButton.Enabled = false;
                label22.Enabled = false;
                shareSelector.Enabled = false;
                if (shareWithRadioButton.Checked)
                    dontShareRadioButton.Checked = true;
                selectedFrame.ShareWith = null;
            }
            else if (selectedFrame.MustShare) 
            {
                shareWithRadioButton.Enabled = true;
                label22.Enabled = true;
                if (selectedFrame.ShareWith == null)
                {
                    shareSelector.SelectedIndex = 0;
                    if (shareWithRadioButton.Checked)
                        dontShareRadioButton.Checked = true;
                }
                else
                {
                    canChange = true;
                    bool found = false;
                    foreach (Frame f in shareSelector.Items)
                    {
                        if(f == selectedFrame.ShareWith)
                        {
                            shareSelector.SelectedItem = f;
                            shareWithRadioButton.Checked = true;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        shareSelector.SelectedIndex = 0;
                    }
                }
                shareSelector.Enabled = shareWithRadioButton.Checked;
            }
            else
            {
                shareSelector.SelectedIndex = 0;
                if (shareWithRadioButton.Checked)
                    dontShareRadioButton.Checked = true;
            }

        }

        public void UpdateFrameList(Frame[] Frames)
        {
            if (Frames == null || Frames.Length <= 0) 
            {
                frames = null;
                SelectedFrame = null;
                hbSelector.Items.Clear();
                ipSelector.Items.Clear();
                shareWithRadioButton.Enabled = false;
                label22.Enabled = false;
                shareSelector.Enabled = false;
                if (shareWithRadioButton.Checked)
                    dontShareRadioButton.Checked = true;
                if (selectedFrame != null) selectedFrame.ShareWith = null;
                return;
            }

            frames = Frames.ToList();
            Frame fr = SelectedFrame;
            frameSelector.Items.Clear();

            foreach(Frame f in frames)
            {
                frameSelector.Items.Add(f);
                if (shareAllRadioButton.Checked && shareWithAllList != null) 
                {
                    f.HitBoxes = shareWithAllList;
                }
            }

            if (frameSelector.Items != null
                && frameSelector.Items.Count > 0
                && SelectedFrame != null
                && frameSelector.Items.Contains(SelectedFrame))
                frameSelector.SelectedItem = SelectedFrame;
            else
                frameSelector.SelectedIndex = 0;
        }

        private void hbSelectorSelectedIndexChanged(object sender, EventArgs e)
        {
            if (SelectedFrame == null) return;
            if (hbSelector.SelectedItem.GetType().IsSubclassOf(typeof(HitBox)))
            {
                SelectedHitBox = (HitBox)hbSelector.SelectedItem;
                borderC.BackColor = selectedHitBox.BorderColor;
                fillC.BackColor = Color.FromArgb(255, selectedHitBox.FrontColor);
            }
            else
                SelectedHitBox = null;

            if (SelectedHitBox != null)
            {
                foreach (var s in actionSelectorHB.Items)
                {
                    if (SelectedHitBox.ActionName == s.ToString())
                    {
                        actionSelectorHB.SelectedItem = s;
                        break;
                    }
                }
            }
        }

        private void createHBClick(object sender, EventArgs e)
        {
            if (SelectedFrame == null)
            {
                MessageBox.Show(Language.Ui("You must create a frame first."),
                       Language.Ui("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (NewHitboxDiaglog.Show(ParentForm, SelectedFrame)
                == DialogResult.OK)
            {
                refreshHB();
                HitBox h = selectedFrame.HitBoxes[SelectedFrame.HitBoxes.Count - 1];
                h.BorderColor = borderC.BackColor;
                h.FrontColor = Color.FromArgb(120, fillC.BackColor);
                if (NewHitboxDiaglog.AutoSelect)
                {
                    hbSelector.SelectedIndex = SelectedFrame.HitBoxes.Count - 1;
                }
            }
        }

        private void refreshHB()
        {
            hbSelector.Items.Clear();
            if (SelectedFrame == null || SelectedFrame.HitBoxes.Count <= 0)
                return;
            foreach (HitBox f in SelectedFrame.HitBoxes)
            {
                hbSelector.Items.Add(f);
            }
            if (SelectedHitBox != null)
                hbSelector.SelectedItem = SelectedHitBox;

            hbSelector.Refresh();
        }

        private void refreshIP()
        {
            ipSelector.Items.Clear();
            if (SelectedFrame == null || SelectedFrame.InteractionPoints.Count <= 0)
                return;
            foreach (InteractionPoint f in SelectedFrame.InteractionPoints)
            {
                ipSelector.Items.Add(f);
            }
            if (SelectedInteractionPoint != null)
                ipSelector.SelectedItem = SelectedInteractionPoint;

            ipSelector.Refresh();
        }
    }
}
