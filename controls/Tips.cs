using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using SMWControlibBackend;

namespace SMWControlibControls;

public static class Tips
{
    private static readonly ConditionalWeakTable<Control, string[]> bindings = new();
    private static readonly ConditionalWeakTable<Form, ToolTip> providers = new();
    private static readonly ConditionalWeakTable<object, string> originals = new();
    private static readonly ConditionalWeakTable<Control, Caption> captions = new();

    public static void Localize(Control control)
    {
        if (control is GraphicsControls.SpriteGridController) originals.TryAdd(control, "");
        if (control is Label or ButtonBase or TabPage or Form or GroupBox &&
            (originals.TryGetValue(control, out _) || Language.HasCaption(control.Text)))
            control.Text = Language.Ui(originals.GetValue(control, _ => control.Text));
        if (control is Label or ButtonBase or TabPage && control is not GraphicsControls.ImageButton &&
            !captions.TryGetValue(control, out _))
        {
            var caption = new Caption(control);
            captions.Add(control, caption);
            caption.Fit();
        }
        if (control is DataGridView grid)
            foreach (DataGridViewColumn column in grid.Columns)
                column.HeaderText = Language.Ui(column.HeaderText);
        if (control is MenuStrip strip)
            TranslateMenu(strip.Items);
        foreach (Control child in control.Controls) Localize(child);
    }

    private static void TranslateMenu(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            item.Text = Language.Ui(originals.GetValue(item, _ => item.Text));
            if (item is ToolStripMenuItem menu) TranslateMenu(menu.DropDownItems);
        }
    }

    public static string Text(string id) => Wrap(Language.Get(id));

    private static string Wrap(string value)
    {
        var text = new StringBuilder(value);
        int start = 0;
        for (int i = 0; i < text.Length; i++)
            if (i - start >= 60 && text[i] == ' ')
            {
                text[i] = '\n';
                start = i + 1;
            }
        return text.ToString();
    }

    public static void Set(Control control, params string[] ids)
    {
        if (bindings.TryGetValue(control, out var previous))
        {
            if (previous.SequenceEqual(ids)) return;
        }
        else
        {
            control.HandleCreated += (sender, _) => Apply((Control)sender);
            control.HandleDestroyed += (sender, _) =>
            {
                var target = (Control)sender;
                if (target.FindForm() is Form owner && providers.TryGetValue(owner, out var provider))
                    provider.SetToolTip(target, null);
            };
        }
        bindings.AddOrUpdate(control, ids);
        if (control.IsHandleCreated) Apply(control);
        if (control is GraphicsControls.ImageButton or PictureBox or NumericUpDown)
            foreach (Control child in control.Controls) Set(child, ids);
    }

    private static void Apply(Control control)
    {
        if (control.FindForm() is not Form form || form.IsDisposed || !bindings.TryGetValue(control, out var ids)) return;
        var tip = providers.GetValue(form, owner =>
        {
            var provider = new ToolTip { AutoPopDelay = 15000, InitialDelay = 550, ReshowDelay = 150 };
            owner.Disposed += (_, _) => provider.Dispose();
            return provider;
        });
        string help = string.Join(Environment.NewLine, Array.ConvertAll(ids, Text));
        if (captions.TryGetValue(control, out var caption) && caption.Clipped)
            help = Wrap(caption.FullText) + (help.Length == 0 ? "" : Environment.NewLine + Environment.NewLine + help);
        tip.SetToolTip(control, help);
    }

    internal static string FullText(Control control) =>
        captions.TryGetValue(control, out var caption) ? caption.FullText : control.Text;

    internal static void CaptionChanged(Control control)
    {
        if (!bindings.TryGetValue(control, out _)) Set(control);
        else if (control.IsHandleCreated) Apply(control);
    }

    public static void SetLanguage(string name)
    {
        try { Language.Select(name); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(e.Message, "Dyxen");
            return;
        }
        RefreshLanguage();
    }

    private static void RefreshLanguage()
    {
        // Pages removed for a project type can be attached again later.
        foreach (var entry in originals)
        {
            if (entry.Key is GraphicsControls.SpriteGridController grid && !grid.IsDisposed)
                grid.RefreshScope();
            else if (entry.Key is Control control && !control.IsDisposed)
                control.Text = Language.Ui(entry.Value);
            else if (entry.Key is ToolStripItem item && !item.IsDisposed)
                item.Text = Language.Ui(entry.Value);
        }
        foreach (var entry in bindings)
            if (entry.Key.IsHandleCreated && !entry.Key.IsDisposed) Apply(entry.Key);
    }
}
