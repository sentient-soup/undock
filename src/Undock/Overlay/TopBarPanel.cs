using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using Undock.SystemInfo;

namespace Undock.Overlay;

/// <summary>
/// Top status bar: left=datetime, center=media, right=battery+power.
/// </summary>
internal sealed class TopBarPanel : BasePanel
{
    private static readonly Color PowerHover = Color.FromArgb(255, 220, 80, 80);
    private static readonly Color ControlHover = Color.FromArgb(60, 255, 255, 255);

    private BatteryStatus _battery;
    private MediaStatus _media;
    private string _time = "";
    private string _date = "";

    // Hit-test regions
    private Rectangle _powerRect;
    private Rectangle _prevRect;
    private Rectangle _playPauseRect;
    private Rectangle _nextRect;
    private bool _powerHovered;
    private int _hoveredControl = -1; // 0=prev, 1=playpause, 2=next

    private ContextMenuStrip _powerMenu;

    public TopBarPanel()
    {
        _powerMenu = new ContextMenuStrip
        {
            BackColor = Color.FromArgb(36, 36, 40),
            ForeColor = Color.FromArgb(230, 230, 235),
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9.5f)
        };
        _powerMenu.Renderer = new DarkMenuRenderer();
        _powerMenu.Items.Add("Sleep", null, (_, _) =>
            Application.SetSuspendState(PowerState.Suspend, false, false));
        _powerMenu.Items.Add("Restart", null, (_, _) =>
            Process.Start("shutdown", "/r /t 0"));
        _powerMenu.Items.Add("Shut down", null, (_, _) =>
            Process.Start("shutdown", "/s /t 0"));
    }

    public override void OnBeforeShow()
    {
        _battery = BatteryInfo.Query();
        _media = MediaInfo.Query();
        _time = DateTime.Now.ToString("h:mm tt");
        _date = DateTime.Now.ToString("ddd, MMM d");
    }

    protected override void PaintContent(Graphics g)
    {
        using var font = new Font("Segoe UI", 10f);
        using var smallFont = new Font("Segoe UI", 8.5f);
        using var mainBrush = new SolidBrush(TextMain);
        using var accentBrush = new SolidBrush(TextAccent);
        using var dimBrush = new SolidBrush(TextDim);

        int cy = (Height - 16) / 2;

        // ── Left: Time + Date ──
        int x = Pad;
        g.DrawString(_time, font, mainBrush, x, cy);
        x += (int)g.MeasureString(_time, font).Width + 6;
        g.DrawString(_date, smallFont, dimBrush, x, cy + 2);

        // ── Right: Battery + Power (draw right-to-left) ──
        int rx = Width - Pad;

        // Power icon
        string powerGlyph = "\u23FB";
        using var powerFont = new Font("Segoe UI Symbol", 10f);
        var powerSize = g.MeasureString(powerGlyph, powerFont);
        int powerX = rx - (int)powerSize.Width;
        _powerRect = new Rectangle(powerX - 4, 2, (int)powerSize.Width + 8, Height - 4);
        using var powerBrush = new SolidBrush(_powerHovered ? PowerHover : TextDim);
        g.DrawString(powerGlyph, powerFont, powerBrush, powerX, cy);
        rx = powerX - 12;

        // Battery
        if (_battery.HasBattery)
        {
            string pct = _battery.Percent >= 0 ? $"{_battery.Percent}%" : "??";
            string state = _battery.IsCharging ? " CHG" : _battery.IsOnAC ? " AC" : "";
            string batteryText = $"{pct}{state}";
            var batSize = g.MeasureString(batteryText, smallFont);
            rx -= (int)batSize.Width;
            g.DrawString(batteryText, smallFont, accentBrush, rx, cy + 2);
            rx -= 8;
        }

        // ── Center: Media ──
        if (_media.HasSession && !string.IsNullOrEmpty(_media.Title))
        {
            PaintMedia(g, smallFont, mainBrush, dimBrush, cy, rx);
        }
    }

    private void PaintMedia(Graphics g, Font font, Brush mainBrush, Brush dimBrush, int cy, int rightBound)
    {
        // Available space for media section
        int leftDateEnd = Pad + (int)g.MeasureString(_time + " " + _date, font).Width + 20;
        int available = rightBound - leftDateEnd;
        if (available < 100) return; // too narrow

        int mx = leftDateEnd;

        // Album art thumbnail
        var thumb = MediaInfo.Thumbnail;
        int thumbSize = Height - 10;
        if (thumb != null)
        {
            var destRect = new Rectangle(mx, 5, thumbSize, thumbSize);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(thumb, destRect);
            mx += thumbSize + 8;
        }

        // Track info
        using var trackFont = new Font("Segoe UI", 8.5f);
        string trackText = _media.Title;
        if (!string.IsNullOrEmpty(_media.Artist))
            trackText += $"  -  {_media.Artist}";

        // Truncate to fit available space (leave room for controls)
        int controlsWidth = 90; // approx width of prev+play+next
        int maxTrackWidth = available - (thumb != null ? thumbSize + 8 : 0) - controlsWidth - 16;
        if (maxTrackWidth > 40)
        {
            string truncated = TruncateToFit(g, trackText, trackFont, maxTrackWidth);
            g.DrawString(truncated, trackFont, mainBrush, mx, cy + 2);
            mx += Math.Min((int)g.MeasureString(truncated, trackFont).Width, maxTrackWidth) + 12;
        }

        // Playback controls
        using var ctrlFont = new Font("Segoe UI Symbol", 9f);
        int btnW = 26;
        int btnH = Height - 8;
        int btnY = 4;

        // Previous
        _prevRect = new Rectangle(mx, btnY, btnW, btnH);
        PaintControlButton(g, _prevRect, "\u23EE", ctrlFont, dimBrush, 0);
        mx += btnW + 2;

        // Play/Pause
        _playPauseRect = new Rectangle(mx, btnY, btnW, btnH);
        string ppGlyph = _media.IsPlaying ? "\u23F8" : "\u25B6";
        PaintControlButton(g, _playPauseRect, ppGlyph, ctrlFont, mainBrush, 1);
        mx += btnW + 2;

        // Next
        _nextRect = new Rectangle(mx, btnY, btnW, btnH);
        PaintControlButton(g, _nextRect, "\u23ED", ctrlFont, dimBrush, 2);
    }

    private void PaintControlButton(Graphics g, Rectangle rect, string glyph, Font font, Brush defaultBrush, int index)
    {
        if (_hoveredControl == index)
        {
            using var hoverBrush = new SolidBrush(ControlHover);
            using var hoverPath = CreateRoundedRect(rect, 4);
            g.FillPath(hoverBrush, hoverPath);
        }

        var glyphSize = g.MeasureString(glyph, font);
        float gx = rect.X + (rect.Width - glyphSize.Width) / 2;
        float gy = rect.Y + (rect.Height - glyphSize.Height) / 2;
        g.DrawString(glyph, font, defaultBrush, gx, gy);
    }

    private static string TruncateToFit(Graphics g, string text, Font font, int maxWidth)
    {
        if (g.MeasureString(text, font).Width <= maxWidth)
            return text;

        for (int len = text.Length - 1; len > 0; len--)
        {
            string truncated = text[..len] + "...";
            if (g.MeasureString(truncated, font).Width <= maxWidth)
                return truncated;
        }
        return "...";
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        bool wasPower = _powerHovered;
        int wasCtrl = _hoveredControl;

        _powerHovered = _powerRect.Contains(e.Location);
        _hoveredControl = -1;
        if (_prevRect.Contains(e.Location)) _hoveredControl = 0;
        else if (_playPauseRect.Contains(e.Location)) _hoveredControl = 1;
        else if (_nextRect.Contains(e.Location)) _hoveredControl = 2;

        if (wasPower != _powerHovered || wasCtrl != _hoveredControl)
            Invalidate();

        Cursor = (_powerHovered || _hoveredControl >= 0) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        if (_powerRect.Contains(e.Location))
        {
            _powerMenu.Show(this, new Point(_powerRect.Left, Height));
            return;
        }

        if (_prevRect.Contains(e.Location))
        {
            MediaInfo.Previous();
            RefreshMedia();
            return;
        }
        if (_playPauseRect.Contains(e.Location))
        {
            MediaInfo.PlayPause();
            RefreshMedia();
            return;
        }
        if (_nextRect.Contains(e.Location))
        {
            MediaInfo.Next();
            RefreshMedia();
            return;
        }
    }

    private void RefreshMedia()
    {
        _media = MediaInfo.Query();
        Invalidate();
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Color.FromArgb(230, 230, 235);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected)
            {
                using var brush = new SolidBrush(Color.FromArgb(50, 255, 255, 255));
                e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
            }
        }
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder => Color.FromArgb(60, 60, 64);
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => Color.FromArgb(50, 255, 255, 255);
        public override Color MenuStripGradientBegin => Color.FromArgb(36, 36, 40);
        public override Color MenuStripGradientEnd => Color.FromArgb(36, 36, 40);
        public override Color ToolStripDropDownBackground => Color.FromArgb(36, 36, 40);
        public override Color ImageMarginGradientBegin => Color.FromArgb(36, 36, 40);
        public override Color ImageMarginGradientMiddle => Color.FromArgb(36, 36, 40);
        public override Color ImageMarginGradientEnd => Color.FromArgb(36, 36, 40);
    }
}
