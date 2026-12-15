using SMWControlibBackend.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using SMWControlibBackend.Graphics.Frames;
using System.Drawing;
using System.Windows.Forms;

using SMWControlibBackend;

namespace SMWControlibControls.GraphicsControls
{
    public enum GridType { Dotted = 0, Lined = 1, Dashed = 2};
    public partial class SpriteGrid : Panel
    {
        private bool[,,] nonDirties;
        private Bitmap[,,] grids;
        private List<TileMask> selection;

        private readonly record struct TileState(TileMask Tile, int X, int Y, int? MirrorX, int? MirrorY,
            bool FlipX, bool FlipY, PaletteId Palette, bool Global, bool Selected);

        // Only paste can replace the pose's graphics. Keep the previous buffer by reference.
        private sealed record Snapshot(TileState[] Tiles, Frame Pose, byte[] Graphics, DynamicSize Size, bool Dynamic)
        {
            public History[] Participants;
            public Action<bool> Apply;
        }
        private sealed class History
        {
            public readonly List<Snapshot> Undo = new(), Redo = new();
        }

        private readonly ConditionalWeakTable<List<TileMask>, History> histories = new();
        private Snapshot dragStart;

        private Snapshot CaptureTiles(Frame pose = null) => new(
            Tiles.Select(t => new TileState(t, t.XDisp / t.Zoom, t.YDisp / t.Zoom,
                t.MirroredXOffset, t.MirroredYOffset, t.FlipX, t.FlipY, t.Palette,
                t.UsesGlobalGraphics, t.IsSelected)).ToArray(),
            pose, pose?.GFX, pose?.DynSize, pose?.Dynamic ?? false);

        private void Remember(Snapshot before)
        {
            var history = histories.GetOrCreateValue(Tiles);
            Record(history, before);
        }

        private static void Record(History history, Snapshot before)
        {
            if (history.Undo.Count == 100) DiscardThrough(history.Undo, 0, false);
            DiscardThrough(history.Redo, history.Redo.Count - 1, true);
            history.Undo.Add(before);
        }

        // A discarded shared step cannot be replayed on just one of its poses.
        private static void DiscardThrough(List<Snapshot> stack, int index, bool redo)
        {
            if (index < 0) return;
            var removed = stack.GetRange(0, index + 1);
            stack.RemoveRange(0, index + 1);
            foreach (var step in removed)
            {
                if (step.Participants == null) continue;
                foreach (var participant in step.Participants)
                {
                    var other = redo ? participant.Redo : participant.Undo;
                    DiscardThrough(other, other.FindIndex(item => ReferenceEquals(item, step)), redo);
                }
            }
        }

        public bool RestoreEdit(bool redo)
        {
            if (moving || selecting || Tiles == null || !histories.TryGetValue(Tiles, out var history))
                return false;
            var from = redo ? history.Redo : history.Undo;
            var to = redo ? history.Undo : history.Redo;
            if (from.Count == 0) return false;
            var state = from[^1];
            if (state.Participants != null)
            {
                foreach (var participant in state.Participants)
                {
                    var source = redo ? participant.Redo : participant.Undo;
                    if (source.Count > 0 && ReferenceEquals(source[^1], state)) continue;
                    MessageBox.Show(this, Language.Ui("Resolve the newer edits in the other poses first."), Language.Ui("Warning"));
                    return true;
                }
                foreach (var participant in state.Participants)
                {
                    var source = redo ? participant.Redo : participant.Undo;
                    source.RemoveAt(source.Count - 1);
                    (redo ? participant.Undo : participant.Redo).Add(state);
                }
                state.Apply(redo);
                return true;
            }
            from.RemoveAt(from.Count - 1);
            to.Add(CaptureTiles(state.Pose));

            if (state.Pose != null)
            {
                state.Pose.GFX = state.Graphics;
                state.Pose.DynSize = state.Size;
                state.Pose.Dynamic = state.Dynamic;
            }
            deselect();
            foreach (var t in Tiles) t.RemoveDirtyEvent();
            Tiles.Clear();
            foreach (var item in state.Tiles)
            {
                var t = item.Tile;
                t.RestoreDirtyEvent();
                t.Zoom = zoom;
                t.XDisp = item.X * zoom;
                t.YDisp = item.Y * zoom;
                t.MirroredXOffset = item.MirrorX;
                t.MirroredYOffset = item.MirrorY;
                t.FlipX = item.FlipX;
                t.FlipY = item.FlipY;
                t.Palette = item.Palette;
                t.UsesGlobalGraphics = item.Global;
                Tiles.Add(t);
                if (item.Selected)
                {
                    t.IsSelected = true;
                    t.IsDirty += isDirty;
                    selection.Add(t);
                }
            }
            canSelect = selection.Count == 0;
            Moved?.Invoke();
            ReDraw();
            buildSelectionBox();
            return true;
        }

        private List<TileMask> tiles;
        public List<TileMask> Tiles
        {
            private get
            {
                return tiles;
            }
            set
            {
                FinishDrag();
                selecting = false;
                canSelect = true;
                tiles = value;
                deselect();
                applyZoom(zoom);
            }
        }

        public TileMask[] NewTiles { private get; set; }

        private Zoom gridAccuracy = 8;
        public int GridAccuracy
        {
            get
            {
                return gridAccuracy;
            }
            set
            {
                gridAccuracy = value;
                buildGrid();
            }
        }

        private Color selectionFillColor = SystemColors.WindowFrame;
        public Color SelectionFillColor
        {
            get
            {
                return selectionFillColor;
            }
            set
            {
                selectionFillColor = value;
                buildSelectionBox();
                ReDraw();
            }
        }

        private Color centerSquareColor = SystemColors.WindowFrame;
        public Color CenterSquareColor
        {
            get
            {
                return centerSquareColor;
            }
            set
            {
                centerSquareColor = value;
                buildCenterSquare();
                ReDraw();
            }
        }

        private Color selectionBorderColor = SystemColors.AppWorkspace;
        public Color SelectionBorderColor
        {
            get
            {
                return selectionBorderColor;
            }
            set
            {
                selectionBorderColor = value;
                buildSelectionBox();
                ReDraw();
            }
        }

        private Color backgroundColor = Color.FromArgb(232, 232, 255);
        public Color BackgroundColor
        {
            get
            {
                return backgroundColor;
            }
            set
            {
                backgroundColor = value;
                ReDraw();
            }
        }
        private Color gridColor = SystemColors.ControlLightLight;
        public Color GridColor
        {
            get
            {
                return gridColor;
            }
            set
            {
                gridColor = value;
                nonDirties = new bool[20, 20, 3];
                buildGrid();
                ReDraw();
            }
        }
        private GridType gridTypeUsed;
        public int GridTypeUsed
        {   get
            {
                return (int)gridTypeUsed;
            }
            set
            {
                switch(value)
                {
                    case 0:
                        gridTypeUsed = GridType.Dotted;
                        break;
                    case 1:
                        gridTypeUsed = GridType.Lined;
                        break;
                    default:
                        gridTypeUsed = GridType.Dashed;
                        break;
                }
                buildGrid();
                ReDraw();
            }
        }

        private Zoom zoom = 1;
        public int Zoom
        {
            get
            {
                return zoom;
            }
            set
            {
                if (zoom != value)
                {
                    applyZoom(value);
                }
            }
        }
        private void applyZoom(int value)
        {
            zoom = value;
            MaximumSize = new Size((256 * zoom) + 6,
                (240 * zoom) + 6);
            if (Tiles != null)
            {
                foreach (TileMask tm in Tiles)
                {
                    tm.XDisp /= tm.Zoom;
                    tm.YDisp /= tm.Zoom;
                    tm.Zoom = zoom;
                    tm.XDisp *= tm.Zoom;
                    tm.YDisp *= tm.Zoom;
                }
            }
            buildGrid();
            ReDraw();
        }

        private bool activateCenterSquare = true;
        public bool ActivateCenterSquare
        {
            get
            {
                return activateCenterSquare;
            }
            set
            {
                activateCenterSquare = value;
                if (ActivateCenterSquare)
                {
                    centerSquare.Image = centerSquareImg;
                }
                else
                {
                    centerSquare.Image = new Bitmap(Width, Height);
                }
            }
        }

        private bool activateGrid = true;
        public bool ActivateGrid
        {
            get
            {
                return activateGrid;
            }
            set
            {
                activateGrid = value;
                if(activateGrid)
                {
                    buildGrid();
                }
                else
                {
                    gridBox.Image = new Bitmap(Width, Height);
                }
            }
        }

        private int midX = 0, midY = 0;
        private int? objectClipping, spriteClipping;
        private GridPreviewColors previewColors;

        internal void SetVanillaClipping(int? objectIndex, int? spriteIndex, GridPreviewColors colors)
        {
            objectClipping = objectIndex;
            spriteClipping = spriteIndex;
            bool recolor = previewColors != colors;
            previewColors = colors;
            buildCenterSquare();
            if (recolor) ReDraw();
        }
        public event Action MidChanged;
        public int MidX
        {
            get
            {
                return midX;
            }
            set
            {
                midX = value;
                buildCenterSquare();
                MidChanged?.Invoke();
            }
        }

        public int MidY
        {
            get
            {
                return midY;
            }
            set
            {
                midY = value;
                buildCenterSquare();
                MidChanged?.Invoke();
            }
        }

        private bool canSelect = true, selecting = false, moving = false;
        private int selStartX = 0, selStartY = 0;
        private int selEndX = 0, selEndY = 0;
        private int counter = 0;
        private int dMinx = 0, dMiny = 0;
        private int dMaxx = 0, dMaxy = 0;
        private PictureBox baseImage, gridBox, centerSquare, 
            selectionBox;
        public Control ToolTipControl { get { return selectionBox; } }
        private Bitmap gridBoxImg, centerSquareImg;
        private int wheelDelta;
        public Action Moved;
        public SpriteGrid()
        {
            InitializeComponent();
            SetStyle(ControlStyles.Selectable, true);
            TabStop = false;
            SizeChanged += spriteGrid_SizeChanged;
            ColorPalette.SelectedGlobalPaletteChange += 
                colorPalette_SelectedGlobalPaletteChange;
            ColorPalette.GlobalPalletesChangeExcecuted += 
                colorPalette_GlobalPalletesChange;
            ColorPalette.OneGlobalPaletteChange += 
                colorPalette_OneGlobalPaletteChange;
            cursorPosition.Parent = this;
            Tips.Set(cursorPosition, "Canvas.Cursor", "Canvas.Origin");

            cursorPosition.Location = new Point(0, 0);
            baseImage = new PictureBox
            {
                Margin = new Padding(0, 0, 0, 0),
                Padding = new Padding(0, 0, 0, 0),
                Parent = this,
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            gridBox = new PictureBox
            {
                Margin = new Padding(0, 0, 0, 0),
                Padding = new Padding(0, 0, 0, 0),
                Parent = this,
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            gridBox.BringToFront();
            centerSquare = new PictureBox
            {
                Margin = new Padding(0, 0, 0, 0),
                Padding = new Padding(0, 0, 0, 0),
                Parent = gridBox,
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            selectionBox = new PictureBox
            {
                Margin = new Padding(0, 0, 0, 0),
                Padding = new Padding(0, 0, 0, 0),
                Parent = centerSquare,
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            selectionBox.Click += spriteGrid_Click;
            selectionBox.MouseLeave += (_, _) => wheelDelta = 0;
            selectionBox.MouseDown += spriteGrid_MouseDown;
            selectionBox.MouseMove += spriteGrid_MouseMove;
            selectionBox.MouseUp += spriteGrid_MouseUp;
            SizeChanged += sizeChanged;
        }

        private void sizeChanged(object sender, EventArgs e)
        {
            buildGrid();
            ReDraw();
        }

        private void spriteGrid_MouseDown(object sender, MouseEventArgs e)
        {
            int X = e.X;
            int Y = e.Y;

            if (canSelect && e.Button == MouseButtons.Left)
            {
                selecting = true;
                selStartX = X;
                selStartY = Y;
                selEndX = X;
                selEndY = Y;
                select();
            }
            else if (e.Button == MouseButtons.Left)
            {
                selStartX = X;
                selStartY = Y;
                selEndX = X;
                selEndY = Y;
                if (intoSelection())
                {
                    getDiffPos();
                    moving = true;
                    move();
                }
                else
                {
                    deselect();
                    canSelect = true;
                    selecting = true;
                    selStartX = X;
                    selStartY = Y;
                    selEndX = X;
                    selEndY = Y;
                    select();
                }
            }
            else
            {
                deselect();
                canSelect = true;
            }
            ReDraw();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (selection == null || selection.Count == 0 || moving || selecting ||
                !ClientRectangle.Contains(e.Location))
            {
                base.OnMouseWheel(e);
                return;
            }

            if (e is HandledMouseEventArgs handled) handled.Handled = true;
            wheelDelta += e.Delta;
            int steps = wheelDelta / SystemInformation.MouseWheelScrollDelta;
            wheelDelta %= SystemInformation.MouseWheelScrollDelta;
            int direction = Math.Sign(steps);
            Snapshot before = null;

            // Walk from the destination end so selected tiles never pass each other.
            for (int step = 0; step < Math.Abs(steps); step++)
            {
                bool changed = false;
                for (int i = direction > 0 ? Tiles.Count - 2 : 1; i >= 0 && i < Tiles.Count; i -= direction)
                {
                    int next = i + direction;
                    if (!Tiles[i].IsSelected || Tiles[next].IsSelected) continue;
                    before ??= CaptureTiles();
                    (Tiles[i], Tiles[next]) = (Tiles[next], Tiles[i]);
                    changed = true;
                }
                if (!changed) break;
            }

            if (before == null) return;
            Remember(before);
            Moved?.Invoke();
            ReDraw();
        }

        private void spriteGrid_MouseMove(object sender, MouseEventArgs e)
        {
            if (!Focused) Focus();
            int X = e.X;
            int Y = e.Y;

            int zacc = gridAccuracy * zoom;
            int accX = (X / zacc) * zacc;
            int accY = (Y / zacc) * zacc;
            int posx = (accX / zoom) - 128;
            int posy = 112 - (accY / zoom);
            string sx = Convert.ToString(posx, 16);
            if (sx.Length <= 1) sx = "0" + sx;
            sx = sx.Substring(sx.Length - 2, 2);
            sx = sx.ToUpper();
            sx = "$" + sx;
            string sy = Convert.ToString(posy, 16);
            if (sy.Length <= 1) sy = "0" + sy;
            sy = sy.Substring(sy.Length - 2, 2);
            sy = sy.ToUpper();
            sy = "$" + sy;

            cursorPosition.Text = "X: " + sx + " - Y: " + sy;
            int newX = 0, newY = 0;
            if (posy >= 0) newY = Height - cursorPosition.Height;
            if (posx < 0) newX = Width - cursorPosition.Width;
            if (BorderStyle != BorderStyle.None)
            {
                if (newX > 0) newX -= 4;
                if (newY != 0) newY -= 4;
            }
            cursorPosition.Location = new Point(newX, newY);
            if (canSelect && selecting)
            {
                selEndX = X;
                selEndY = Y;
                select();
                ReDraw();
            }
            else if(moving)
            {
                selEndX = X;
                selEndY = Y;
                move();
            }
        }
        private void spriteGrid_MouseUp(object sender, MouseEventArgs e)
        {
            int X = e.X;
            int Y = e.Y;

            if (canSelect && selecting)
            {
                selecting = false;
                canSelect = false;
                selEndX = X;
                selEndY = Y;
                select();
                ReDraw();
                if (selection == null || selection.Count == 0)
                    canSelect = true;
            }
            else if (moving)
            {
                selEndX = X;
                selEndY = Y;
                move();
                FinishDrag();
            }
        }

        private void FinishDrag()
        {
            moving = false;
            if (dragStart == null) return;
            if (dragStart.Tiles.Any(s => s.X != s.Tile.XDisp / s.Tile.Zoom || s.Y != s.Tile.YDisp / s.Tile.Zoom))
                Remember(dragStart);
            dragStart = null;
        }

        public void Mirror(bool FlipX, bool FlipY)
        {
            if (selection == null || selection.Count <= 0 || (!FlipX && !FlipY)) return;
            Remember(CaptureTiles());
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (TileMask tm in selection)
            {
                if (tm.XDisp < minX)
                {
                    minX = tm.XDisp;
                }
                if (tm.YDisp < minY)
                {
                    minY = tm.YDisp;
                }
                maxX = Math.Max(maxX, tm.XDisp + tm.Size * zoom);
                maxY = Math.Max(maxY, tm.YDisp + tm.Size * zoom);
            }

            foreach (TileMask tm in selection)
            {
                if(FlipX)
                {
                    int x = minX + maxX - tm.XDisp - tm.Size * zoom;
                    tm.MirroredXOffset -= (x - tm.XDisp) / zoom;
                    tm.XDisp = x;
                    tm.FlipX = !tm.FlipX;
                }
                if (FlipY)
                {
                    int y = minY + maxY - tm.YDisp - tm.Size * zoom;
                    tm.MirroredYOffset -= (y - tm.YDisp) / zoom;
                    tm.YDisp = y;
                    tm.FlipY = !tm.FlipY;
                }
            }
            Moved?.Invoke();
            ReDraw();
            buildSelectionBox();
        }

        public void MoveSelection(int x, int y)
        {
            if (selection == null || selection.Count <= 0) return;
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (TileMask tm in selection)
            {
                if (tm.XDisp < minX)
                {
                    minX = tm.XDisp;
                }
                if (tm.YDisp < minY)
                {
                    minY = tm.YDisp;
                }
                if (tm.XDisp + tm.Size * zoom > maxX)
                {
                    maxX = tm.XDisp + tm.Size * zoom;
                }
                if (tm.YDisp + tm.Size * zoom > maxY)
                {
                    maxY = tm.YDisp + tm.Size * zoom;
                }
            }

            int xZoom = x * Zoom;
            int yZoom = y * Zoom;
            int w = maxX - minX;
            int h = maxY - minY;

            int dfx = minX + xZoom + w;
            if (dfx > Width) dfx -= Width;
            else dfx = 0;

            int dfx2 = minX + xZoom;
            if (dfx2 < 0) dfx2 *= -1;
            else dfx2 = 0;

            int dfy = minY + yZoom + h;
            if (dfy > Height) dfy -= Height;
            else dfy = 0;

            int dfy2 = minY + yZoom;
            if (dfy2 < 0) dfy2 *= -1;
            else dfy2 = 0;

            int accZoom = gridAccuracy * zoom;
            int xmin = minX + xZoom + dfx2 - dfx;
            xmin = (xmin / accZoom) * accZoom;
            int ymin = minY + yZoom + dfy2 - dfy;
            ymin = (ymin / accZoom) * accZoom;

            TranslateSelection(xmin - minX, ymin - minY);
        }
        private void move()
        {
            if (selection == null || selection.Count <= 0) return;
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (TileMask tm in selection)
            {
                if (tm.XDisp < minX)
                {
                    minX = tm.XDisp;
                }
                if (tm.YDisp < minY)
                {
                    minY = tm.YDisp;
                }
                if (tm.XDisp + tm.Size * zoom > maxX)
                {
                    maxX = tm.XDisp + tm.Size * zoom;
                }
                if (tm.YDisp + tm.Size * zoom > maxY)
                {
                    maxY = tm.YDisp + tm.Size * zoom;
                }
            }

            int dfx = selEndX + dMaxx;
            if (dfx > Width) dfx -= Width;
            else dfx = 0;

            int dfx2 = selEndX - dMinx;
            if (dfx2 < 0) dfx2 *= -1;
            else dfx2 = 0;

            int dfy = selEndY + dMaxy;
            if (dfy > Height) dfy -= Height;
            else dfy = 0;

            int dfy2 = selEndY - dMiny;
            if (dfy2 < 0) dfy2 *= -1;
            else dfy2 = 0;

            int accZoom = gridAccuracy * zoom;
            int xmin = -dMinx + selEndX + dfx2 - dfx;
            int ymin = -dMiny + selEndY + dfy2 - dfy;
            xmin = (xmin / accZoom) * accZoom;
            ymin = (ymin / accZoom) * accZoom;

            TranslateSelection(xmin - minX, ymin - minY);
        }

        private void TranslateSelection(int dx, int dy)
        {
            if (dx == 0 && dy == 0) return;
            if (moving) dragStart ??= CaptureTiles();
            else Remember(CaptureTiles());
            foreach (TileMask tm in selection)
            {
                tm.XDisp += dx;
                tm.YDisp += dy;
                tm.MirroredXOffset -= dx / zoom;
                tm.MirroredYOffset -= dy / zoom;
            }
            Moved?.Invoke();
            ReDraw();
            buildSelectionBox();
        }
        private void getDiffPos()
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (TileMask tm in selection)
            {
                if (tm.XDisp < minX)
                {
                    minX = tm.XDisp;
                }
                if (tm.YDisp < minY)
                {
                    minY = tm.YDisp;
                }
                if (tm.XDisp + tm.Size * zoom > maxX)
                {
                    maxX = tm.XDisp + tm.Size * zoom;
                }
                if (tm.YDisp + tm.Size * zoom > maxY)
                {
                    maxY = tm.YDisp + tm.Size * zoom;
                }
            }
            dMinx = selStartX - minX;
            dMiny = selStartY - minY;
            dMaxx = maxX - selStartX;
            dMaxy = maxY - selStartY;
        }
        private void deselect()
        {
            if (selection != null)
            {
                foreach (TileMask tm in selection)
                {
                    tm.IsDirty -= isDirty;
                    tm.IsSelected = false;
                }
            }
            wheelDelta = 0;
            selection = new List<TileMask>();
            buildSelectionBox();
        }
        private void select()
        {
            if (Tiles == null) return;
            deselect();

            int minX = Math.Min(selStartX, selEndX);
            int minY = Math.Min(selStartY, selEndY);
            int maxX = Math.Max(selStartX, selEndX);
            int maxY = Math.Max(selStartY, selEndY);

            minX = Math.Max(0, minX);
            minY = Math.Max(0, minY);
            maxX = Math.Min(maxX, Width - 1);
            maxY = Math.Min(maxY, Height - 1);

            foreach (TileMask tm in Tiles)
            {
                if (tm.XDisp + tm.Size * zoom > minX && tm.XDisp <= maxX &&
                    tm.YDisp + tm.Size * zoom > minY && tm.YDisp <= maxY)
                {
                    tm.IsDirty += isDirty;
                    tm.IsSelected = true;
                    selection.Add(tm);
                }
            }
            buildSelectionBox();
        }
        public ImageProcessor.TileClipboard CopySelection(Frame frame)
        {
            if (selecting || moving || selection == null || selection.Count == 0) return null;
            return new ImageProcessor.TileClipboard(frame, selection);
        }

        public bool PasteSelection(Frame frame, ImageProcessor.TileClipboard clipboard, Point point)
        {
            if (selecting || moving || !ClientRectangle.Contains(point) || Tiles != frame.Tiles)
                return false;

            int x = point.X / zoom / gridAccuracy * gridAccuracy;
            int y = point.Y / zoom / gridAccuracy * gridAccuracy;
            if (x + clipboard.Width > Math.Min(256, ClientSize.Width / zoom) ||
                y + clipboard.Height > Math.Min(240, ClientSize.Height / zoom))
            {
                MessageBox.Show(this, Language.Ui("The selection does not fit here. Move the pointer away from the edge."), Language.Ui("Paste tiles"));
                return true;
            }

            var before = CaptureTiles(frame);
            var copies = clipboard.Paste(frame);
            if (copies == null)
            {
                MessageBox.Show(this, Language.Ui("This pose has no room for the copied graphics."), Language.Ui("Paste tiles"));
                return true;
            }

            Remember(before);
            deselect();
            foreach (var t in copies)
            {
                t.Zoom = zoom;
                t.XDisp = (t.XDisp + x - clipboard.X) * zoom;
                t.YDisp = (t.YDisp + y - clipboard.Y) * zoom;
                t.MirroredXOffset -= x - clipboard.X;
                t.MirroredYOffset -= y - clipboard.Y;
                Tiles.Add(t);
                t.IsDirty += isDirty;
                t.IsSelected = true;
                selection.Add(t);
            }
            canSelect = false;
            Moved?.Invoke();
            ReDraw();
            buildSelectionBox();
            return true;
        }

        public void DeleteSelection()
        {
            if (selection != null && selection.Count > 0)
            {
                Remember(CaptureTiles());
                foreach (TileMask tm in selection)
                {
                    tm.IsDirty -= isDirty;
                    tm.IsSelected = false;
                    tm.RemoveDirtyEvent();
                    Tiles.Remove(tm);
                }
                Moved?.Invoke();
            }
            wheelDelta = 0;
            selection = new List<TileMask>();
            ReDraw();
            buildSelectionBox();
        }
        private bool intoSelection()
        {
            if (selection == null || selection.Count == 0) return false;
            if (selStartX < 0) selStartX = 0;
            else if (selStartX >= Width) selStartX = Width - 1;
            if (selStartY < 0) selStartY = 0;
            else if (selStartY >= Height) selStartY = Height - 1;

            foreach(TileMask tm in selection)
            {
                if (selStartX >= tm.XDisp && selStartX <= tm.XDisp + tm.Size * zoom &&
                    selStartY >= tm.YDisp && selStartY <= tm.YDisp + tm.Size * zoom)
                {
                    return true;
                }
            }
            return false;
        }
        private void isDirty(TileMask obj)
        {
            if (transforming) return;
            obj.GetBitmap();
            Moved?.Invoke();

            counter++;
            if (counter == selection.Count)
            {
                counter = 0;
                ReDraw();
                buildSelectionBox();
                Refresh();
            }
        }

        private void spriteGrid_Click(object sender, EventArgs e)
        {
            MouseEventArgs mea = (MouseEventArgs)e;
            if (mea.Button == MouseButtons.Right)
            {
                addTiles(mea.X, mea.Y);
                ReDraw();
            }
        }

        private void addTiles(int x, int y)
        {
            if (Tiles == null) 
            {
                MessageBox.Show(Language.Ui("You must create a new frame before adding tiles to the grid."),
                    Language.Ui("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (NewTiles == null || NewTiles.Length == 0)
                return;
            if (x >= Width) x = Width - 1;
            else if (x < 0) x = 0;
            if (y >= Height) y = Height - 1;
            else if (y < 0) y = 0;

            int gzoom = gridAccuracy * zoom;
            int xAcc = (x / gzoom) * gzoom;
            int yAcc = (y / gzoom) * gzoom;
            TileMask tmaux;
            bool cant = false;
            bool added = false;
            for (int i = 0; i < NewTiles.Length; i++)
            {
                tmaux = NewTiles[i].Clone();
                tmaux.XDisp /= tmaux.Zoom;
                tmaux.YDisp /= tmaux.Zoom;
                tmaux.XDisp *= zoom;
                tmaux.YDisp *= zoom;
                tmaux.XDisp += xAcc;
                tmaux.YDisp += yAcc;
                tmaux.Zoom = zoom;
                tmaux.Palette = ColorPalette.SelectedPalette;
                tmaux.IsSelected = false;
                if (tmaux.XDisp <= Width - tmaux.Size * zoom &&
                    tmaux.YDisp <= Height - tmaux.Size * zoom)
                {
                    if (!added) Remember(CaptureTiles());
                    Tiles.Add(tmaux);
                    added = true;
                }
                else cant = true;
            }
            if (added) Moved?.Invoke();
            if (cant)
            {
                MessageBox.Show(Language.Ui("Some tiles can't be added to the grid at this position, because They are out of the limits."),
                    Language.Ui("Warning"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        #region BuildGrid
        private void buildGrid()
        {
            switch(gridTypeUsed)
            {
                case GridType.Dotted:
                    buildPointGrid();
                    break;
                case GridType.Lined:
                    buildLineGrid();
                    break;
                default:
                    buildLittleLinesGrid();
                    break;
            }
        }

        private void buildLittleLinesGrid()
        {
            if (grids == null)
            {
                grids = new Bitmap[20, 20, 3];
                nonDirties = new bool[20, 20, 3];
            }

            if (nonDirties[gridAccuracy - 1, zoom - 1, 2])
            {
                if (ActivateGrid)
                    gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 2];
                gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
                gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 2];
                buildCenterSquare();
                buildSelectionBox();
                return;
            }

            Bitmap bp = new Bitmap(Width, Height);
            List<RectangleF> recs = new List<RectangleF>();

            int adder = gridAccuracy * zoom;

            for (int i = 0; i < Width; i += adder)
            {
                for (int j = 0; j < Height; j += 8)
                {
                    recs.Add(new RectangleF(i, j - 1, 1, 3));
                }
            }

            for (int i = 0; i < Width; i += 8)
            {
                for (int j = 0; j < Height; j += adder)
                {
                    recs.Add(new RectangleF(i - 1, j, 3, 1));
                }
            }

            using (Graphics g = Graphics.FromImage(bp))
            {
                g.FillRectangles(
                    new SolidBrush(gridColor), recs.ToArray());
            }

            grids[gridAccuracy - 1, zoom - 1, 2] = bp;
            nonDirties[gridAccuracy - 1, zoom - 1, 2] = true;
            if (ActivateGrid)
                gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 2];
            gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
            gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 2];
            buildCenterSquare();
            buildSelectionBox();
        }

        private void buildLineGrid()
        {
            if (grids == null)
            {
                grids = new Bitmap[20, 20, 3];
                nonDirties = new bool[20, 20, 3];
            }

            if (nonDirties[gridAccuracy - 1, zoom - 1, 1])
            {
                if (ActivateGrid)
                    gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 1];
                gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
                gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 1];
                buildCenterSquare();
                buildSelectionBox();
                return;
            }

            Bitmap bp = new Bitmap(Width, Height);
            List<RectangleF> recs = new List<RectangleF>();

            int adder = gridAccuracy * zoom;

            int limit = Math.Max(Width, Height);

            for (int i = 0; i < limit; i += adder)
            {
                recs.Add(new RectangleF(i, 0, 1, Height));
                recs.Add(new RectangleF(0, i, Width, 1));
            }

            using (Graphics g = Graphics.FromImage(bp))
            {
                g.FillRectangles(
                    new SolidBrush(gridColor), recs.ToArray());
            }

            grids[gridAccuracy - 1, zoom - 1, 1] = bp;
            nonDirties[gridAccuracy - 1, zoom - 1, 1] = true;
            if (ActivateGrid)
                gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 1];
            gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
            gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 1];
            buildCenterSquare();
            buildSelectionBox();
        }

        private void buildPointGrid()
        {
            if (grids == null)
            {
                grids = new Bitmap[20, 20, 3];
                nonDirties = new bool[20, 20, 3];
            }

            if (nonDirties[gridAccuracy - 1, zoom - 1, 0])
            {
                if (ActivateGrid)
                    gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 0];
                gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
                gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 0];
                buildCenterSquare();
                buildSelectionBox();
                return;
            }

            Bitmap bp = new Bitmap(Width, Height);
            List<RectangleF> recs = new List<RectangleF>();

            int adder = gridAccuracy * zoom;

            for (int i = 0; i < Width; i += adder)
            {
                for (int j = 0; j < Height; j += 4)
                {
                    recs.Add(new RectangleF(i, j, 1, 1));
                }
            }

            for (int i = 0; i < Width; i += 4)
            {
                for (int j = 0; j < Height; j += adder)
                {
                    recs.Add(new RectangleF(i, j, 1, 1));
                }
            }

            using (Graphics g = Graphics.FromImage(bp))
            {
                g.FillRectangles(
                    new SolidBrush(gridColor), recs.ToArray());
            }

            grids[gridAccuracy - 1, zoom - 1, 0] = bp;
            nonDirties[gridAccuracy - 1, zoom - 1, 0] = true;
            if (ActivateGrid)
                gridBox.Image = grids[gridAccuracy - 1, zoom - 1, 0];
            gridBox.Size = new Size(gridBox.Image.Width, gridBox.Image.Height);
            gridBoxImg = grids[gridAccuracy - 1, zoom - 1, 0];
            buildCenterSquare();
            buildSelectionBox();
        }
        #endregion

        private void buildCenterSquare()
        {
            using var p1 = new Pen(centerSquareColor);
            Bitmap newImage = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(newImage))
            {
                int pivotX = (midX + VanillaClippingOverlay.OriginX) * zoom;
                int pivotY = (midY + VanillaClippingOverlay.OriginY) * zoom;
                g.DrawRectangle(p1, VanillaClippingOverlay.OriginX * zoom, VanillaClippingOverlay.OriginY * zoom, 16 * zoom, 16 * zoom);
                g.DrawLine(p1, pivotX, 0, pivotX, newImage.Height);
                g.DrawLine(p1, 0, pivotY, newImage.Width, pivotY);
                VanillaClippingOverlay.Draw(g, zoom, objectClipping, spriteClipping, previewColors);
            }
            centerSquare.Size = new Size(Width, Height);
            centerSquareImg = newImage;

            if (ActivateCenterSquare)
                centerSquare.Image = newImage;
        }

        private void buildSelectionBox()
        {
            if (Width <= 0 || Height <= 0) return;
            if (selectionBox.Image?.Size != Size)
            {
                var previous = selectionBox.Image;
                selectionBox.Image = new Bitmap(Width, Height);
                selectionBox.Size = Size;
                previous?.Dispose();
            }

            using var g = Graphics.FromImage(selectionBox.Image);
            g.Clear(Color.Transparent);
            if (selection?.Count > 0)
            {
                Tips.Set(selectionBox, "Canvas.Selection", "Canvas.Copy", "Canvas.Undo", "Canvas.Redo");
                using var pen = new Pen(SelectionBorderColor);
                foreach (var tile in selection)
                    g.DrawRectangle(pen, tile.XDisp, tile.YDisp, tile.Size * zoom, tile.Size * zoom);
            }
            else
                Tips.Set(selectionBox, "Canvas.Place", "Canvas.Select", "Canvas.Paste");

            if (selecting)
            {
                using var brush = new SolidBrush(Color.FromArgb(96, SelectionFillColor));
                int left = Math.Max(0, Math.Min(selStartX, selEndX));
                int top = Math.Max(0, Math.Min(selStartY, selEndY));
                int right = Math.Min(Width - 1, Math.Max(selStartX, selEndX));
                int bottom = Math.Min(Height - 1, Math.Max(selStartY, selEndY));
                g.FillRectangle(brush, left, top, right - left, bottom - top);
            }
            selectionBox.Invalidate();
        }

        public void ReDraw()
        {
            if (Width <= 0 || Height <= 0) return;
            if (grids == null) buildGrid();
            if (baseImage.Image?.Size != Size)
            {
                var previous = baseImage.Image;
                baseImage.Image = new Bitmap(Width, Height);
                baseImage.Size = Size;
                BackgroundImage = baseImage.Image;
                previous?.Dispose();
            }

            using var g = Graphics.FromImage(baseImage.Image);
            if (previewColors == null) g.Clear(BackgroundColor);
            else previewColors.DrawBackground(g, Width, Height, zoom);
            if (Tiles != null)
                foreach (var tile in Tiles)
                    g.DrawImage(tile.GetBitmap(), tile.XDisp, tile.YDisp);
            Invalidate(true);
        }

        private void spriteGrid_SizeChanged(object sender, EventArgs e)
        {
            nonDirties = new bool[20, 20, 3];
            buildGrid();
            ReDraw();
        }

        private void colorPalette_OneGlobalPaletteChange(PaletteId obj)
        {
            ReDraw();
            buildSelectionBox();
        }

        private void colorPalette_GlobalPalletesChange()
        {
            buildSelectionBox();
            ReDraw();
        }

        private void colorPalette_SelectedGlobalPaletteChange()
        {
            var palette = ColorPalette.SelectedPalette;
            if (selection != null && selection.Any(t => t.UseGlobalPalette && t.Palette != palette))
            {
                Remember(CaptureTiles());
                foreach (var t in selection)
                    if (t.UseGlobalPalette) t.Palette = palette;
                Moved?.Invoke();
            }
            ReDraw();
            buildSelectionBox();
        }
        protected override void OnPaint(PaintEventArgs pe)
        {
            base.OnPaint(pe);
        }
    }
}
