using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SMWControlibControls;

// Keep the complete caption separate from the text painted by WinForms.
internal sealed class Caption
{
    private readonly Control control;
    private bool fitting;
    private string tooltipCaption;
    public string FullText { get; private set; }
    public bool Clipped => control.Text != FullText;

    public Caption(Control control)
    {
        this.control = control;
        FullText = control.Text;
        // Native AutoEllipsis creates a second tooltip that hides the help text.
        if (control is Label label) label.AutoEllipsis = false;
        if (control is ButtonBase button) button.AutoEllipsis = false;
        control.TextChanged += (_, _) =>
        {
            if (fitting) return;
            FullText = control.Text;
            Fit();
        };
        control.SizeChanged += Refit;
        control.FontChanged += Refit;
        control.VisibleChanged += Refit;
        if ((control.AutoSize || control is TabPage) && control.Parent is Control parent)
        {
            parent.ClientSizeChanged += Refit;
            control.Disposed += (_, _) => parent.ClientSizeChanged -= Refit;
        }
    }

    private void Refit(object sender, EventArgs e) => Fit();

    public void Fit()
    {
        if (fitting || control.IsDisposed || control.Parent == null) return;
        fitting = true;
        try
        {
            string display = Shorten();
            if (control.Text != display) control.Text = display;
            string next = Clipped ? FullText : null;
            if (control is TabPage page && page.Parent is TabControl tabs)
            {
                tabs.ShowToolTips = true;
                page.ToolTipText = next ?? "";
            }
            else if (tooltipCaption != next)
            {
                tooltipCaption = next;
                Tips.CaptionChanged(control);
            }
        }
        finally { fitting = false; }
    }

    private int AvailableWidth()
    {
        var parent = control.Parent;
        if (control is TabPage && parent is TabControl tabs)
            return (tabs.ClientSize.Width - 8) / Math.Max(1, tabs.TabCount) - 2 * tabs.Padding.X;
        if (!control.AutoSize) return control.ClientSize.Width;
        int width = parent.ClientSize.Width - parent.Padding.Right - control.Left - control.Margin.Right;
        if (parent is TableLayoutPanel table)
        {
            int column = table.GetColumn(control);
            if (column >= 0 && column < table.ColumnStyles.Count && table.ColumnStyles[column].SizeType == SizeType.Absolute)
                return (int)table.ColumnStyles[column].Width - control.Margin.Horizontal;
        }
        if (parent is FlowLayoutPanel or TableLayoutPanel)
        {
            // An AutoSize row can already be wider than its viewport.
            var viewport = parent;
            while (viewport.AutoSize && viewport.Parent != null) viewport = viewport.Parent;
            width = viewport.ClientSize.Width - viewport.Padding.Horizontal - control.Margin.Horizontal;
            if (parent is FlowLayoutPanel { WrapContents: false, FlowDirection: FlowDirection.LeftToRight })
            {
                int flexible = 0;
                foreach (Control sibling in parent.Controls)
                {
                    width -= sibling.Margin.Horizontal;
                    if (sibling.AutoSize) flexible++;
                    else width -= sibling.Width;
                }
                width /= Math.Max(1, flexible);
            }
        }
        else
        {
            foreach (Control sibling in parent.Controls)
            {
                if (control.Visible && !sibling.Visible) continue;
                int overlap = Math.Min(control.Bottom, sibling.Bottom) - Math.Max(control.Top, sibling.Top);
                if (sibling.Left > control.Left && overlap * 2 >= Math.Min(control.Height, sibling.Height))
                    width = Math.Min(width, sibling.Left - control.Left - control.Margin.Right);
            }
        }
        return width;
    }

    private string Shorten()
    {
        if (FullText.Length == 0) return FullText;
        int width = AvailableWidth() - control.Padding.Horizontal;
        int height = control.ClientSize.Height - control.Padding.Vertical;
        if (control is ButtonBase button)
        {
            width -= button is CheckBox or RadioButton ? control.LogicalToDeviceUnits(18) : control.LogicalToDeviceUnits(10);
            height -= control.LogicalToDeviceUnits(4);
            if (button.Image != null)
            {
                if (button.TextImageRelation is TextImageRelation.ImageBeforeText or TextImageRelation.TextBeforeImage)
                    width -= button.Image.Width;
                if (button.TextImageRelation is TextImageRelation.ImageAboveText or TextImageRelation.TextAboveImage)
                    height -= button.Image.Height;
            }
        }
        if (width <= 0) return FullText;
        bool wrap = control is not TabPage && !control.AutoSize && height >= 2 * control.Font.Height;
        if (control.AutoSize && control.MaximumSize.Width > 0 && control.MaximumSize.Width <= width)
            return FullText;
        var flags = TextFormatFlags.NoPrefix | (wrap ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine);
        bool Fits(string text)
        {
            Size size = TextRenderer.MeasureText(text, control.Font, new Size(width, int.MaxValue), flags);
            return size.Width <= width && (!wrap || size.Height <= height);
        }

        if (Fits(FullText)) return FullText;
        // Search only at grapheme boundaries so a translation can use combining accents.
        int[] starts = StringInfo.ParseCombiningCharacters(FullText);
        int low = 0, high = starts.Length;
        string Prefix(int count) => FullText[..starts[count]].TrimEnd() + "…";
        while (low + 1 < high)
        {
            int mid = (low + high) / 2;
            if (Fits(Prefix(mid))) low = mid;
            else high = mid;
        }
        return Prefix(low);
    }
}
