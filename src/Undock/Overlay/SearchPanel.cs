using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Undock.SystemInfo;

namespace Undock.Overlay;

/// <summary>
/// Center panel: app search with TextBox + scrollable results list.
/// PowerToys Run-style layout with icons, subtitles, accent bar.
/// </summary>
internal sealed class SearchPanel : BasePanel
{
    private const int ItemHeight = 48;
    private const int SearchBoxHeight = 36;
    private const int IconSize = 32;
    private const int TextLeftPad = 52;
    private const int AccentBorderWidth = 3;
    private const int SearchGlyphWidth = 30;

    private static readonly Color ItemHover = Color.FromArgb(30, 255, 255, 255);
    private static readonly Color ItemSelected = Color.FromArgb(40, 255, 255, 255);
    private static readonly Color SearchBg = Color.FromArgb(255, 40, 40, 44);
    private static readonly Color PlaceholderFallbackBg = Color.FromArgb(255, 60, 60, 66);

    private TextBox _searchBox;
    private List<AppEntry> _allApps = new();
    private List<AppEntry> _filtered = new();
    private List<Rectangle> _itemRects = new();
    private int _hoveredItem = -1;
    private int _selectedIndex;
    private int _scrollOffset;

    public SearchPanel()
    {
        _searchBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = SearchBg,
            ForeColor = Color.FromArgb(230, 230, 235),
            Font = new Font("Segoe UI", 11f),
            PlaceholderText = "Type to search..."
        };
        _searchBox.TextChanged += (_, _) =>
        {
            ApplyFilter();
            Invalidate();
        };
        _searchBox.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Escape:
                    InvokeEscape();
                    e.Handled = true;
                    break;
                case Keys.Down:
                    if (_filtered.Count > 0)
                    {
                        _selectedIndex = Math.Min(_selectedIndex + 1, _filtered.Count - 1);
                        EnsureSelectedVisible();
                        Invalidate();
                    }
                    e.Handled = true;
                    break;
                case Keys.Up:
                    if (_filtered.Count > 0)
                    {
                        _selectedIndex = Math.Max(_selectedIndex - 1, 0);
                        EnsureSelectedVisible();
                        Invalidate();
                    }
                    e.Handled = true;
                    break;
                case Keys.Enter:
                    if (_selectedIndex >= 0 && _selectedIndex < _filtered.Count)
                    {
                        InvokeEscape();
                        AppLauncher.Launch(_filtered[_selectedIndex]);
                    }
                    e.Handled = true;
                    break;
            }
        };
        Controls.Add(_searchBox);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        // Indent the textbox to leave room for the magnifying glass glyph
        _searchBox.Location = new Point(Pad + SearchGlyphWidth + 4, Pad + 8);
        _searchBox.Width = Width - Pad * 2 - SearchGlyphWidth - 8;
        _searchBox.Height = SearchBoxHeight - 8;
    }

    public override void OnBeforeShow()
    {
        _allApps = AppLauncher.QueryAll();
        _searchBox.Text = "";
        _scrollOffset = 0;
        _hoveredItem = -1;
        _selectedIndex = 0;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string query = _searchBox.Text.Trim();
        _scrollOffset = 0;
        _hoveredItem = -1;
        _selectedIndex = 0;

        if (string.IsNullOrEmpty(query))
            _filtered = new List<AppEntry>(_allApps);
        else
            _filtered = _allApps
                .Where(a => a.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
    }

    private void EnsureSelectedVisible()
    {
        int listY = Pad + SearchBoxHeight + 12 + 14;
        int availableH = Height - listY - 8;
        int maxVisible = Math.Max(1, availableH / ItemHeight);

        if (_selectedIndex < _scrollOffset)
            _scrollOffset = _selectedIndex;
        else if (_selectedIndex >= _scrollOffset + maxVisible)
            _scrollOffset = _selectedIndex - maxVisible + 1;
    }

    protected override void PaintContent(Graphics g)
    {
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using var headerFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        using var dimBrush = new SolidBrush(TextDim);

        // Search box background
        var searchBgRect = new Rectangle(Pad, Pad, Width - Pad * 2, SearchBoxHeight + 8);
        using var searchBrush = new SolidBrush(SearchBg);
        using var searchPath = CreateRoundedRect(searchBgRect, 6);
        g.FillPath(searchBrush, searchPath);

        // Magnifying glass glyph (Segoe MDL2 Assets)
        using var glyphFont = new Font("Segoe MDL2 Assets", 12f);
        using var glyphBrush = new SolidBrush(TextDim);
        g.DrawString("\uE721", glyphFont, glyphBrush, Pad + 6, Pad + 10);

        // Results count
        int listY = Pad + SearchBoxHeight + 12;
        g.DrawString($"{_filtered.Count} apps", headerFont, dimBrush, Pad, listY);
        listY += 14;

        // Results
        using var nameFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        using var subtitleFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        using var mainBrush = new SolidBrush(TextMain);
        using var hoverBrush = new SolidBrush(ItemHover);
        using var selectedBrush = new SolidBrush(ItemSelected);
        using var accentBrush = new SolidBrush(TextAccent);
        using var placeholderBgBrush = new SolidBrush(PlaceholderFallbackBg);
        using var placeholderTextBrush = new SolidBrush(TextDim);

        int availableH = Height - listY - 8;
        int maxVisible = Math.Max(1, availableH / ItemHeight);
        int itemCount = Math.Min(_filtered.Count - _scrollOffset, maxVisible);

        int textAreaWidth = Width - Pad * 2 - TextLeftPad - 8;

        _itemRects.Clear();
        for (int i = 0; i < itemCount; i++)
        {
            int idx = _scrollOffset + i;
            var itemRect = new Rectangle(Pad - 2, listY, Width - Pad * 2 + 4, ItemHeight);
            _itemRects.Add(itemRect);

            bool isSelected = idx == _selectedIndex;
            bool isHovered = i == _hoveredItem;

            // Background highlight
            if (isSelected || isHovered)
            {
                using var hp = CreateRoundedRect(itemRect, 4);
                g.FillPath(isSelected ? selectedBrush : hoverBrush, hp);
            }

            // Accent bar on selected item
            if (isSelected)
            {
                var accentRect = new Rectangle(itemRect.X, itemRect.Y + 6,
                    AccentBorderWidth, itemRect.Height - 12);
                using var accentPath = CreateRoundedRect(accentRect, 2);
                g.FillPath(accentBrush, accentPath);
            }

            var app = _filtered[idx];
            int iconX = Pad + 8;
            int iconY = listY + (ItemHeight - IconSize) / 2;

            // Icon or fallback placeholder
            if (app.Icon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(app.Icon, iconX, iconY, IconSize, IconSize);
            }
            else
            {
                // Rounded gray square with first letter
                var placeholderRect = new Rectangle(iconX, iconY, IconSize, IconSize);
                using var placeholderPath = CreateRoundedRect(placeholderRect, 6);
                g.FillPath(placeholderBgBrush, placeholderPath);

                string initial = app.Name.Length > 0 ? app.Name[..1].ToUpperInvariant() : "?";
                using var initialFont = new Font("Segoe UI", 13f, FontStyle.Bold);
                var initSize = g.MeasureString(initial, initialFont);
                g.DrawString(initial, initialFont, placeholderTextBrush,
                    iconX + (IconSize - initSize.Width) / 2,
                    iconY + (IconSize - initSize.Height) / 2);
            }

            // App name (top line)
            int textX = Pad + TextLeftPad;
            string name = app.Name;
            var nameSize = g.MeasureString(name, nameFont);
            if (nameSize.Width > textAreaWidth)
                name = TruncateWithEllipsis(g, name, nameFont, textAreaWidth);
            g.DrawString(name, nameFont, mainBrush, textX, listY + 5);

            // Subtitle (bottom line)
            string subtitle = !string.IsNullOrEmpty(app.Type) ? app.Type : "Application";
            var subtitleSize = g.MeasureString(subtitle, subtitleFont);
            if (subtitleSize.Width > textAreaWidth)
                subtitle = TruncateWithEllipsis(g, subtitle, subtitleFont, textAreaWidth);
            g.DrawString(subtitle, subtitleFont, dimBrush, textX, listY + 25);

            listY += ItemHeight;
        }

        // Scroll indicator
        if (_filtered.Count > maxVisible && maxVisible > 0)
        {
            string scrollInfo = $"{_scrollOffset + 1}-{Math.Min(_scrollOffset + itemCount, _filtered.Count)} of {_filtered.Count}";
            var scrollSize = g.MeasureString(scrollInfo, headerFont);
            g.DrawString(scrollInfo, headerFont, dimBrush,
                Width - Pad - scrollSize.Width, Height - Pad - 4);
        }
    }

    private static string TruncateWithEllipsis(Graphics g, string text, Font font, int maxWidth)
    {
        for (int len = text.Length - 1; len > 0; len--)
        {
            string candidate = text[..len] + "...";
            if (g.MeasureString(candidate, font).Width <= maxWidth)
                return candidate;
        }
        return "...";
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);

        int listY = Pad + SearchBoxHeight + 12 + 14;
        int availableH = Height - listY - 8;
        int maxVisible = Math.Max(1, availableH / ItemHeight);
        int maxScroll = Math.Max(0, _filtered.Count - maxVisible);

        if (e.Delta > 0)
            _scrollOffset = Math.Max(0, _scrollOffset - 3);
        else
            _scrollOffset = Math.Min(maxScroll, _scrollOffset + 3);

        _hoveredItem = -1;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int old = _hoveredItem;
        _hoveredItem = -1;
        for (int i = 0; i < _itemRects.Count; i++)
        {
            if (_itemRects[i].Contains(e.Location))
            {
                _hoveredItem = i;
                break;
            }
        }
        if (old != _hoveredItem) Invalidate();
        Cursor = _hoveredItem >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        for (int i = 0; i < _itemRects.Count; i++)
        {
            if (_itemRects[i].Contains(e.Location))
            {
                int idx = _scrollOffset + i;
                if (idx < _filtered.Count)
                {
                    _selectedIndex = idx;
                    InvokeEscape();
                    AppLauncher.Launch(_filtered[idx]);
                }
                return;
            }
        }
        _searchBox.Focus();
    }
}
