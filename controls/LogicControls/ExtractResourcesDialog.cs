using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using SMWControlibBackend.Graphics;
using SMWControlibBackend.Logic;

using SMWControlibBackend;

namespace SMWControlibControls.LogicControls;

public partial class ExtractResourcesDialog : Form
{
    private sealed record ModeChoice(GraphicsExportMode Mode, string Label)
    {
        public override string ToString()
        {
            return Label;
        }
    }

    private readonly TextBox name = new()
    {
        Width = 240,
        Text = "DyzenProject"
    };

    private readonly ComboBox graphicsMode = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 225
    };

    private readonly CheckBox useHitman = new()
    {
        Text = "Use Hitman Tool",
        Checked = true,
        AutoSize = true
    };

    private readonly Button back = new() { Text = "Back", AutoSize = true };

    private readonly CheckBox pixiJson = new()
    {
        Text = "Generate PIXI JSON",
        Checked = true,
        AutoSize = true
    };

    private readonly PixiExportEditor pixi = new PixiExportEditor();

    private readonly FlowLayoutPanel[] pages = new FlowLayoutPanel[2]
    {
        Page(),
        Page()
    };

    private int step;

    private readonly CheckBox code = new()
    {
        Text = "Code (.asm) and resources",
        Checked = true,
        AutoSize = true
    };

    private readonly CheckBox generalPalette = new() { Text = "General palette (.pal)", AutoSize = true };

    private readonly Label splitSummary = new() { AutoSize = true, MaximumSize = new Size(465, 0) };
    private readonly Func<bool, SpriteResourceExport> measureGraphics;
    private (string Text, int Count)? comparisonCache;

    private readonly CheckBox splitDynamicSections = new()
    {
        Text = "Split graphics into sections",
        Checked = true,
        AutoSize = true
    };

    private readonly CheckBox spritePalette = new() { Text = "Dynamic palettes (.bin)", AutoSize = true };

    private readonly CheckBox[] graphics = (from i in Enumerable.Range(1, 4)
        select new CheckBox
        {
            Text = "SP" + i,
            AutoSize = true
        }).ToArray();

    private readonly CheckBox[] paletteBanks = Enum.GetValues<PaletteId>()
        .Select(bank => new CheckBox { Text = bank.ToString(), Tag = bank, AutoSize = true }).ToArray();
    private readonly Label paletteVersions = new() { AutoSize = true, MaximumSize = new Size(480, 0) };

    private readonly ComboBox spriteType = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly CheckBox flipX = new()
    {
        Text = "Horizontal",
        AutoSize = true,
        Checked = true
    };

    private readonly CheckBox flipY = new() { Text = "Vertical", AutoSize = true };

    private readonly CheckBox hitboxes = new()
    {
        Text = "Hitboxes",
        AutoSize = true,
        Checked = true
    };

    private readonly Label nameError = new()
    {
        AutoSize = true,
        ForeColor = Color.Firebrick
    };

    private readonly Label asmStatus = new()
    {
        AutoSize = true,
        MaximumSize = new Size(390, 0)
    };

    private readonly TextBox preview = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        BackColor = Color.White,
        BorderStyle = BorderStyle.None
    };

    private readonly Panel review = new()
    {
        Dock = DockStyle.Fill,
        Padding = new Padding(24, 0, 24, 16)
    };

    private readonly TabControl reviewTabs = new TabControl
    {
        Dock = DockStyle.Fill
    };

    private readonly TabPage pixiPage = new TabPage("PIXI settings")
    {
        Padding = new Padding(12),
        BackColor = Color.FromArgb(224, 224, 248)
    };

    private readonly TabPage filesPage = new TabPage("Output files")
    {
        Padding = new Padding(14),
        BackColor = Color.FromArgb(224, 224, 248)
    };

    private readonly Label heading = new()
    {
        AutoSize = true,
        ForeColor = Color.FromArgb(35, 20, 75)
    };

    private readonly Button accept = new() { Text = Language.Ui("Export"), AutoSize = true };

    private readonly Button loadProperties = new() { Text = "Load Hitman properties…", AutoSize = true };

    private readonly DataGridView properties = new()
    {
        Width = 620,
        Height = 188,
        BackgroundColor = Color.White,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private readonly bool lockedFlipX;

    private readonly bool lockedFlipY;

    private readonly bool singleHitboxPerPose;

    private readonly bool hasAnimations;

    public SpriteExportOptions Options { get; private set; }

    public string ExportDirectory { get; private set; }

    public ExtractResourcesDialog(bool isDynamic, bool lockedFlipX, bool lockedFlipY, PaletteId[] banks, SpriteExportOptions previous = null, string directory = null, int? maxHitboxesPerPose = null, int? objectClipping = null, int? spriteClipping = null, string projectPixiJson = null, IReadOnlyDictionary<string, string> projectHitmanProperties = null, bool hasAnimations = false,
        Func<bool, SpriteResourceExport> measureGraphics = null)
    {

        this.hasAnimations = hasAnimations;
        this.measureGraphics = measureGraphics;
        this.lockedFlipX = lockedFlipX;
        this.lockedFlipY = lockedFlipY;
        pixi.ObjectClipping = objectClipping;
        pixi.SpriteClipping = spriteClipping;
        singleHitboxPerPose = maxHitboxesPerPose.HasValue && maxHitboxesPerPose.GetValueOrDefault() <= 1;
        CheckBox checkBox = hitboxes;
        checkBox.Text = maxHitboxesPerPose switch
        {
            0 => "Hitboxes (all poses empty)",
            1 => "Hitboxes (up to one per pose)",
            _ => "Hitboxes",
        };
        ExportDirectory = directory;
        InitializeComponent();
        base.AcceptButton = accept;
        Button button = (Button)(base.CancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true
        });
        base.ClientSize = new Size(740, 590);
        BackColor = Color.FromArgb(224, 224, 248);
        Font = new Font("MS Reference Sans Serif", 8.25f);
        heading.Font = new Font(Font.FontFamily, 13f, FontStyle.Bold);
        heading.Margin = new Padding(24, 16, 24, 12);
        FlowLayoutPanel footer = Row(accept, back, button);
        footer.FlowDirection = FlowDirection.RightToLeft;
        footer.Dock = DockStyle.Fill;
        footer.Padding = new Padding(16, 8, 20, 8);
        footer.BackColor = Color.FromArgb(160, 160, 180);
        Button[] array = new Button[3] { accept, back, button };
        for (int num = 0; num < array.Length; num++)
        {
            array[num].MinimumSize = new Size(92, 32);
        }
        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Panel panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        panel.Controls.AddRange(pages);
        panel.Controls.Add(review);
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(panel, 0, 1);
        layout.Controls.Add(footer, 0, 2);
        base.Controls.Add(layout);
        FlowLayoutPanel details = pages[0];
        TextBox destination = new TextBox
        {
            Text = directory,
            Width = 450,
            ReadOnly = true,
            BackColor = Color.White
        };
        Button changeFolder = new Button
        {
            Text = "Change folder…",
            AutoSize = true
        };
        Tips.Set(changeFolder, "Export.ChangeFolder");
        Tips.Set(destination, "Export.Destination");
        Tips.Set(name, "Export.Name");
        Tips.Set(spriteType, "Export.Type");
        Tips.Set(splitDynamicSections, "Export.Split");
        Tips.Set(useHitman, "Export.Hitman");
        Tips.Set(generalPalette, "Export.Palette");
        Tips.Set(spritePalette, "Export.DynamicPalettes");
        Tips.Set(paletteVersions, "Export.Versions");
        Tips.Set(code, "Export.Code");
        Tips.Set(flipX, lockedFlipX ? "Export.FlipRequired" : "Export.FlipX");
        Tips.Set(flipY, lockedFlipY ? "Export.FlipRequired" : "Export.FlipY");
        Tips.Set(hitboxes, "Export.Hitboxes");
        Tips.Set(pixiJson, "Export.PIXI");
        Tips.Set(preview, "Export.Review");
        Tips.Set(loadProperties, "Hitman.Load");
        for (int i = 0; i < graphics.Length; i++) Tips.Set(graphics[i], $"Export.SP{i + 1}");
        foreach (var bank in paletteBanks) Tips.Set(bank, "Export.Banks");
        changeFolder.Click += delegate
        {
            using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog
            {
                SelectedPath = (ExportDirectory ?? ""),
                AutoUpgradeEnabled = true
            };
            if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
            {
                destination.Text = ExportDirectory = folderBrowserDialog.SelectedPath;
                RefreshSelection();
            }
        };
        ModeChoice[] modes = ((!isDynamic) ? new ModeChoice[3]
        {
            new ModeChoice(GraphicsExportMode.Standalone, Language.Ui("Standalone")),
            new ModeChoice(GraphicsExportMode.DynamicXtremeStatic, Language.Ui("Dynamic Xtreme static")),
            new ModeChoice(GraphicsExportMode.DynamicXtremeDynamic, Language.Ui("Dynamic Xtreme dynamic"))
        } : new ModeChoice[1]
        {
            new ModeChoice(GraphicsExportMode.DynamicXtremeDynamic, Language.Ui("Dynamic Xtreme dynamic"))
        });
        graphicsMode.Items.AddRange(modes);
        graphicsMode.SelectedIndex = ((!isDynamic) ? 1 : 0);
        spriteType.Items.AddRange(Enum.GetValues<ExportSpriteType>().Cast<object>().ToArray());
        spriteType.SelectedIndex = 0;
        TableLayoutPanel identity = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            BackColor = Color.White,
            Padding = new Padding(16)
        };
        identity.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112f));
        identity.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        name.Width = (graphicsMode.Width = (spriteType.Width = 280));
        destination.Width = 350;
        var splitPanel = Row(splitDynamicSections, splitSummary);
        splitPanel.FlowDirection = FlowDirection.TopDown;
        (string, Control)[] array3 =
        {
            ("Destination", Row(destination, changeFolder)),
            ("Sprite name", name),
            ("Graphics mode", graphicsMode),
            ("", splitPanel),
            ("Sprite type", spriteType),
            ("", useHitman),
            ("", nameError)
        };
        for (int num = 0; num < array3.Length; num++)
        {
            var (text, control) = array3[num];
            if (text.Length > 0) identity.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left
            }, 0, num);
            control.Margin = new Padding(3, 6, 3, 6);
            identity.Controls.Add(control, 1, num);
        }
        details.Controls.Add(identity);
        FlowLayoutPanel resources = pages[1];
        resources.Controls.Add(Row(graphics));
        resources.Controls.Add(Row(generalPalette, code));
        resources.Controls.Add(Row(spritePalette));
        foreach (var row in paletteBanks.Chunk(8)) resources.Controls.Add(Row(row));
        resources.Controls.Add(paletteVersions);
        foreach (var bank in paletteBanks) bank.Checked = banks.Contains((PaletteId)bank.Tag);
        if (banks.Length == 0) paletteBanks[(int)ColorPalette.SelectedPalette].Checked = true;
        if (banks.Length > 0) pixi.SetDefaultPalette(banks[0]);
        resources.Controls.Add(Row(new Label
        {
            Text = "Flip",
            AutoSize = true
        }, flipX, flipY, hitboxes));
        Button button3 = new Button
        {
            Text = "Change property…",
            AutoSize = true
        };
        Tips.Set(button3, "Hitman.Change");
        button3.Click += delegate
        {
            EditHitmanProperty();
        };
        resources.Controls.Add(Row(loadProperties, button3));
        resources.Controls.Add(properties);
        resources.Controls.Add(asmStatus);
        pixi.Dock = DockStyle.Fill;
        pixiJson.Dock = DockStyle.Top;
        pixiJson.Height = 32;
        pixiPage.Controls.Add(pixi);
        pixiPage.Controls.Add(pixiJson);
        filesPage.Controls.Add(preview);
        reviewTabs.TabPages.AddRange(pixiPage, filesPage);
        review.Controls.Add(reviewTabs);
        properties.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "Override",
            FillWeight = 24f
        });
        properties.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Hitman property",
            ReadOnly = true,
            FillWeight = 58f
        });
        properties.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Value",
            MaxInputLength = 2,
            FillWeight = 40f
        });
        (string, string)[] array4 = new(string, string)[7]
        {
            ("ActionFlag", "00"),
            ("HitboxProperties", "00"),
            ("HitboxSystem", "01"),
            ("SkipVanillaCarriedDraw", "00"),
            ("VanillaCallbackID", "00"),
            ("VanillaEventMask", "00"),
            ("VanillaResponseMask", "7F")
        };
        for (int num = 0; num < array4.Length; num++)
        {
            var (property, value) = array4[num];
            AddProperty(property, value);
        }
        if (previous != null)
        {
            name.Text = previous.Name;
            code.Checked = previous.Code;
            splitDynamicSections.Checked = previous.SplitDynamicSections;
            generalPalette.Checked = previous.GeneralPalette;
            for (int num4 = 0; num4 < graphics.Length; num4++)
            {
                graphics[num4].Checked = previous.Graphics[num4];
            }
            spriteType.SelectedItem = previous.SpriteType;
            ModeChoice modeChoice = modes.FirstOrDefault((ModeChoice item) => item.Mode == previous.GraphicsMode);
            if (modeChoice != null)
            {
                graphicsMode.SelectedItem = modeChoice;
            }
            useHitman.Checked = previous.UseHitman;
            pixiJson.Checked = previous.PixiJson != null || previous.SpriteType != ExportSpriteType.Normal;
            if (previous.PixiJson != null && projectPixiJson == null)
            {
                pixi.LoadJson(previous.PixiJson);
            }
            flipX.Checked = previous.FlipX;
            flipY.Checked = previous.FlipY;
            hitboxes.Checked = previous.Hitboxes || !previous.UseHitman;
            spritePalette.Checked = previous.SpritePalette.HasValue;
            if (spritePalette.Checked)
                foreach (var bank in paletteBanks)
                    bank.Checked = previous.PaletteBanks.Contains((PaletteId)bank.Tag);
        }
        if (projectHitmanProperties != null)
        {
            useHitman.Checked = true;
        }
        IReadOnlyDictionary<string, string> readOnlyDictionary = projectHitmanProperties ?? previous?.HitmanProperties;
        if (readOnlyDictionary != null)
        {
            foreach (KeyValuePair<string, string> property2 in readOnlyDictionary)
            {
                AddProperty(property2.Key, property2.Value);
                DataGridViewRow dataGridViewRow = properties.Rows.Cast<DataGridViewRow>().First((DataGridViewRow item) => string.Equals((string)item.Cells[1].Value, property2.Key, StringComparison.OrdinalIgnoreCase));
                dataGridViewRow.Cells[0].Value = true;
                dataGridViewRow.Cells[2].Value = property2.Value;
            }
        }
        if (projectPixiJson != null)
        {
            pixi.LoadJson(projectPixiJson);
            pixiJson.Checked = true;
        }
        flipX.Checked |= lockedFlipX;
        flipY.Checked |= lockedFlipY;
        foreach (CheckBox item in graphics.Concat(new CheckBox[6] { code, generalPalette, spritePalette, flipX, flipY, hitboxes }))
        {
            item.CheckedChanged += delegate
            {
                RefreshSelection();
            };
        }
        graphicsMode.SelectedIndexChanged += (_, _) => RefreshSelection();
        splitDynamicSections.CheckedChanged += (_, _) => RefreshSelection();
        useHitman.CheckedChanged += (_, _) => RefreshSelection();
        pixiJson.CheckedChanged += (_, _) => RefreshSelection();
        back.Click += delegate
        {
            step--;
            RefreshSelection();
        };
        properties.CellDoubleClick += delegate(object? _, DataGridViewCellEventArgs args)
        {
            if (args.RowIndex >= 0)
            {
                EditHitmanProperty();
            }
        };
        name.TextChanged += (_, _) => RefreshSelection();
        spriteType.SelectedIndexChanged += (_, _) => RefreshSelection();
        foreach (var bank in paletteBanks) bank.CheckedChanged += (_, _) => RefreshSelection();
        properties.CurrentCellDirtyStateChanged += delegate
        {
            if (properties.CurrentCell is DataGridViewCheckBoxCell && properties.IsCurrentCellDirty)
            {
                properties.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };
        properties.CellValueChanged += (_, _) => RefreshSelection();
        properties.CellFormatting += delegate(object? _, DataGridViewCellFormattingEventArgs args)
        {
            if (args.ColumnIndex == 2 && args.RowIndex >= 0)
            {
                DataGridViewRow dataGridViewRow2 = properties.Rows[args.RowIndex];
                if (dataGridViewRow2.Cells[1].Value is string text2 && HitmanOptions.IsKnown(text2))
                {
                    args.Value = HitmanOptions.Describe(text2, EffectiveProperty(dataGridViewRow2), singleHitboxPerPose);
                    args.FormattingApplied = true;
                }
                else
                {
                    object value2 = dataGridViewRow2.Cells[0].Value;
                    if (!(value2 is bool) || !(bool)value2)
                    {
                        args.Value = EffectiveProperty(dataGridViewRow2);
                        args.FormattingApplied = true;
                    }
                }
            }
        };
        loadProperties.Click += delegate
        {
            LoadProperties();
        };
        accept.Click += delegate
        {
            properties.EndEdit();
            if (accept.Enabled)
            {
                if (step < pages.Length)
                {
                    step++;
                    RefreshSelection();
                    if (step == pages.Length)
                    {
                        reviewTabs.SelectedTab = ((reviewTabs.TabPages.Contains(pixiPage) && pixiJson.Checked) ? pixiPage : filesPage);
                    }
                }
                else
                {
                    Options = ReadOptions();
                    DialogResult = DialogResult.OK;
                }
            }
        };
        DyxenStyle.ApplyButtons(this);
        RefreshSelection();
    }

    private static FlowLayoutPanel Page()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(24, 0, 24, 16)
        };
    }

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        FlowLayoutPanel footer = new FlowLayoutPanel();
        footer.AutoSize = true;
        footer.WrapContents = false;
        footer.Controls.AddRange(controls);
        return footer;
    }

    private void AddProperty(string property, string value)
    {
        if (!properties.Rows.Cast<DataGridViewRow>().Any((DataGridViewRow row) => string.Equals((string)row.Cells[1].Value, property, StringComparison.OrdinalIgnoreCase)))
        {
            int index = properties.Rows.Add(false, property, value);
            properties.Rows[index].Tag = value;
            var cells = properties.Rows[index].Cells;
            string description = Tips.Text("Hitman." + property);
            if (description.Length == 0) description = Tips.Text("Hitman.Custom");
            cells[0].ToolTipText = Tips.Text("Hitman.Override");
            cells[1].ToolTipText = Tips.Text("Hitman.Name") + Environment.NewLine + description;
            cells[2].ToolTipText = description + Environment.NewLine + Tips.Text("Hitman.Value");
            properties.Rows[index].Cells[2].ReadOnly = HitmanOptions.IsKnown(property);
        }
    }

    private string EffectiveProperty(DataGridViewRow row)
    {
        object value = row.Cells[0].Value;
        if (!(value is bool) || !(bool)value)
        {
            if (!((string)row.Cells[1].Value == "HitboxSystem") || !hitboxes.Checked)
            {
                return (string)row.Tag;
            }
            return "03";
        }
        return row.Cells[2].Value as string;
    }

    private void EditHitmanProperty()
    {
        if (properties.CurrentRow?.Cells[1].Value is string text && HitmanOptions.IsKnown(text))
        {
            DataGridViewRow currentRow = properties.CurrentRow;
            string text2 = HitmanOptions.Edit(this, text, EffectiveProperty(currentRow), singleHitboxPerPose);
            if (text2 != null)
            {
                currentRow.Cells[2].Value = text2;
                currentRow.Cells[0].Value = true;
            }
        }
    }

    private void LoadProperties()
    {
        using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog
        {
            Description = Language.Ui("Select Hitman Tool's CustomProperties folder")
        };
        if (folderBrowserDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        try
        {
            foreach (string item in from path in Directory.EnumerateFiles(folderBrowserDialog.SelectedPath, "*.json")
                orderby path
                select path)
            {
                using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(item));
                if (jsonDocument.RootElement.ValueKind == JsonValueKind.Object && jsonDocument.RootElement.TryGetProperty("Name", out var value) && value.ValueKind == JsonValueKind.String && jsonDocument.RootElement.TryGetProperty("DefaultValueCustom", out var value2) && value2.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) && IsHexByte(value2.GetString()))
                {
                    AddProperty(value.GetString(), value2.GetString().ToUpperInvariant());
                }
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
        {
            MessageBox.Show(this, ex.Message, Language.Ui("Could not load properties"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
        }
    }

    private static bool IsHexByte(string value)
    {
        byte result;
        if (value != null && value.Length == 2)
        {
            return byte.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out result);
        }
        return false;
    }

    private SpriteExportOptions ReadOptions()
    {
        Dictionary<string, string> dictionary = new Dictionary<string, string>();
        ExportSpriteType exportSpriteType = (ExportSpriteType)spriteType.SelectedItem;
        GraphicsExportMode mode = ((ModeChoice)graphicsMode.SelectedItem).Mode;
        if (useHitman.Checked && code.Checked && exportSpriteType == ExportSpriteType.Normal)
        {
            foreach (DataGridViewRow item in (IEnumerable)properties.Rows)
            {
                object value = item.Cells[0].Value;
                if (value is bool && (bool)value)
                {
                    dictionary.Add((string)item.Cells[1].Value, (EffectiveProperty(item) ?? "").ToUpperInvariant());
                }
            }
        }
        var selected = mode == GraphicsExportMode.DynamicXtremeDynamic && spritePalette.Checked
            ? paletteBanks.Where(bank => bank.Checked).Select(bank => (PaletteId)bank.Tag).ToArray()
            : Array.Empty<PaletteId>();
        return new SpriteExportOptions(name.Text, code.Checked, graphics.Select((CheckBox item) => item.Checked).ToArray(), generalPalette.Checked, selected.Length > 0 ? selected[0] : null, exportSpriteType, lockedFlipX || flipX.Checked, lockedFlipY || flipY.Checked, code.Checked && hitboxes.Checked && useHitman.Checked, dictionary, mode == GraphicsExportMode.Standalone)
        {
            GraphicsMode = mode,
            PaletteBanks = selected,
            SplitDynamicSections = splitDynamicSections.Checked,
            UseHitman = useHitman.Checked,
            PixiJson = ((step == 2 && code.Checked && pixiJson.Checked && exportSpriteType == ExportSpriteType.Normal) ? pixi.ExportJson(name.Text + ".asm", selected.Length > 0) : null)
        };
    }

    private (string Text, int Count) CompareGraphics()
    {
        if (comparisonCache is { } cached) return cached;
        try
        {
            var unsplit = measureGraphics(false);
            var split = measureGraphics(true);
            int saved = unsplit.GraphicsBytes - split.GraphicsBytes;
            string change = saved == 0 ? Language.Ui("No savings") :
                $"{Math.Abs(saved):N0} B {(saved > 0 ? Language.Ui("saved") : Language.Ui("more"))} ({100.0 * Math.Abs(saved) / unsplit.GraphicsBytes:0.#}%)";
            string sections = split.SectionCount == 1 ? Language.Ui("1 section") : $"{split.SectionCount} " + Language.Ui("sections");
            string text = Language.Ui("With splitting") + $"   •   {sections}   •   {change}\n" +
                Language.Ui("Graphics") + $"   {unsplit.GraphicsBytes:N0} B → {split.GraphicsBytes:N0} B\n" +
                Language.Ui(".bin files with padding") + $"   {unsplit.BinaryBytes:N0} B → {split.BinaryBytes:N0} B";
            comparisonCache = (text, split.SectionCount);
        }
        catch (InvalidDataException ex)
        {
            comparisonCache = (Language.Ui("Comparison unavailable.") + " " + ex.Message, 0);
        }
        return comparisonCache.Value;
    }

    private void RefreshSelection()
    {
        SpriteExportOptions options = ReadOptions();
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].Visible = i == step;
        }
        if (step < pages.Length)
        {
            pages[step].BringToFront();
        }
        review.Visible = step == pages.Length;
        heading.Text = step switch
        {
            0 => Language.Ui("Sprite configuration"),
            1 => Language.Ui("Resources and interaction"),
            _ => Language.Ui("Review export"),
        };
        back.Visible = step > 0;
        accept.Text = ((step == pages.Length) ? Language.Ui("Export") : Language.Ui("Next"));
        hitboxes.Visible = options.UseHitman;
        hitboxes.Enabled = options.Code;
        properties.Invalidate();
        flipX.Enabled = options.Code && !lockedFlipX;
        flipY.Enabled = options.Code && !lockedFlipY;
        Tips.Set(graphicsMode, "Export.Mode", options.GraphicsMode switch
        {
            GraphicsExportMode.Standalone => "Export.Standalone",
            GraphicsExportMode.DynamicXtremeStatic => "Export.Static",
            _ => "Export.Dynamic"
        });
        bool visible = options.GraphicsMode == GraphicsExportMode.DynamicXtremeDynamic;
        spritePalette.Parent.Visible = visible;
        splitDynamicSections.Parent.Visible = visible;
        int sectionCount = 1;
        if (visible && measureGraphics != null)
        {
            var comparison = CompareGraphics();
            if (options.SplitDynamicSections) sectionCount = comparison.Count;
            int missing = SpriteResourceExport.UnassignedHashes(options.SpriteType.ToString(), sectionCount);
            Tips.Set(splitSummary, options.Code && missing > 0 ? ["Export.Savings", "Export.MissingRAM"] : ["Export.Savings"]);
            splitSummary.Text = comparison.Text + (options.Code && missing > 0
                ? "\n" + Language.Ui("Assign {0} extra hash table(s) in ASM before insertion.", missing) : "");
        }
        bool showBanks = visible && spritePalette.Checked;
        pixi.SetDynamicPalette(showBanks);
        foreach (var row in paletteBanks.Chunk(8)) row[0].Parent.Visible = showBanks;
        paletteVersions.Visible = showBanks;
        paletteVersions.Text = options.PaletteBanks.Length == 0 ? Language.Ui("Select at least one palette.")
            : Language.Ui("Versions") + "  " + string.Join("   ", options.PaletteBanks.Select((bank, i) => "$" + i.ToString("X") + " → " + bank));
        properties.Visible = loadProperties.Parent.Visible = options.UseHitman && options.Code && options.SpriteType == ExportSpriteType.Normal;
        bool canExportPixi = options.Code && options.SpriteType == ExportSpriteType.Normal;
        if (canExportPixi && !reviewTabs.TabPages.Contains(pixiPage))
        {
            reviewTabs.TabPages.Insert(0, pixiPage);
        }
        else if (!canExportPixi && reviewTabs.TabPages.Contains(pixiPage))
        {
            reviewTabs.TabPages.Remove(pixiPage);
        }
        pixi.Visible = pixiJson.Checked;
        bool validName = Regex.IsMatch(options.Name, "\\A[A-Za-z][A-Za-z0-9]*\\z") && !Regex.IsMatch(options.Name, "\\A(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\\z", RegexOptions.IgnoreCase);
        bool validProperties = options.HitmanProperties.Values.All(IsHexByte);
        nameError.Text = (validName ? "" : Language.Ui("Use letters and digits, starting with a letter. Avoid reserved Windows names."));
        asmStatus.Text = (validProperties ? "" : Language.Ui("Enter two hex digits for each overridden property."));
        string[] array = options.FileNames(visible, hasAnimations, sectionCount).ToArray();
        preview.Text = (validName ? string.Join(Environment.NewLine, new string[1] { options.OutputDirectory(ExportDirectory ?? "") }.Concat(array)) : "");
        if (options.Code && options.SpriteType != ExportSpriteType.Normal)
        {
            TextBox textBox = preview;
            textBox.Text = textBox.Text + Environment.NewLine + Environment.NewLine + ((options.SpriteType == ExportSpriteType.Cluster) ? "CLUSTER:" : "EXTENDED:") + Environment.NewLine + "NN " + options.Name + ".asm";
        }
        string actionTip = !validName ? "Export.InvalidName" : step == 0 ? "Export.Next" :
            !validProperties ? "Export.InvalidProperty" : showBanks && options.PaletteBanks.Length == 0 ? "Export.NoBank" :
            array.Length == 0 ? "Export.NoResources" : step == pages.Length ? "Export.Save" : "Export.Next";
        Tips.Set(accept, actionTip);
        Tips.Set(heading, actionTip);
        accept.Enabled = validName && (step == 0 || (validProperties && array.Length != 0 && (!showBanks || options.PaletteBanks.Length > 0)));
    }
}

public enum GraphicsExportMode
{
    Standalone,
    DynamicXtremeStatic,
    DynamicXtremeDynamic
}

public enum ExportSpriteType
{
    Normal,
    Cluster,
    Extended
}

public sealed record SpriteExportOptions(string Name, bool Code, bool[] Graphics, bool GeneralPalette, PaletteId? SpritePalette, ExportSpriteType SpriteType, bool FlipX, bool FlipY, bool Hitboxes, IReadOnlyDictionary<string, string> HitmanProperties, bool Standalone = false)
{
    public GraphicsExportMode GraphicsMode { get; init; } = GraphicsExportMode.DynamicXtremeStatic;

    public bool UseHitman { get; init; } = true;

    public bool SplitDynamicSections { get; init; } = true;

    public string PixiJson { get; init; }

    public bool IncludesCurrentAsm => Code;
    public PaletteId[] PaletteBanks { get; init; } = SpritePalette is PaletteId bank ? [bank] : [];
    public string[] PaletteFiles => PaletteBanks.Select((_, index) => $"{Name}Pal{index + 1}.bin").ToArray();

    public string OutputDirectory(string directory)
    {
        return Path.Combine(directory, Name);
    }

    public IEnumerable<string> FileNames(bool isDynamic, bool hasAnimations = false, int sectionCount = 1)
    {
        for (int i = 0; i < Graphics.Length; i++)
        {
            if (Graphics[i])
            {
                yield return $"{Name}SP{i + 1}.bin";
            }
        }
        if (GeneralPalette)
        {
            yield return Name + ".pal";
        }
        foreach (string file in PaletteFiles) yield return Path.Combine("DynamicXtreme", file);
        if (!Code)
        {
            yield break;
        }
        yield return Name + ".asm";
        if (hasAnimations)
        {
            yield return Name + "Animations.asm";
        }
        if (Standalone)
        {
            yield return Path.Combine("Dyxen", Name + "Poses.asm");
        }
        else
        {
            for (int i = 0; i < Math.Max(1, sectionCount); i++)
            {
                string resource = sectionCount > 1 ? $"{Name}Section{i}" : Name;
                yield return Path.Combine("DynamicXtreme", resource + ".drawinfo");
                if (!isDynamic) continue;
                yield return Path.Combine("DynamicXtreme", resource + ".dynamicinfo");
                yield return Path.Combine("DynamicXtreme", resource + ".bin");
            }
        }
        if (Hitboxes)
        {
            yield return Path.Combine("HitmanTool", Name + ".hitboxinfo");
        }
        if (UseHitman && SpriteType == ExportSpriteType.Normal)
        {
            yield return Path.Combine("HitmanTool", Name + ".hitman.json");
        }
        if (PixiJson != null)
        {
            yield return Name + ".json";
        }
    }
}


public static class DyxenStyle
{
    public static void ApplyButtons(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is Button button)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.UseVisualStyleBackColor = false;
                button.BackColor = Color.FromArgb(70, 40, 150);
                button.ForeColor = Color.FromArgb(224, 224, 248);
                button.FlatAppearance.BorderColor = Color.FromArgb(35, 20, 75);
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(105, 60, 224);
            }
            if (child.HasChildren) ApplyButtons(child);
        }
    }
}
