using System.Drawing;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using SMWControlibBackend;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Graphics.Frames;
using SMWControlibBackend.Interaction;
using SMWControlibBackend.Logic;
using SMWControlibControls.GraphicsControls;
using SMWControlibControls.InteractionControls;
using SMWControlibControls.LogicControls;

using SMWControlibControls;

namespace TestWindows
{
    public partial class testwindows : Form
    {
        string projectPath = null;
        private const int DefaultPivot = 8;
        private int objectClipping, spriteClipping;
        private bool dkcProject;
        private readonly TableLayoutPanel frameClipping;
        private readonly ToolStripMenuItem loadFromSprite;
        private const string GridColorsPath = "Settings/GridPreviewColors.json";
        private readonly List<(ComboBox Objects, ComboBox Sprites)> clippingSelectors = new();
        private GridPreviewColors previewColors = GridPreviewColors.Default;
        private SpriteExportOptions lastExportOptions;
        private string projectPixiJson;
        private HitmanSpriteProperty[] projectHitmanProperties;
        private string lastExportDirectory;
        private string projectCode = string.Empty;
        private bool lockedExportFlipX, lockedExportFlipY, exportFlipX = true, exportFlipY;
        public testwindows()
        {
            InitializeComponent();
            Tips.Set(paletteButton1, "Frames.LoadPalette");
            Tips.Set(paletteBox1, "Frames.Palette");
            Tips.Set(gfxButton1, "Graphics.LoadSP1");
            Tips.Set(gfxButton2, "Graphics.LoadSP2");
            Tips.Set(gfxButton4, "Graphics.LoadSP3");
            Tips.Set(gfxButton3, "Graphics.LoadSP4");
            Tips.Set(gfxButton6, "Graphics.LoadDynamic");
            Tips.Set(spriteGFXBox1, "Graphics.SP12", "Graphics.Select");
            Tips.Set(spriteGFXBox2, "Graphics.SP34", "Graphics.Select");
            Tips.Set(spriteGFXBox3, "Graphics.Dynamic", "Graphics.Select");
            Tips.Set(spritesheet, "Frames.Ripper");
            resizeableSpriteGridController1.MidChanged += midChanged;
            gfxButton1.Target = spriteGFXBox1;
            gfxButton2.Target = spriteGFXBox1;
            gfxButton3.Target = spriteGFXBox2;
            gfxButton4.Target = spriteGFXBox2;
            gfxButton6.Target = spriteGFXBox3;
            try
            {
                spriteGFXBox1.LoadGFX("./Resources/GFX00.bin", 0);
                spriteGFXBox1.LoadGFX("./Resources/GFX01.bin", 64);
                spriteGFXBox2.LoadGFX("./Resources/GFX13.bin", 0);
                spriteGFXBox2.LoadGFX("./Resources/GFX09.bin", 64);
                spriteGFXBox3.LoadGFX("./Resources/GFX13.bin", 0);
                spriteGFXBox3.LoadGFX("./Resources/GFX09.bin", 64);
            }
            catch
            {
            }
            spriteGFXBox1.SelectionChanged += selectionChanged;
            spriteGFXBox2.SelectionChanged += selectionChanged;
            spriteGFXBox3.SelectionChanged += selectionChanged;
            paletteButton1.target = paletteBox1;
            frameCreator1.SelectionChanged += frameCreator1_SelectionChanged;
            spriteGFXBox1.GraphicsLoaded += graphicsLoaded;
            spriteGFXBox2.GraphicsLoaded += graphicsLoaded;
            tabControl1.SelectedIndexChanged += selectedIndexChanged;
            animationEditor1.AddClick += addClick;
            animationEditor1.AnimationChanged += animationChanged;
            resizeableSpriteGridController1.Moved += ResizeableSpriteGridController1_Moved;
            animationPlayer1.TimeChanged += playerTimeChanged;
            animationCreator1.SelectionChanged += animationCreatorSelectionChanged;
            interactionMenu1.FrameSelectionChanged += interactionMenuFrameSelectionChanged;
            interactionMenu1.HitboxSelectionChanged += interactionMenu1HitboxSelectionChanged;
            interactionMenu1.InteractionPointSelectionChanged += interactionMenuInteractionPointSelectionChanged;
            interactionMenu1.OptionChanged += interactionMenuOptionChanged;
            interactionMenu1.BorderColorChanged += interactionMenuBorderColorChanged;
            interactionMenu1.FillColorChanged += interactionMenuFillColorChanged;
            interactionMenu1.IPColorChanged += interactionMenuIPColorChanged;
            interactionMenu1.ZoomChanged += interactionMenuZoomChanged;
            interactionMenu1.CellSizeChanged += interactionMenuCellSizeChanged;
            interactionMenu1.AddText += interactionMenu1AddText;
            interactionMenu1.DelText += interactionMenu1DelText;
            extratTo.Click += extratToClick;
            folderdialog.AutoUpgradeEnabled = true;
            folderdialog.UseDescriptionForTitle = true;
            folderdialog.ClientGuid = new Guid("a226119a-f0bb-47e4-8d5f-3c2a2563ca1f");
            save.Click += saveClick;
            saveAs.Click += saveAsClick;
            loadProj.Click += loadProjClick;
            loadFromSprite = new ToolStripMenuItem("Load From Sprite…", null, LoadFromSpriteClick)
            {
                BackColor = loadProj.BackColor,
                ForeColor = loadProj.ForeColor
            };
            toolStripMenuItem1.DropDownItems.Insert(toolStripMenuItem1.DropDownItems.IndexOf(loadProj) + 1, loadFromSprite);
            menuStrip1.ShowItemToolTips = true;
            toolStripMenuItem1.DropDownOpening += (_, _) =>
            {
                toolStripMenuItem1.DropDown.ShowItemToolTips = true;
                loadProj.ToolTipText = Tips.Text("File.Load");
                loadFromSprite.ToolTipText = Tips.Text("File.LoadFromSprite") + Environment.NewLine + Tips.Text("File.MissingBank");
                save.ToolTipText = Tips.Text("File.Save");
                saveAs.ToolTipText = Tips.Text("File.SaveAs");
                extratTo.ToolTipText = Tips.Text("File.ExtractTo");
            };
            frameCreator1.FrameAdded += frameCreatorFrameAdded;
            frameCreator1.FrameDeleted += frameCreator1FrameDeleted;
            FormClosing += formClosing;
            try
            {
                projectCode = File.ReadAllText(@".\ASM\Main.asm");
            }
            catch
            {
            }
            spritesheet.Click += Spritesheet_Click;
            ImageProcessor.Tiles16 = spriteGFXBox3.Tiles16;
            ImageProcessor.Tiles8 = spriteGFXBox3.Tiles8;
            ImageProcessor.Priority = TilePriority.AboveAllLayersP0;
            resizeableSpriteGridController1.MidX = DefaultPivot;
            resizeableSpriteGridController1.MidY = DefaultPivot;
            LoadGridColors();
            resizeableSpriteGridController1.PreviewColorsChanged += ApplyGridColors;
            frameClipping = CreateClippingPanel();
            frameClipping.Location = new Point(spritesheet.Left, spritesheet.Bottom + 8);
            int contentWidth = Math.Max(paletteBox1.Width, LogicalToDeviceUnits(270));
            panel2.Width = Math.Max(panel2.Width, contentWidth + 2 * frameClipping.Left + SystemInformation.VerticalScrollBarWidth);
            frameClipping.Width = panel2.Width - 2 * frameClipping.Left - SystemInformation.VerticalScrollBarWidth;
            panel2.AutoScroll = true;
            panel2.Controls.Add(frameClipping);

            var hitboxClipping = CreateClippingPanel();
            hitboxClipping.Dock = DockStyle.Top;
            interactionMenu1.Controls.Add(hitboxClipping);
            interactionMenu1.Controls.SetChildIndex(hitboxClipping, 1);
            SetClipping(0, 0);
            Tips.Localize(this);
            /*frameCreator1.AddFrames(
                ImageProcessor.FromSpriteSheetToFrames("img.png", 49, 33));*/
        }

        private TableLayoutPanel CreateClippingPanel()
        {
            var panel = new TableLayoutPanel
            {
                ColumnCount = 2, RowCount = 2, Height = LogicalToDeviceUnits(58),
                Padding = new Padding(0, 4, 0, 4)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(22)));
            var objects = AddSelector(0, "Object clipping", 0x0E, [0x06]);
            var sprites = AddSelector(1, "Sprite clipping", 0x3B, [0x0B, 0x15]);
            clippingSelectors.Add((objects, sprites));
            Tips.Set(objects, "Clipping.Object", "Clipping.Unused");
            Tips.Set(sprites, "Clipping.Sprite", "Clipping.Unused");
            objects.SelectedIndexChanged += (_, _) => SetClipping(objects.SelectedIndex, spriteClipping);
            sprites.SelectedIndexChanged += (_, _) => SetClipping(objectClipping, sprites.SelectedIndex);
            return panel;

            ComboBox AddSelector(int column, string label, int maximum, int[] unusedIndices)
            {
                var caption = new Label
                {
                    Text = label, Font = spritesheet.Font, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(3, 0, 3, 0)
                };
                var selector = new ColoreableBorderComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed,
                    FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(224, 224, 248),
                    BorderColor = Color.FromArgb(52, 38, 105), ForeColor = Color.FromArgb(70, 50, 150),
                    Font = spritesheet.Font, Dock = DockStyle.Fill, DropDownWidth = 106
                };
                selector.Items.AddRange(Enumerable.Range(0, maximum + 1).Select(index => (object)index.ToString("X2")).ToArray());
                selector.DrawItem += (_, args) =>
                {
                    if (args.Index < 0) return;
                    bool unused = unusedIndices.Contains(args.Index);
                    bool highlighted = (args.State & DrawItemState.Selected) != 0;
                    args.DrawBackground();
                    string text = selector.GetItemText(selector.Items[args.Index]);
                    if (unused && (args.State & DrawItemState.ComboBoxEdit) == 0) text += " · Unused";
                    Color color = unused
                        ? highlighted ? Color.FromArgb(255, 196, 196) : Color.Firebrick
                        : args.ForeColor;
                    TextRenderer.DrawText(args.Graphics, text, args.Font, args.Bounds, color,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    args.DrawFocusRectangle();
                };
                panel.Controls.Add(caption, column, 0);
                panel.Controls.Add(selector, column, 1);
                return selector;
            }
        }

        private bool syncingClipping;

        private void SetClipping(int objectIndex, int spriteIndex)
        {
            if (syncingClipping) return;
            syncingClipping = true;
            try
            {
                objectClipping = Math.Clamp(objectIndex, 0, 0x0E);
                spriteClipping = Math.Clamp(spriteIndex, 0, 0x3B);
                foreach (var (objects, sprites) in clippingSelectors)
                {
                    objects.SelectedIndex = objectClipping;
                    sprites.SelectedIndex = spriteClipping;
                }
                resizeableSpriteGridController1.SetVanillaClipping(dkcProject ? null : objectClipping, dkcProject ? null : spriteClipping, previewColors);
                interactionGrid1.SetVanillaClipping(objectClipping, spriteClipping, previewColors);
            }
            finally { syncingClipping = false; }
        }

        private void LoadGridColors()
        {
            if (!File.Exists(GridColorsPath)) return;
            try
            {
                if (JsonSerializer.Deserialize<int[]>(File.ReadAllText(GridColorsPath)) is [var light, var dark, var objects, var sprites])
                    previewColors = new(Color.FromArgb(light), Color.FromArgb(dark), Color.FromArgb(objects), Color.FromArgb(sprites));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        }

        private void ApplyGridColors(GridPreviewColors colors)
        {
            previewColors = colors;
            SetClipping(objectClipping, spriteClipping);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GridColorsPath));
                File.WriteAllText(GridColorsPath, JsonSerializer.Serialize(new[]
                {
                    colors.Light.ToArgb(), colors.Dark.ToArgb(),
                    colors.ObjectClipping.ToArgb(), colors.SpriteClipping.ToArgb()
                }));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, Language.Ui("Could not save grid colors"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal bool ChooseInitialProject()
        {
            while (true)
            {
                var choice = NewProjectWindow.Show(null);
                if (choice == DialogResult.Yes)
                {
                    if (OpenProject()) return true;
                    continue;
                }
                if (choice != DialogResult.OK) return false;
                ApplyProjectType(NewProjectWindow.DonkeyKongCountry);
                return true;
            }
        }

        private void ApplyProjectType(bool dkc)
        {
            dkcProject = dkc;
            resizeableSpriteGridController1.Canvas.ConfigurePoses(() => frameCreator1.Frames, dkc ? null : interactionMenu1);
            bool dynamic = NewProjectWindow.ProjectType == 1;
            frameClipping.Visible = !dkc;
            loadFromSprite.Visible = !dkc;
            SetClipping(objectClipping, spriteClipping);
            if (dkc)
            {
                tabControl1.SelectedTab = tabPage1;
                tabControl1.TabPages.Remove(tabPage2);
                tabControl1.TabPages.Remove(tabPage5);
                tabControl2.TabPages.Remove(tabPage3);
                tabControl2.TabPages.Remove(tabPage4);
            }
            else
            {
                if (!tabControl1.TabPages.Contains(tabPage2)) tabControl1.TabPages.Add(tabPage2);
                if (!tabControl1.TabPages.Contains(tabPage5)) tabControl1.TabPages.Add(tabPage5);
                if (!tabControl2.TabPages.Contains(tabPage3)) tabControl2.TabPages.Insert(0, tabPage3);
                if (!tabControl2.TabPages.Contains(tabPage4)) tabControl2.TabPages.Insert(1, tabPage4);
            }
            if (dynamic)
            {
                if (!tabControl2.TabPages.Contains(tabPage7)) tabControl2.TabPages.Add(tabPage7);
                spriteGFXBox3.Width = DynamicSize.DynamicSprite112x112.Width * 2 + 4;
                spriteGFXBox3.Height = DynamicSize.DynamicSprite112x112.Height * 2 + 4;
            }
            else
            {
                tabControl2.TabPages.Remove(tabPage7);
            }
            spriteGFXBox2.Size = spriteGFXBox1.Size;
            if (dkc) tabControl2.SelectedTab = tabPage7;
            spritesheet.Visible = dynamic;
        }

        private void ResizeableSpriteGridController1_Moved()
        {
            if (frameCreator1.SelectedFrame != null)
                frameCreator1.SelectedFrame.IsDirty();
        }

        private void Spritesheet_Click(object sender, EventArgs e)
        {
            if (SpriteSheetDialog.Show(this, resizeableSpriteGridController1.MidX, resizeableSpriteGridController1.MidY) == DialogResult.OK) 
            {
                frameCreator1.AddFrames(SpriteSheetDialog.NewFrames,
                    SpriteSheetDialog.FrameWidth, SpriteSheetDialog.FrameHeight,
                    resizeableSpriteGridController1.MidX, resizeableSpriteGridController1.MidY);
            }
        }

        private void frameCreator1FrameDeleted(Frame obj)
        {
            animationCreator1.RemoveFrame(obj);
            animationEditor1.Animation = animationEditor1.Animation;
        }

        private void formClosing(object sender, FormClosingEventArgs e)
        {
            DialogResult result = MessageBox.Show(Language.Ui("Do you want to save the project?"),
                "Dyzen Sprite Maker", 
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                save.PerformClick();
            }
            else if(result== DialogResult.Cancel)
            {
                e.Cancel = true;
            }
        }

        private void interactionMenu1DelText(string obj)
        {
            RefreshCode();
            Match m = Regex.Match(projectCode,
                @";>Action( |\t)*(\r\n|\n)(|.*(\r\n|\n))" + obj +
                ":( |\t)*(\r\n|\n)(|.*(\r\n|\n))*;>End Action");
            if (m.Success)
            {
                RemoveProjectCode(m.Index, m.Length);
                MessageBox.Show(Language.Ui("Action {0} was deleted.", obj), Language.Ui("Action Deleted"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                interactionMenu1.GetActions(projectCode);
            }
            else
            {
                MessageBox.Show(Language.Ui("This action cant be deleted."), Language.Ui("Action Deleted Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void interactionMenu1AddText(string obj)
        {
            projectCode += obj;
            RefreshCode();
            interactionMenu1.GetActions(projectCode);
        }

        private void frameCreatorFrameAdded(Frame obj)
        {
            obj.MidX = resizeableSpriteGridController1.MidX;
            obj.MidY = resizeableSpriteGridController1.MidY;
        }

        private void saveAsClick(object sender, EventArgs e)
        {
            saveFile.Filter = Language.Ui("Dyxen Project (*.dyx)") + "|*.dyx";
            saveFile.DefaultExt = "dyx";
            if (projectPath != null)
                saveFile.FileName = Path.GetFileNameWithoutExtension(projectPath);
            if (saveFile.ShowDialog() != DialogResult.OK)
                return;
            if (!string.Equals(Path.GetExtension(saveFile.FileName), ".dyx", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(Language.Ui("Use the .dyx extension."), Language.Ui("Save Project"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            SaveProject(saveFile.FileName);
        }

        private void SaveProject(string path)
        {
            try
            {
                var project = new ProjectContainer
                {
                    DonkeyKongCountry = dkcProject,
                    PivotX = resizeableSpriteGridController1.MidX,
                    PivotY = resizeableSpriteGridController1.MidY,
                    ObjectClipping = objectClipping,
                    SpriteClipping = spriteClipping,
                    PixiJson = projectPixiJson,
                    HitmanProperties = projectHitmanProperties
                };
                project.GetAttributes(frameCreator1.Frames, animationCreator1.Animations,
                    NewProjectWindow.ProjectType == 1, spriteGFXBox1.GetGFX(), spriteGFXBox2.GetGFX());
                interactionMenu1.GetActions(projectCode);
                project.ActionNames = interactionMenu1.GetActionNames();
                project.UseHitmanCallbacks = interactionMenu1.UseHitmanCallbacks;
                project.Serialize(path);
                projectPath = path;
                MessageBox.Show(Language.Ui("Project {0} Saved.", Path.GetFileNameWithoutExtension(path)),
                    Language.Ui("Save Successful"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, Language.Ui("Could not save project"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void loadProjClick(object sender, EventArgs e)
        {
            if (OpenProject())
                MessageBox.Show(Language.Ui("Project {0} Loaded.", Path.GetFileNameWithoutExtension(projectPath)),
                    Language.Ui("Load Successful"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool OpenProject()
        {
            openFile.Multiselect = false;
            openFile.Filter = Language.Ui("Dyxen Project (*.dyx)") + "|*.dyx";
            openFile.CheckFileExists = true;
            openFile.CheckPathExists = true;
            if (projectPath != null)
            {
                openFile.FileName = Path.GetFileNameWithoutExtension(projectPath);
            }
            if (openFile.ShowDialog(Visible ? this : null) != DialogResult.OK)
                return false;

            string path = openFile.FileName;
            if (!string.Equals(Path.GetExtension(path), ".dyx", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(Language.Ui("Select a .dyx project."), Language.Ui("Open Project"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            ProjectContainer pc;
            try
            {
                pc = ProjectContainer.Deserialize(path);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, Language.Ui("Could not open project"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            ApplyLoadedProject(pc, path);
            return true;
        }

        private void LoadFromSpriteClick(object sender, EventArgs e)
        {
            using var folder = new FolderBrowserDialog
            {
                AutoUpgradeEnabled = true, UseDescriptionForTitle = true,
                Description = Language.Ui("Select the sprite folder"),
                InitialDirectory = projectPath == null ? "" : Path.GetDirectoryName(projectPath)
            };
            if (folder.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var import = SpriteFolderImport.Read(folder.SelectedPath);
                foreach (int bank in import.MissingGraphicsBanks.ToArray())
                {
                    using var graphicsFile = new OpenFileDialog
                    {
                        Title = Language.Ui("Select SP{0} graphics for {1}", bank, import.Name),
                        Filter = Language.Ui("SNES graphics (*.bin)") + "|*.bin",
                        InitialDirectory = folder.SelectedPath
                    };
                    if (graphicsFile.ShowDialog(this) != DialogResult.OK) return;
                    import.SetGraphicsBank(bank, graphicsFile.FileName);
                }

                var palette = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Resources", "DefaultPalette.pal"));
                var project = import.CreateProject(palette);
                ApplyLoadedProject(project, null);
                saveFile.FileName = import.Name + ".dyx";
                if (import.Warning != null)
                    MessageBox.Show(this, import.Warning, Language.Ui("Load From Sprite"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException
                or ArgumentException or InvalidOperationException or FormatException or OverflowException)
            {
                MessageBox.Show(this, Language.Ui("Unable to load the sprite.") + Environment.NewLine + ex.Message,
                    Language.Ui("Load From Sprite"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyLoadedProject(ProjectContainer pc, string path)
        {
            tileClipboard = null;
            string code = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ASM", "Main.asm"));
            interactionMenu1.UseHitmanCallbacks = pc.UseHitmanCallbacks;
            pc.GlobalPalette.ToGlobalColorPalette();
            NewProjectWindow.ProjectType = pc.Dynamic || pc.DonkeyKongCountry ? ProjectType.Dynamic : ProjectType.Standard;
            ApplyProjectType(pc.DonkeyKongCountry);
            spriteGFXBox1.LoadGFX(pc.SP12, 0, clear: true);
            spriteGFXBox2.LoadGFX(pc.SP34, 0, clear: true);
            FrameContainer firstPose = pc.Frames?.FirstOrDefault();
            bool oldImportCenter = firstPose?.MidX == 136 && firstPose?.MidY == 120;
            resizeableSpriteGridController1.MidX = pc.PivotX ?? (oldImportCenter ? 0 : firstPose?.MidX ?? DefaultPivot);
            resizeableSpriteGridController1.MidY = pc.PivotY ?? (oldImportCenter ? 0 : firstPose?.MidY ?? DefaultPivot);
            SetClipping(pc.ObjectClipping, pc.SpriteClipping);
            frameCreator1.LoadProjectFrames(pc.GetFrames(spriteGFXBox1.Tiles16,
            spriteGFXBox2.Tiles16, spriteGFXBox1.Tiles8, spriteGFXBox2.Tiles8));
            midChanged();
            animationCreator1.LoadProject(pc.GetAnimations(frameCreator1.Frames));
            projectCode = code;
            var actions = new System.Collections.Generic.HashSet<string>(pc.ActionNames ?? Array.Empty<string>());
            foreach (var hitbox in pc.Hitboxes ?? Array.Empty<HitboxContainer>())
                actions.Add(hitbox.ActionName);
            foreach (string name in actions)
                if (name != null && name != "DefaultAction" && Regex.IsMatch(name, @"\A[a-zA-Z_][a-zA-Z_\d.]*\z"))
                    projectCode += InteractionMenu.BuildActionCode(name);
            interactionMenu1.GetActions(projectCode);
            projectPixiJson = pc.PixiJson;
            projectHitmanProperties = pc.HitmanProperties;
            projectPath = path;
            selectedIndexChanged(tabControl1, EventArgs.Empty);
        }

        private void saveClick(object sender, EventArgs e)
        {
            if (projectPath == null)
                saveAsClick(sender, e);
            else
                SaveProject(projectPath);
        }

        private void extratToClick(object sender, EventArgs e)
        {
            while (true)
            {
                if (Directory.Exists(lastExportDirectory))
                    folderdialog.SelectedPath = lastExportDirectory;
                else if (string.IsNullOrEmpty(folderdialog.SelectedPath) && projectPath != null)
                    folderdialog.InitialDirectory = Path.GetDirectoryName(projectPath);
                folderdialog.Description = Language.Ui("Select export folder");
                if (folderdialog.ShowDialog(this) != DialogResult.OK)
                    return;

                if (!dkcProject)
                {
                    ExportSmw();
                    return;
                }
                if (ExportDkc(frameCreator1.Frames) != DialogResult.Retry) return;
            }
        }

        private void ExportSmw()
        {
            bool isDynamic = NewProjectWindow.ProjectType == 1;
            Frame[] frames = frameCreator1.Frames;
            lockedExportFlipX = Animation.RequireFlipX(animationCreator1.Animations);
            lockedExportFlipY = Animation.RequireFlipY(animationCreator1.Animations);
            var banks = frames.SelectMany(frame => frame.Tiles).Select(tile => tile.Palette).Distinct().OrderBy(bank => bank).ToArray();
            if (banks.Length == 0)
                banks = new[] { ColorPalette.SelectedPalette };
            using var dialog = new ExtractResourcesDialog(isDynamic, lockedExportFlipX, lockedExportFlipY, banks, lastExportOptions,
                folderdialog.SelectedPath, frames.Select(frame => frame.HitBoxes.OfType<RectangleHitBox>().Count()).DefaultIfEmpty().Max(),
                objectClipping, spriteClipping, projectPixiJson,
                projectHitmanProperties?.ToDictionary(property => property.PropertyName, property => property.Value,
                    StringComparer.OrdinalIgnoreCase),
                animationCreator1.Animations.Any(animation => animation.Length > 0),
                split => new SpriteResourceExport("Preview", frames, true, spriteGFXBox1.GetGFX(),
                    lockedExportFlipX, lockedExportFlipY, false, spriteGFXBox2.GetGFX(), split));
            Tips.Localize(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            SpriteExportOptions options = dialog.Options;
            isDynamic = options.GraphicsMode == GraphicsExportMode.DynamicXtremeDynamic;
            exportFlipX = options.FlipX;
            exportFlipY = options.FlipY;
            string name = options.Name;
            bool useCallbacks = options.Hitboxes && interactionMenu1.UseHitmanCallbacks;
            string path = options.OutputDirectory(dialog.ExportDirectory);

            try
            {
                var files = new Dictionary<string, byte[]>();
                string[] paletteFiles = options.PaletteFiles;
                for (int i = 0; i < paletteFiles.Length; i++)
                    files.Add(Path.Combine("DynamicXtreme", paletteFiles[i]), ColorPalette.SaveSpritePalette(options.PaletteBanks[i]));
                if (options.GeneralPalette)
                    files.Add(name + ".pal", ColorPalette.SaveGlobalPalette());

                byte[] sp12 = options.Graphics[0] || options.Graphics[1] || options.Code && isDynamic
                    ? spriteGFXBox1.GetGFX() : Array.Empty<byte>();
                byte[] sp34 = options.Graphics[2] || options.Graphics[3] || options.Code && isDynamic
                    ? spriteGFXBox2.GetGFX() : null;
                for (int i = 0; i < options.Graphics.Length; i++)
                {
                    if (!options.Graphics[i]) continue;
                    byte[] source = i < 2 ? sp12 : sp34;
                    int length = source.Length / 2;
                    files.Add($"{name}SP{i + 1}.bin", source.AsSpan(i % 2 * length, length).ToArray());
                }

                if (options.Code && options.Standalone)
                {
                    var animations = animationCreator1.Animations.Where(animation => animation.Length > 0).ToArray();
                    var animationAsm = new StringBuilder();
                    if (animations.Length > 0) AppendExportAnimations(animationAsm, frames, animations, name, files);
                    new StandaloneGraphicsExport(name, frames, options.SpriteType.ToString(), options.FlipX, options.FlipY)
                        .AddFiles(files, animationAsm.ToString(), options.UseHitman, options.Hitboxes, useCallbacks);
                    if (options.UseHitman)
                        new SpriteResourceExport(name, frames, false, null, options.FlipX, options.FlipY)
                            .AddHitmanFiles(files, options.Hitboxes, options.HitmanProperties, useCallbacks, options.SpriteType.ToString());
                }
                else if (options.Code)
                {
                    var resources = new SpriteResourceExport(name, frames, isDynamic, sp12, options.FlipX, options.FlipY,
                        paletteFiles.Length > 0 || isDynamic && options.SpriteType == ExportSpriteType.Normal, sp34, options.SplitDynamicSections);
                    resources.AddFiles(files, options.Hitboxes, options.HitmanProperties, paletteFiles.FirstOrDefault(), useCallbacks, options.SpriteType.ToString(), options.UseHitman, paletteFiles);
                    if (options.IncludesCurrentAsm)
                    {
                        string asm = BuildExportAsm(options, frames, isDynamic, useCallbacks, resources, files);
                        files.Add(name + ".asm", Encoding.UTF8.GetBytes(asm));
                    }
                }

                if (options.PixiJson != null) files.Add(name + ".json", Encoding.UTF8.GetBytes(options.PixiJson));

                if (!WriteExport(path, files)) return;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, Language.Ui("Could not export resources"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            lastExportOptions = options;
            if (options.PixiJson != null) projectPixiJson = options.PixiJson;
            if (options.Code && options.UseHitman && options.SpriteType == ExportSpriteType.Normal)
                projectHitmanProperties = options.HitmanProperties.Select(property =>
                    new HitmanSpriteProperty { PropertyName = property.Key, Value = property.Value }).ToArray();
            lastExportDirectory = dialog.ExportDirectory;
        }

        private bool WriteExport(string path, Dictionary<string, byte[]> files)
        {
            var existing = files.Keys.Where(file => Path.GetDirectoryName(file) != "Callbacks" &&
                File.Exists(Path.Combine(path, file))).ToArray();
            if (existing.Length > 0 && MessageBox.Show(this,
                Language.Ui("Replace these existing files?") + Environment.NewLine + string.Join(Environment.NewLine, existing),
                Language.Ui("Extract Resources"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            Directory.CreateDirectory(path);
            foreach (var file in files)
            {
                string destination = Path.Combine(path, file.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                if (Path.GetDirectoryName(file.Key) == "Callbacks")
                {
                    FileStream callback;
                    try { callback = new FileStream(destination, FileMode.CreateNew, FileAccess.Write); }
                    catch (IOException) when (File.Exists(destination)) { continue; }
                    using (callback) callback.Write(file.Value);
                    continue;
                }
                File.WriteAllBytes(destination, file.Value);
            }
            MessageBox.Show(this, Language.Ui("Export successful. You can find the project here:") + "\n\n" + Path.GetFullPath(path),
                Language.Ui("Extract Resources"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private string BuildExportAsm(SpriteExportOptions options, Frame[] frames, bool isDynamic, bool useCallbacks, SpriteResourceExport resources, Dictionary<string, byte[]> files)
        {
            string name = options.Name;
            string dxName = char.ToUpperInvariant(name[0]) + name[1..];
            string family = options.SpriteType.ToString();
            bool normal = options.SpriteType == ExportSpriteType.Normal;
            bool usePalette = isDynamic && options.SpritePalette.HasValue;
            const string tweakerPalette = "    LDA !166E,x\n    AND #$0E\n    STA !Palette,x";
            bool multisection = resources.HasDynamicSections;
            var animations = animationCreator1.Animations.Where(animation => animation.Length > 0).ToArray();
            var asm = new StringBuilder()
                .AppendLine($"incsrc \"../{family}SpriteDefines.asm\"")
                .AppendLine();
            for (int i = 0; i < resources.SectionCount; i++)
            {
                string file = resources.SectionName(name, i);
                asm.AppendLine($";#incdri \"DynamicXtreme/{file}.drawinfo\"");
                if (isDynamic) asm.AppendLine($";#incdyn \"DynamicXtreme/{file}.dynamicinfo\"");
            }
            if (options.Hitboxes) asm.AppendLine($";#inchbi \"HitmanTool/{name}.hitboxinfo\"");
            if (normal && options.UseHitman) asm.AppendLine($";#inchmprop \"HitmanTool/{name}.hitman.json\"");
            asm.AppendLine();

            if (multisection) resources.AppendSectionDefines(asm, family);
            if (normal)
                asm.AppendLine("print \"INIT \",pc");
            else
                asm.AppendLine($"""
                    !Started = !{family}MiscTable1
                    ; Clear !Started,x when spawning this sprite and set inherited flip/palette options.
                    Start:
                    """);

            string RenderDistance(string axis) => Enumerable.Range(0, resources.SectionCount)
                .Select(i => $"!RenderBox{axis}DistanceOutOfScreen{resources.SectionName(dxName, i)}")
                .Aggregate((a, b) => $"max({a},{b})");

            asm.AppendLine($"""
                    LDA.b #{RenderDistance("X")}
                    STA !RenderXDistanceOutOfScreen,x
                    LDA.b #{RenderDistance("Y")}
                    STA !RenderYDistanceOutOfScreen,x

                    LDA #$00
                    STA !PoseIndex,x
                    STA !LocalFlip,x
                    STA !LastFlip,x
                """);
            if (options.Hitboxes) asm.AppendLine("    STA !PlayerIsAbove,x");
            if (normal)
            {
                if (options.FlipX) asm.AppendLine("    LDA !ExtraBits,x\n    LSR #2\n    AND #$01");
                asm.AppendLine("    STA !GlobalFlip,x\n");
                if (usePalette) asm.AppendLine("    LDA !ExtraByte1,x\n    AND #$0F\n    STA !Version,x");
            }
            if (isDynamic)
            {
                asm.AppendLine("\n    LDA #$FF\n    STA !LastPoseHashIndex,x");
                asm.AppendLine("    STA !LastPoseIndex,x");
                if (multisection)
                {
                    resources.AppendSectionInvalidation(asm);
                    asm.AppendLine("    LDA DX_Timer\n    EOR #$80\n    STA !SafeFrameLowByte,x");
                    if (usePalette) asm.AppendLine("    LDA #$FF");
                }
                if (usePalette) asm.AppendLine("    STA !LastVersion,x\n    STA !Palette,x");
                else if (normal) asm.AppendLine(tweakerPalette);
                else asm.AppendLine("    LDA #$00\n    STA !Palette,x");
            }
            if (animations.Length > 0) asm.AppendLine("\n    LDA #$00\n    JSR InitWrapperChangeAnimationFromStart");
            if (!normal) asm.AppendLine("    LDA #$01\n    STA !Started,x");
            asm.AppendLine(normal ? "RTL" : "RTS");

            asm.AppendLine("""

                print "MAIN ",pc
                    PHB
                    PHK
                    PLB
                    JSR SpriteCode
                    PLB
                RTL

                SpriteCode:
                """);
            if (!normal)
                asm.AppendLine("    LDA !Started,x\n    BNE +\n    JSR Start\n+");
            asm.AppendLine("    !RenderBox\n    BCS .LongRoutine\n\n.ShortRoutine\n");
            if (normal && isDynamic && !usePalette) asm.AppendLine(tweakerPalette);
            if (resources.HasExtraSections)
            {
                asm.AppendLine("    LDA #$FF");
                resources.AppendSectionInvalidation(asm);
            }
            asm.AppendLine("    LDA !LockAnimationFlag\n    BNE ..Return");
            if (normal) asm.AppendLine("\n    LDA #$00\n    %SubOffScreen()");
            if (animations.Length > 0) asm.AppendLine("    STZ $8A\n    JSR AnimationRoutine");
            asm.AppendLine("\n..Return\nRTS\n\n.LongRoutine\n");
            bool skipEmpty = isDynamic && frames.Any(f => f.Tiles.Count == 0);
            if (skipEmpty)
            {
                asm.AppendLine("""
                        LDA !PoseIndex,x
                        TAY
                        LDA PoseHasGraphics,y
                        BNE ..Visible
                        TYA
                        STA !LastPoseIndex,x
                        LDA !GlobalFlip,x
                        EOR !LocalFlip,x
                        STA !LastFlip,x
                        LDA #$FF
                        STA !LastPoseHashIndex,x
                    """);
                if (resources.HasExtraSections) resources.AppendSectionInvalidation(asm);
                asm.AppendLine("    BRA ..Logic\n\n..Visible");
            }
            if (usePalette) asm.AppendLine("    JSR PaletteManagement\n    BCS +\nRTS\n+");
            if (isDynamic)
            {
                if (!multisection && frames.Length == 256)
                    asm.AppendLine("    LDA !LastPoseHashIndex,x\n    CMP #$FF\n    BNE +\n    LDA !PoseIndex,x\n    EOR #$FF\n    STA !LastPoseIndex,x\n+");
                asm.AppendLine("    JSR PoseManagement");
                asm.AppendLine("    BCS +\nRTS\n+");
            }
            asm.AppendLine("    JSR Draw\n");
            if (skipEmpty) asm.AppendLine("..Logic");
            asm.AppendLine("    LDA !LockAnimationFlag\n    BNE ..Return\n");
            if (animations.Length > 0) asm.AppendLine("    STZ $8A");
            if (options.Hitboxes) asm.AppendLine("    JSR InteractMarioSprite");
            if (animations.Length > 0) asm.AppendLine("    JSR AnimationRoutine");
            asm.AppendLine("\n..Return\nRTS");
            if (skipEmpty)
            {
                asm.AppendLine("\nPoseHasGraphics:");
                foreach (var row in frames.Chunk(16))
                    asm.AppendLine("    db " + string.Join(",", row.Select(f => f.Tiles.Count == 0 ? "$00" : "$01")));
            }

            if (isDynamic && !multisection)
                asm.AppendLine($"""

                    PoseManagement:
                        REP #$20
                        LDA.w #!DynamicPoseID{dxName}000
                        !Upload
                    RTS
                    """);
            if (usePalette)
            {
                asm.AppendLine($"""

                    PaletteManagement:
                        REP #$20
                        LDA.w #!{resources.SectionName(dxName, 0)}PaletteTableOffset
                        !PaletteAssignment
                    RTS
                    """);
            }

            if (multisection)
                resources.AppendDynamicSectionAsm(asm, dxName, family);
            else
            {
                bool hasEmptyPoses = frames.Any(frame => frame.Tiles.Count == 0);
                bool useDrawTable = !resources.HasSequentialDrawIds || hasEmptyPoses;
                asm.AppendLine("\nDraw:");
                if (!isDynamic)
                {
                    asm.AppendLine("    LDA !PoseIndex,x\n    STA !LastPoseIndex,x");
                    asm.AppendLine("    STZ !Tile\n    LDA !GlobalFlip,x\n    EOR !LocalFlip,x\n    STA !LastFlip,x");
                }
                asm.AppendLine("    STZ !PropParam\n\n    LDA #$02\n    STA !MaxTilePriorityParam\n");
                if (useDrawTable)
                {
                    asm.AppendLine("    REP #$30\n    LDA !LastPoseIndex,x\n    AND.w #$00FF\n    ASL A\n    TAY\n    LDA DrawPoseIds,y\n    SEP #$10");
                    if (hasEmptyPoses)
                        asm.AppendLine("    CMP.w #$FFFF\n    BNE +\n    SEP #$20\nRTS\n+");
                }
                else
                {
                    asm.AppendLine($"    REP #$21\n    LDA !LastPoseIndex,x\n    AND.w #$00FF\n    ADC.w #!PoseID{dxName}_Frame0");
                }

                if (isDynamic)
                    asm.AppendLine("    !DXDraw\nRTS");
                else
                {
                    string position = normal ? "Sprite" : family;
                    asm.AppendLine($"    %DrawStatic(0, 1, \"!LastFlip,x\", #$00, \"!{position}XLow,x\", \"!{position}XHigh,x\", \"!{position}YLow,x\", \"!{position}YHigh,x\")");
                }
                if (useDrawTable)
                {
                    asm.AppendLine("\nDrawPoseIds:");
                    for (int i = 0; i < frames.Length; i++)
                    {
                        string id = frames[i].Tiles.Count == 0 ? "$FFFF" : $"!PoseID{dxName}_Frame{i}";
                        asm.AppendLine("    dw " + id);
                    }
                }
            }

            if (options.Hitboxes)
            {
                string suffix = useCallbacks ? "" : "WithoutCallback";
                asm.AppendLine($"""

                    InteractMarioSprite:
                        LDA !LastFlip,x
                        STA.b !HitmanSprite1Flip

                        REP #$21
                        LDA !LastPoseIndex,x
                        AND.w #$00FF
                        ADC.w #!{name}HitboxContext
                        JSL !Hitman_Base_Player{family}SpriteInteraction{suffix}
                        BCS DefaultAction
                    RTS

                    DefaultAction:
                    RTS
                    """);
            }
            if (animations.Length > 0) AppendExportAnimations(asm, frames, animations, name, files);
            return asm.ToString();
        }

        private static void AppendExportAnimations(StringBuilder asm, Frame[] frames, Animation[] animations, string name, Dictionary<string, byte[]> files)
        {
            if (animations.Length > 256 || animations.Any(animation => animation.Length is < 1 or > 256) ||
                animations.Sum(animation => animation.Length) > ushort.MaxValue)
                throw new InvalidDataException(Language.Ui("The animation data exceeds the ASM table limits."));

            var tables = new List<(string Label, int[] Next, int[] Poses, int[] Times, int[] Flips)>();

            foreach (Animation animation in animations)
            {
                string label = Regex.Replace(animation.Name ?? "", "[^A-Za-z0-9_]", "");
                if (label.Length == 0 || char.IsAsciiDigit(label[0])) label = "Animation" + label;
                label += "_" + tables.Count;

                FrameMask[] steps = animation.GetFrameMasks();
                var next = new int[steps.Length];
                var poses = new int[steps.Length];
                var times = new int[steps.Length];
                var flips = new int[steps.Length];
                for (int i = 0; i < steps.Length; i++)
                {
                    FrameMask step = steps[i];
                    int pose = Array.IndexOf(frames, step.Frame);
                    if (pose is < 0 or > 255 || step.Time is < 0 or > 255)
                        throw new InvalidDataException(Language.Ui("An animation step has an invalid pose or duration."));
                    next[i] = i + 1;
                    poses[i] = pose;
                    times[i] = step.Time;
                    flips[i] = (step.FlipX ? 1 : 0) | (step.FlipY ? 2 : 0);
                }
                next[^1] = animation.PlayType == PlayType.Continuous ? 0 : steps.Length - 1;
                tables.Add((label, next, poses, times, flips));
            }

            bool useFlips = tables.Any(table => table.Flips.Any(flip => flip != 0));
            string template = File.ReadAllText(Path.Combine("ASM", "ExportAnimation.asm"));
            string localFlip = useFlips ? "\n    LDA Flips,y\n    STA !LocalFlip,x" : "";
            asm.AppendLine().AppendLine(template.Replace(">LocalFlip", localFlip));
            string tablesFile = name + "Animations.asm";
            asm.AppendLine($"incsrc \"{tablesFile}\"");
            var data = new StringBuilder("AnimationStarts:").AppendLine();
            foreach (var table in tables)
                data.AppendLine($"    dw NextPoses_{table.Label}-NextPoses");
            AppendTable("NextPoses", tables.Select(table => table.Next));
            AppendTable("Poses", tables.Select(table => table.Poses));
            AppendTable("Times", tables.Select(table => table.Times));
            if (useFlips) AppendTable("Flips", tables.Select(table => table.Flips));
            files.Add(tablesFile, Encoding.UTF8.GetBytes(data.ToString()));

            void AppendTable(string label, IEnumerable<int[]> blocks)
            {
                data.AppendLine().AppendLine(label + ":");
                int index = 0;
                foreach (int[] block in blocks)
                {
                    data.AppendLine("." + tables[index++].Label);
                    foreach (int[] row in block.Chunk(16))
                        data.AppendLine("    db " + string.Join(",", row.Select(value => "$" + value.ToString("X2"))));
                }
            }
        }

        private void interactionMenuCellSizeChanged(int obj)
        {
            interactionGrid1.CellSize = obj;
        }

        private void interactionMenuZoomChanged(int obj)
        {
            interactionGrid1.Zoom = obj;
        }

        private void interactionMenuIPColorChanged(System.Drawing.Color obj)
        {
            interactionGrid1.SelectedInteractionPointColor = obj;
        }

        private void interactionMenuFillColorChanged(System.Drawing.Color obj)
        {
            interactionGrid1.SelectedHitboxFillColor = obj;
        }

        private void interactionMenuBorderColorChanged(System.Drawing.Color obj)
        {
            interactionGrid1.SelectedHitboxBorderColor = obj;
        }

        private void interactionMenuOptionChanged(bool obj)
        {
            interactionGrid1.SelectingHitbox = obj;
        }

        private void interactionMenuInteractionPointSelectionChanged()
        {
            interactionGrid1.SelectedInteractionPoint = interactionMenu1.SelectedInteractionPoint;
        }

        private void interactionMenu1HitboxSelectionChanged()
        {
            interactionGrid1.SelectedHitbox = interactionMenu1.SelectedHitBox;
        }

        private void interactionMenuFrameSelectionChanged()
        {
            interactionGrid1.SelectedFrame = interactionMenu1.SelectedFrame;
        }

        private void animationCreatorSelectionChanged()
        {
            animationEditor1.Animation = animationCreator1.SelectedAnimation;
            animationPlayer1.Reset();
        }

        private void playerTimeChanged(int arg1, int arg2)
        {
            animationEditor1.SetCurrentFrameAndTime(arg1, arg2);
        }

        private void midChanged()
        {
            frameCreator1.ChangeMid(resizeableSpriteGridController1.MidX,
                resizeableSpriteGridController1.MidY);
        }

        private void animationChanged()
        {
            animationPlayer1.Animation = animationEditor1.Animation;
        }

        private void addClick(AnimationEditor obj)
        {
            animationEditor1.Selection = frameSelector1.GetSelection();
        }

        string secDnString = @"\;\>Section Dynamic(.*\n)*\;\>End Dynamic Section";
        string secGrString = @"\;\>Section Graphics(.*\n)*\;\>End Graphics Section";
        string grCallString = @"JSR( |\t)+GraphicRoutine";
        string secAnString = @"\;\>Section Animations(.*\n)*\;\>End Animations Section";
        string anCallString = @"JSR( |\t)+AnimationRoutine";
        string anCallString2 = @"JSL( |\t)+InitWrapperChangeAnimationFromStart";
        string secHBIntString = @"\;\>Section Hitboxes Interaction(.*\n)*\;\>End Hitboxes Interaction Section";
        string hbIntCallString = @"JSR( |\t)+InteractMarioSprite";
        private void selectedIndexChanged(object sender, System.EventArgs e)
        {
            frameSelector1.Frames = frameCreator1.Frames;
            frameSelector1.BuildTable();
            animationEditor1.Animation = animationEditor1.Animation;
            if (tabControl1.SelectedIndex == 2)
            {
                interactionMenu1.GetActions(projectCode);
                interactionMenu1.UpdateFrameList(frameCreator1.Frames);
                interactionGrid1.SelectedFrame = interactionMenu1.SelectedFrame;
            }
        }

        string tagPat = @"\<tag\>(|.*\n?)*\<\/tag\>";
        string tagDelPat = @"\<\/?tag\>";
        public string UseTag(string target, string tag, string replace)
        {
            string newt = target;
            string tp = tagPat.Replace("tag", tag);

            newt = Regex.Replace(newt, tp, replace);
            return newt;
        }

        public string DeleteTag(string target, string tag)
        {
            string newt = target;
            string tp = tagDelPat.Replace("tag", tag);
            newt = Regex.Replace(newt, tp, "");
            return newt;
        }

        private void RemoveProjectCode(int start, int length)
        {
            projectCode = projectCode.Remove(start, length);
        }

        private void InsertProjectCode(int start, string text)
        {
            projectCode = projectCode.Insert(start, text);
        }

        public void RefreshCode()
        {
            Match m = Regex.Match(projectCode,
                        secGrString);
            MatchCollection ms;

            bool validFrames = Frame.ValidArray(frameCreator1.Frames);

            if (m.Success)
            {
                RemoveProjectCode(m.Index,
                    m.Length);
                if (validFrames)
                {
                    string grRout = File.ReadAllText(@".\ASM\GraphicRoutine.asm");

                    if (lockedExportFlipX ||
                        lockedExportFlipY)
                        grRout = DeleteTag(grRout, "localflip");
                    else
                        grRout = UseTag(grRout, "localflip", "");

                    if (exportFlipX ||
                        exportFlipY)
                        grRout = DeleteTag(grRout, "globalflip");
                    else
                        grRout = UseTag(grRout, "globalflip", "");

                    if (Frame.SameLenght(frameCreator1.Frames))
                    {
                        grRout = UseTag(grRout, "samelength1", "\tLDA #$$" +
                            (frameCreator1.Frames[0].TilesLenght - 1).ToString("X4") + "\n");
                        grRout = UseTag(grRout, "samelength2", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "samelength1");
                        grRout = DeleteTag(grRout, "samelength2");
                    }

                    if (frameCreator1.Frames.Length == 1 && !(exportFlipX ||
                        exportFlipY))
                    {
                        grRout = UseTag(grRout, "oneframe1", "\tLDA #$$0000\n");
                        grRout = UseTag(grRout, "oneframe2", "\tLDA #$$" +
                            (frameCreator1.Frames[0].TilesLenght - 1).ToString("X4") + "\n");
                        grRout = UseTag(grRout, "oneframe3", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "oneframe1");
                        grRout = DeleteTag(grRout, "oneframe2");
                        grRout = DeleteTag(grRout, "oneframe3");
                    }

                    if(Frame.SameTile(frameCreator1.Frames))
                    {
                        grRout = UseTag(grRout, "sametile1", "\tLDA #$"+
                            Frame.FirstTile(frameCreator1.Frames) + "\n");
                        grRout = UseTag(grRout, "sametile2", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "sametile1");
                        grRout = DeleteTag(grRout, "sametile2");
                    }

                    if(Frame.SameProp(frameCreator1.Frames))
                    {
                        grRout = UseTag(grRout, "sameprop1", "\tLDA #$"+
                            Frame.FirstProperty(frameCreator1.Frames) + "\n");
                        grRout = UseTag(grRout, "sameprop2", "");
                        grRout = DeleteTag(grRout, "sameprop3");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "sameprop1");
                        grRout = DeleteTag(grRout, "sameprop2");
                        grRout = UseTag(grRout, "sameprop3", "");
                    }

                    if(Frame.SameSize(frameCreator1.Frames))
                    {
                        grRout = UseTag(grRout, "samesize1", "");
                        grRout = UseTag(grRout, "samesize2", "\tLDY #$"+
                             Frame.FirstSize(frameCreator1.Frames) + "\n");
                        grRout = UseTag(grRout, "samesize3", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "samesize1");
                        grRout = DeleteTag(grRout, "samesize2");
                        grRout = DeleteTag(grRout, "samesize3");
                    }

                    if (Frame.SameXDisp(frameCreator1.Frames, exportFlipX))
                    {
                        grRout = UseTag(grRout, "samexdisp1", "\tADC #$" +
                            Frame.FirstXDisp(frameCreator1.Frames) + "\n");
                        grRout = UseTag(grRout, "samexdisp2", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "samexdisp1");
                        grRout = DeleteTag(grRout, "samexdisp2");
                    }

                    if (Frame.SameYDisp(frameCreator1.Frames, exportFlipY))
                    {
                        grRout = UseTag(grRout, "sameydisp1", "\tADC #$" +
                            Frame.FirstYDisp(frameCreator1.Frames) + "\n");
                        grRout = UseTag(grRout, "sameydisp2", "");
                    }
                    else
                    {
                        grRout = DeleteTag(grRout, "sameydisp1");
                        grRout = DeleteTag(grRout, "sameydisp2");
                    }

                    InsertProjectCode(m.Index,
                        grRout);
                    ms = Regex.Matches(projectCode,
                        ";( |\t)*" + grCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            "JSR GraphicRoutine");
                    }
                }
                else
                {
                    InsertProjectCode(m.Index,
                            ";>Section Graphics\n;>End Graphics Section");
                    ms = Regex.Matches(projectCode,
                        "(;( |\t)*)?" + grCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                                ";JSR GraphicRoutine");
                    }
                }
            }

            if(NewProjectWindow.ProjectType==1)
            {
                m = Regex.Match(projectCode,
                secDnString);
                if (m.Success)
                {
                    string dnOut = File.ReadAllText(@".\ASM\DynamicRoutine.asm");
                    RemoveProjectCode(m.Index,
                            m.Length);
                    InsertProjectCode(m.Index,
                            dnOut);
                }
            }

            m = Regex.Match(projectCode,
                    secAnString);

            if (m.Success)
            {
                RemoveProjectCode(m.Index,
                            m.Length);
                if (animationCreator1.Animations.Length > 0 && validFrames)
                {
                    string anRout = File.ReadAllText(@".\ASM\AnimationRoutine.asm").Replace(">ChangeRoutines.",
                        Animation.GetAnimationChangeRoutine(animationCreator1.Animations));

                    if (!(lockedExportFlipX ||
                        lockedExportFlipY))
                    {
                        anRout = UseTag(anRout, "localflip", "");
                    }
                    else
                    {
                        anRout = DeleteTag(anRout, "localflip");
                    }

                    InsertProjectCode(m.Index,
                        anRout);
                    ms = Regex.Matches(projectCode,
                       ";( |\t)*" + anCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            "JSR AnimationRoutine");
                    }
                    ms = Regex.Matches(projectCode,
                       ";( |\t)*" + anCallString2);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            "JSL InitWrapperChangeAnimationFromStart");
                    }
                }
                else
                {
                    InsertProjectCode(m.Index,
                        ";>Section Animations\n;>End Animations Section");
                    ms = Regex.Matches(projectCode,
                        "(;( |\t)*)?" + anCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                                ";JSR AnimationRoutine");
                    }
                    ms = Regex.Matches(projectCode,
                       "(;( |\t)*)?" + anCallString2);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            ";JSL InitWrapperChangeAnimationFromStart");
                    }
                }
            }

            m = Regex.Match(projectCode,
                secHBIntString);
            if (m.Success)
            {
                RemoveProjectCode(m.Index,
                            m.Length);
                if (Frame.HaveHitboxInteraction(frameCreator1.Frames))
                {
                    string intRout = File.ReadAllText(@".\ASM\HitboxInteractionRoutine.asm");

                    interactionMenu1.GetActions(projectCode);
                    string[] an = interactionMenu1.GetActionNames();

                    if (an.Length < 2)
                    {
                        intRout = UseTag(intRout, "onlydefaultaction1", "" +
                            "\tREP #$$10\n\tBCS ++\n\tPLY\n\tPLY\n\tINY\n\tJMP -\n++\n" +
                            "\tPLY\n\tPLY\n\tLDA !ScratchE\n\tORA #$$01\n\tSTA !ScratchE\n\t" +
                            "SEP #$$10\n\tLDX !SpriteIndex\n\tSEC\n\tRTS\n");
                        intRout = UseTag(intRout, "onlydefaultaction2", "");
                    }
                    else
                    {
                        intRout = DeleteTag(intRout, "onlydefaultaction1");
                        intRout = DeleteTag(intRout, "onlydefaultaction2");
                    }

                    if(!(exportFlipX ||
                        exportFlipY))
                    {
                        intRout = UseTag(intRout, "globalflip", "");
                    }
                    else
                    {
                        intRout = DeleteTag(intRout, "globalflip");
                    }

                    if(!(lockedExportFlipX ||
                        lockedExportFlipY))
                    {
                        intRout = UseTag(intRout, "localflip", "");
                    }
                    else
                    {
                        intRout = DeleteTag(intRout, "localflip");
                    }

                    InsertProjectCode(m.Index,
                        intRout);
                    ms = Regex.Matches(projectCode,
                       ";( |\t)*" + hbIntCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            "JSR InteractMarioSprite");
                    }
                }
                else
                {
                    InsertProjectCode(m.Index,
                        ";>Section Hitboxes Interaction\n;>End Hitboxes Interaction Section");
                    ms = Regex.Matches(projectCode,
                       "(;( |\t)*)?" + hbIntCallString);
                    foreach (Match ma in ms)
                    {
                        RemoveProjectCode(ma.Index,
                            ma.Length);
                        InsertProjectCode(ma.Index,
                            ";JSR InteractMarioSprite");
                    }
                }
            }
        }
        private void graphicsLoaded()
        {
            resizeableSpriteGridController1.ReDraw();
        }

        private void frameCreator1_SelectionChanged()
        {
            Frame frame = frameCreator1.SelectedFrame;
            resizeableSpriteGridController1.NewTiles = null;
            if (frame != null && frame.Dynamic)
            {
                spriteGFXBox3.Height = Math.Max(DynamicSize.DynamicSprite112x112.Height, frame.DynSize.Height) * 2 + 4;
                spriteGFXBox3.LoadGFX(frame.GFX, 0, clear: true);
            }
            resizeableSpriteGridController1.Tiles = frame?.Tiles;
        }

        private void selectionChanged(object sender)
        {
            SpriteGFXBox gb = (SpriteGFXBox)sender;
            var selection = gb.GetBitmapsFromSelectedTiles(false, false, TilePriority.AboveAllLayersP0);
            if (gb == spriteGFXBox2 && selection != null)
                foreach (var tile in selection) tile.UsesGlobalGraphics = true;
            resizeableSpriteGridController1.NewTiles = gb == spriteGFXBox3
                ? ImageProcessor.CopyTilesFromDynamicPose(frameCreator1.SelectedFrame, selection)
                : selection;
        }

        private ImageProcessor.TileClipboard tileClipboard;

        private bool HandleCanvasShortcut(Keys key)
        {
            if (tabControl1.SelectedTab != tabPage1 || frameCreator1.SelectedFrame is not Frame frame)
                return false;
            Control focus = ActiveControl;
            while (focus is ContainerControl container && container.ActiveControl != null)
                focus = container.ActiveControl;
            if (focus is TextBoxBase or UpDownBase or ComboBox { DropDownStyle: not ComboBoxStyle.DropDownList })
                return false;

            var canvas = resizeableSpriteGridController1.Canvas;
            if (key == Keys.C)
            {
                var copy = canvas.CopySelection(frame);
                if (copy == null) return false;
                tileClipboard = copy;
                return true;
            }
            var previous = frame.GFX;
            if (key == Keys.V)
            {
                if (tileClipboard == null) return false;
                Point mouse = Cursor.Position;
                for (Control c = canvas; c != null; c = c.Parent)
                    if (!c.ClientRectangle.Contains(c.PointToClient(mouse))) return false;
                if (!canvas.PasteSelection(frame, tileClipboard, canvas.PointToClient(mouse))) return false;
            }
            else if (!canvas.RestoreEdit(key == Keys.Y)) return false;

            if (previous != frame.GFX)
            {
                resizeableSpriteGridController1.NewTiles = null;
                spriteGFXBox3.Height = Math.Max(DynamicSize.DynamicSprite112x112.Height, frame.DynSize?.Height ?? 0) * 2 + 4;
                spriteGFXBox3.LoadGFX(frame.GFX ?? Array.Empty<byte>(), 0, clear: true);
            }
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if ((keyData & Keys.Modifiers) == Keys.Control && key is Keys.C or Keys.V or Keys.Z or Keys.Y &&
                HandleCanvasShortcut(key)) return true;
            if (tabControl1.SelectedTab == tabPage1 && frameCreator1.SelectedFrame != null)
            {
                switch (keyData)
                {
                    case Keys.Delete: resizeableSpriteGridController1.DeleteSelection(); return true;
                    case Keys.A: resizeableSpriteGridController1.MoveLeft(); return true;
                    case Keys.W: resizeableSpriteGridController1.MoveUp(); return true;
                    case Keys.S: resizeableSpriteGridController1.MoveDown(); return true;
                    case Keys.D: resizeableSpriteGridController1.MoveRight(); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
