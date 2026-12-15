using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SMWControlibBackend.Graphics;
using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public partial class SpriteGridController : UserControl
    {
        private readonly ColoreableBorderComboBox scope = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly string[] scopeNames = ["Selection", "Current Pose", "All Poses"];

        internal void RefreshScope()
        {
            int index = Math.Max(0, scope.SelectedIndex);
            scope.Items.Clear();
            foreach (string name in scopeNames) scope.Items.Add(Language.Ui(name));
            scope.SelectedIndex = index;
        }

        private void UpdateScopeTips()
        {
            if (scope.SelectedIndex < 0) return;
            string prefix = scope.SelectedIndex switch { 1 => "Pose.", 2 => "All.", _ => "" };
            Tips.Set(moveLeft, "Canvas." + prefix + "MoveLeft");
            Tips.Set(moveRight, "Canvas." + prefix + "MoveRight");
            Tips.Set(moveUp, "Canvas." + prefix + "MoveUp");
            Tips.Set(moveDown, "Canvas." + prefix + "MoveDown");
            Tips.Set(mirrorH, "Canvas." + prefix + "FlipX");
            Tips.Set(mirrorV, "Canvas." + prefix + "FlipY");
        }

        public event Action Moved
        {
            add
            {
                spriteGrid1.Moved += value;
            }
            remove
            {
                spriteGrid1.Moved -= value;
            }
        }
        public List<TileMask> Tiles
        {
            set
            {
                spriteGrid1.Tiles = value;
            }
        }
        public TileMask[] NewTiles
        {
            set
            {
                spriteGrid1.NewTiles = value;
            }
        }
        public Size MaxS { get; private set; }
        public event Action ZoomChanged, MidChanged;

        private bool showClipping = true;
        private GridPreviewColors previewColors = GridPreviewColors.Default;
        public event Action<GridPreviewColors> PreviewColorsChanged;

        internal void SetVanillaClipping(int? objectIndex, int? spriteIndex, GridPreviewColors colors)
        {
            previewColors = colors;
            showClipping = objectIndex.HasValue || spriteIndex.HasValue;
            spriteGrid1.SetVanillaClipping(objectIndex, spriteIndex, colors);
        }

        public int MidX
        {
            get
            {
                return spriteGrid1.MidX;
            }
            set
            {
                trackBar1.Value = Math.Clamp(value + VanillaClippingOverlay.OriginX, trackBar1.Minimum, trackBar1.Maximum);
            }
        }
        public int MidY
        {
            get
            {
                return spriteGrid1.MidY;
            }
            set
            {
                trackBar2.Value = Math.Clamp(240 - VanillaClippingOverlay.OriginY - value, trackBar2.Minimum, trackBar2.Maximum);
            }
        }

        public SpriteGridController()
        {
            InitializeComponent();
            scope.BackColor = cellSize.BackColor;
            scope.ForeColor = cellSize.ForeColor;
            scope.BorderColor = cellSize.BorderColor;
            scope.FlatStyle = cellSize.FlatStyle;
            scope.Font = cellSize.Font;
            panel4.Visible = panel6.Visible = false;
            panel5.Dock = DockStyle.None;
            panel5.BackgroundImageLayout = ImageLayout.Stretch;
            panel3.Controls.Add(scope);
            scope.SelectedIndexChanged += (_, _) => UpdateScopeTips();
            RefreshScope();
            Tips.Set(scope, "Canvas.Scope");
            Tips.Set(settings, "Canvas.Settings");
            Tips.Set(cellSize, "Canvas.CellSize");
            Tips.Set(zoom, "Canvas.Zoom");
            Tips.Set(grid, "Canvas.Grid");
            Tips.Set(trackBar1, "Canvas.PivotX");
            Tips.Set(trackBar2, "Canvas.PivotY");
            spriteGrid1.MidChanged += midChange;
            spriteGrid1.SizeChanged += sizeChanged;
            SizeChanged += sizeChanged;
            grid.Checked = spriteGrid1.ActivateGrid;
            grid.CheckedChanged += checkedChanged;
            settings.Click += click;
            grid.Checked = true;
            trackBar1.ValueChanged += tb1ValueChanged;
            trackBar2.ValueChanged += tb2ValueChanged;
            trackBar1.Value = 136;
            trackBar2.Value = 120;
            zoom.SelectedIndexChanged += selectedIndexChanged;
            zoom.SelectedIndex = 1;
            cellSize.SelectedIndexChanged += cellSizeSelectedIndexChanged;
            cellSize.SelectedIndex = 3;
            moveLeft.Click += moveLeftClick;
            moveUp.Click += moveUpClick;
            moveDown.Click += moveDownClick;
            moveRight.Click += moveRightClick;
            mirrorH.Click += mirrorHClick;
            mirrorV.Click += mirrorVClick;
        }

        private void midChange()
        {
            MidChanged?.Invoke();
        }

        public void MoveLeft() => Transform(-spriteGrid1.GridAccuracy, 0);
        public void MoveUp() => Transform(0, -spriteGrid1.GridAccuracy);
        public void MoveDown() => Transform(0, spriteGrid1.GridAccuracy);
        public void MoveRight() => Transform(spriteGrid1.GridAccuracy, 0);

        private void Transform(int dx, int dy, bool flipX = false, bool flipY = false)
        {
            if (scope.SelectedIndex > 0)
            {
                var outside = spriteGrid1.TransformPoses(scope.SelectedIndex == 2, dx, dy, flipX, flipY);
                if (outside != null)
                    MessageBox.Show(this, Language.Ui("Pose {0} would extend outside the canvas. Nothing was changed.", outside.Name),
                        Language.Ui("Warning"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (flipX || flipY)
                spriteGrid1.Mirror(flipX, flipY);
            else
                spriteGrid1.MoveSelection(dx, dy);
        }

        private void mirrorHClick(object sender, EventArgs e)
        {
            Transform(0, 0, flipX: true);
        }

        private void mirrorVClick(object sender, EventArgs e)
        {
            Transform(0, 0, flipY: true);
        }

        private void moveLeftClick(object sender, EventArgs e)
        {
            MoveLeft();
        }
        private void moveUpClick(object sender, EventArgs e)
        {
            MoveUp();
        }
        private void moveDownClick(object sender, EventArgs e)
        {
            MoveDown();
        }
        private void moveRightClick(object sender, EventArgs e)
        {
            MoveRight();
        }

        Zoom[] cellSizes = { 1, 2, 4, 8, 16 };
        private void cellSizeSelectedIndexChanged(object sender, EventArgs e)
        {
            spriteGrid1.GridAccuracy = cellSizes[cellSize.SelectedIndex];
        }

        public void AdaptSize()
        {
            MaximumSize = new Size(spriteGrid1.MaximumSize.Width + trackBar2.Width + 8,
                spriteGrid1.MaximumSize.Height + panel2.Height
                + trackBar1.Height + panel3.Height + 8);
            MaxS = MaximumSize;
        }

        private void selectedIndexChanged(object sender, EventArgs e)
        {
            spriteGrid1.Zoom = zoom.SelectedIndex + 1;
            spriteGrid1.Size = new Size(spriteGrid1.MaximumSize.Width,
                spriteGrid1.MaximumSize.Height);
            AdaptSize();
            ZoomChanged?.Invoke();
        }

        private void tb1ValueChanged(object sender, EventArgs e)
        {
            spriteGrid1.MidX = trackBar1.Value - VanillaClippingOverlay.OriginX;
        }
        private void tb2ValueChanged(object sender, EventArgs e)
        {
            spriteGrid1.MidY = 240 - VanillaClippingOverlay.OriginY - trackBar2.Value;
        }

        public void Init()
        {
            try
            {
                SpriteGridSettingsContainer set =
                    SpriteGridSettingsContainer.Deserialize(
                        "Settings/GridSettings.set");
                spriteGrid1.GridColor =
                    Color.FromArgb(set.GridColorR,
                    set.GridColorG, set.GridColorB);
                spriteGrid1.CenterSquareColor =
                    Color.FromArgb(set.CenterSquareColorR,
                    set.CenterSquareColorG, set.CenterSquareColorB);
                spriteGrid1.SelectionFillColor =
                    Color.FromArgb(set.SelectionRectangleColorR,
                    set.SelectionRectangleColorG,
                    set.SelectionRectangleColorB);
                spriteGrid1.SelectionBorderColor =
                    Color.FromArgb(set.SelectedTilesColorR,
                    set.SelectedTilesColorG, set.SelectedTilesColorB);
                spriteGrid1.BackgroundColor = Color.FromArgb(set.BackgroundColorR,
                    set.BackgroundColorG, set.BackgroundColorB);
                spriteGrid1.ActivateCenterSquare =
                    set.EnableCenterSquare;
                spriteGrid1.GridTypeUsed = set.GridType;
            }
            catch { }
            selectedIndexChanged(null, null);
        }
        private void click(object sender, EventArgs e)
        {
            if (SpriteGridSettings.Show(ParentForm,
                spriteGrid1.GridColor,
                spriteGrid1.CenterSquareColor, 
                spriteGrid1.SelectionFillColor,
                spriteGrid1.SelectionBorderColor, 
                previewColors,
                spriteGrid1.ActivateCenterSquare,
                spriteGrid1.GridTypeUsed, out var colors, showClipping) == DialogResult.OK)
            {
                spriteGrid1.GridColor = 
                    SpriteGridSettings.GridColor;
                spriteGrid1.CenterSquareColor =
                    SpriteGridSettings.CenterSquareColor;
                spriteGrid1.SelectionFillColor =
                    SpriteGridSettings.SelectionRectangleColor;
                spriteGrid1.SelectionBorderColor =
                    SpriteGridSettings.SelectedTilesColor;
                spriteGrid1.ActivateCenterSquare =
                    SpriteGridSettings.EnableCenterSquare;
                spriteGrid1.GridTypeUsed = (int)SpriteGridSettings.Type;

                SpriteGridSettingsContainer ser =
                    new SpriteGridSettingsContainer
                    {
                        GridColorR =
                        SpriteGridSettings.GridColor.R,
                        GridColorG =
                        SpriteGridSettings.GridColor.G,
                        GridColorB =
                        SpriteGridSettings.GridColor.B,
                        CenterSquareColorR =
                        SpriteGridSettings.CenterSquareColor.R,
                        CenterSquareColorG =
                        SpriteGridSettings.CenterSquareColor.G,
                        CenterSquareColorB =
                        SpriteGridSettings.CenterSquareColor.B,
                        SelectionRectangleColorR =
                        SpriteGridSettings.SelectionRectangleColor.R,
                        SelectionRectangleColorG =
                        SpriteGridSettings.SelectionRectangleColor.G,
                        SelectionRectangleColorB =
                        SpriteGridSettings.SelectionRectangleColor.B,
                        SelectedTilesColorR =
                        SpriteGridSettings.SelectedTilesColor.R,
                        SelectedTilesColorG =
                        SpriteGridSettings.SelectedTilesColor.G,
                        SelectedTilesColorB =
                        SpriteGridSettings.SelectedTilesColor.B,
                        BackgroundColorR =
                        spriteGrid1.BackgroundColor.R,
                        BackgroundColorG =
                        spriteGrid1.BackgroundColor.G,
                        BackgroundColorB =
                        spriteGrid1.BackgroundColor.B,
                        EnableCenterSquare =
                        SpriteGridSettings.EnableCenterSquare,
                        GridType = (int)SpriteGridSettings.Type
                    };
                ser.Serialize("Settings/GridSettings.set");
                if (colors != previewColors) PreviewColorsChanged?.Invoke(colors);
            }
        }

        private void checkedChanged(object sender, EventArgs e)
        {
            spriteGrid1.ActivateGrid = grid.Checked;
        }
        internal SpriteGrid Canvas => spriteGrid1;

        public void DeleteSelection()
        {
            spriteGrid1.DeleteSelection();
        }
        private void sizeChanged(object sender, EventArgs e)
        {
            int mw = Math.Max(spriteGrid1.Width + trackBar2.Width + 9,
                Math.Max(panel3.Width, panel2.Width));
            int mh = spriteGrid1.Height + trackBar1.Height + panel2.Height +
                panel3.Height + 9;

            MaximumSize = new Size(mw, mh);
            trackBar1.Width = spriteGrid1.Width + 12;
            trackBar2.Height = spriteGrid1.Height + 12;
            // The rounded background belongs to the six icon buttons only.
            int gap = LogicalToDeviceUnits(12);
            int pad = LogicalToDeviceUnits(5);
            scope.Width = LogicalToDeviceUnits(136);
            panel5.Size = LogicalToDeviceUnits(panel5.BackgroundImage.Size);
            int total = scope.Width + gap + panel5.Width;
            bool wrap = Width < total + 2 * pad;
            int top = wrap ? scope.Height + pad : 0;
            panel3.Height = panel5.Height + 2 * pad + top;
            scope.Left = (Width - (wrap ? scope.Width : total)) / 2;
            scope.Top = wrap ? pad : (panel3.Height - scope.Height) / 2;
            panel5.Left = wrap ? (Width - panel5.Width) / 2 : scope.Right + gap;
            panel5.Top = pad + top;
            foreach (Control button in panel5.Controls)
                button.Top = (panel5.Height - button.Height) / 2;
        }

        public void ReDraw()
        {
            spriteGrid1.ReDraw();
        }
    }
}
