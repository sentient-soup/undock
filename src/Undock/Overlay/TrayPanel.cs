using System.Drawing;
using System.Drawing.Drawing2D;
using Undock.SystemInfo;

namespace Undock.Overlay;

/// <summary>
/// Bottom bar: system tray icons with full click interaction.
/// </summary>
internal sealed class TrayPanel : BasePanel
{
    private const int IconSize = 20;
    private const int IconSpacing = 8;
    private const int HitPad = 3;

    private static readonly Color HoverBg = Color.FromArgb(40, 255, 255, 255);

    private readonly TaskbarHider? _taskbarHider;
    private List<TrayIconEntry> _icons = new();
    private List<Rectangle> _iconRects = new();
    private int _hoveredIndex = -1;
    private readonly System.Windows.Forms.Timer _refreshTimer;
    private readonly ToolTip _tooltip;
    private int _lastTooltipIndex = -1;

    public TrayPanel(TaskbarHider? taskbarHider = null)
    {
        _taskbarHider = taskbarHider;

        _refreshTimer = new System.Windows.Forms.Timer { Interval = 3000 };
        _refreshTimer.Tick += (_, _) => RefreshIcons();

        _tooltip = new ToolTip
        {
            InitialDelay = 400,
            ReshowDelay = 200,
            AutoPopDelay = 5000
        };
    }

    public override void OnBeforeShow()
    {
        RefreshIcons();
        _refreshTimer.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
        {
            _refreshTimer.Stop();
            _hoveredIndex = -1;
            _lastTooltipIndex = -1;
        }
    }

    private void RefreshIcons()
    {
        var oldIcons = _icons;
        _icons = TrayIconInfo.Query();

        foreach (var old in oldIcons)
            old.Dispose();

        _iconRects.Clear();
        _hoveredIndex = -1;
        _lastTooltipIndex = -1;

        if (IsHandleCreated)
            Invalidate();
    }

    protected override void PaintContent(Graphics g)
    {
        if (_icons.Count == 0)
        {
            using var font = new Font("Segoe UI", 7.5f, FontStyle.Regular);
            using var dimBrush = new SolidBrush(TextDim);
            int cy = (Height - 12) / 2;
            g.DrawString("SYSTEM TRAY", font, dimBrush, Pad, cy);
            return;
        }

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        int totalWidth = _icons.Count * IconSize + (_icons.Count - 1) * IconSpacing;
        int startX = (Width - totalWidth) / 2;
        int iconY = (Height - IconSize) / 2;

        _iconRects.Clear();

        for (int i = 0; i < _icons.Count; i++)
        {
            int x = startX + i * (IconSize + IconSpacing);
            var drawRect = new Rectangle(x, iconY, IconSize, IconSize);
            var hitRect = new Rectangle(x - HitPad, iconY - HitPad, IconSize + HitPad * 2, IconSize + HitPad * 2);
            _iconRects.Add(hitRect);

            if (i == _hoveredIndex)
            {
                using var hoverBrush = new SolidBrush(HoverBg);
                using var hoverPath = CreateRoundedRect(hitRect, 4);
                g.FillPath(hoverBrush, hoverPath);
            }

            if (_icons[i].IconBitmap != null)
            {
                g.DrawImage(_icons[i].IconBitmap!, drawRect);
            }
            else
            {
                using var dimBrush = new SolidBrush(Color.FromArgb(60, 255, 255, 255));
                g.FillEllipse(dimBrush, drawRect);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int oldHover = _hoveredIndex;
        _hoveredIndex = -1;

        for (int i = 0; i < _iconRects.Count; i++)
        {
            if (_iconRects[i].Contains(e.Location))
            {
                _hoveredIndex = i;
                break;
            }
        }

        if (oldHover != _hoveredIndex)
        {
            Invalidate();

            if (_hoveredIndex >= 0 && _hoveredIndex != _lastTooltipIndex && _hoveredIndex < _icons.Count)
            {
                string tip = _icons[_hoveredIndex].Tooltip;
                if (!string.IsNullOrEmpty(tip))
                    _tooltip.SetToolTip(this, tip);
                else
                    _tooltip.SetToolTip(this, null);
                _lastTooltipIndex = _hoveredIndex;
            }
            else if (_hoveredIndex < 0)
            {
                _tooltip.SetToolTip(this, null);
                _lastTooltipIndex = -1;
            }
        }

        Cursor = _hoveredIndex >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex >= 0)
        {
            _hoveredIndex = -1;
            _lastTooltipIndex = -1;
            _tooltip.SetToolTip(this, null);
            Invalidate();
        }
        Cursor = Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        if (_hoveredIndex < 0 || _hoveredIndex >= _icons.Count) return;
        var entry = _icons[_hoveredIndex];

        if (e.Button == MouseButtons.Left)
            TrayIconInfo.SendClick(entry, rightClick: false, _taskbarHider);
        else if (e.Button == MouseButtons.Right)
            TrayIconInfo.SendClick(entry, rightClick: true, _taskbarHider);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            _tooltip.Dispose();
            foreach (var icon in _icons)
                icon.Dispose();
            _icons.Clear();
        }
        base.Dispose(disposing);
    }
}
