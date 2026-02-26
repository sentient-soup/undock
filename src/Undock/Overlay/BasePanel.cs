using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Undock.Native;

namespace Undock.Overlay;

/// <summary>
/// Shared base class for all overlay panels.
/// Uses DWM rounded corners + dark mode on Win11.
/// Falls back to magenta TransparencyKey rounded rect.
/// Always paints an opaque background for clean ClearType text.
/// </summary>
internal abstract class BasePanel : Form
{
    protected const int CornerRadius = 8;
    protected const int Pad = 14;

    protected static readonly Color BgColor = Color.FromArgb(255, 28, 28, 32);
    protected static readonly Color TextMain = Color.FromArgb(240, 255, 255, 255);
    protected static readonly Color TextAccent = Color.FromArgb(255, 96, 170, 255);
    protected static readonly Color TextDim = Color.FromArgb(255, 150, 150, 158);
    protected static readonly Color SepColor = Color.FromArgb(255, 50, 50, 55);

    public event Action? EscapePressed;
    protected void InvokeEscape() => EscapePressed?.Invoke();

    private bool _dwmStyled;

    protected BasePanel()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;

        // Fallback: magenta transparency for rounded corners
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                EscapePressed?.Invoke();
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeConstants.WS_EX_TOOLWINDOW | NativeConstants.WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _dwmStyled = TryApplyDwmStyle();
    }

    private bool TryApplyDwmStyle()
    {
        try
        {
            int darkMode = 1;
            NativeMethods.DwmSetWindowAttribute(Handle,
                NativeConstants.DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            int cornerPref = NativeConstants.DWMWCP_ROUND;
            NativeMethods.DwmSetWindowAttribute(Handle,
                NativeConstants.DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

            // DWM handles corners — disable magenta hack
            TransparencyKey = Color.Empty;
            BackColor = BgColor;
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        if (_dwmStyled)
        {
            // Solid dark background — clean surface for ClearType
            g.Clear(BgColor);
        }
        else
        {
            // Fallback: magenta + clipped rounded rect
            g.Clear(Color.Magenta);
            using var bgPath = CreateRoundedRect(ClientRectangle, CornerRadius);
            using var bgBrush = new SolidBrush(BgColor);
            g.FillPath(bgBrush, bgPath);
            g.SetClip(bgPath);
        }

        PaintContent(g);

        if (!_dwmStyled)
            g.ResetClip();
    }

    protected abstract void PaintContent(Graphics g);

    public virtual void OnBeforeShow() { }

    protected static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        path.AddArc(bounds.Right - d - 1, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d - 1, bounds.Bottom - d - 1, d, d, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - d - 1, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
