using System.Drawing;

namespace Undock.Overlay;

/// <summary>
/// Bottom bar: system tray (placeholder).
/// </summary>
internal sealed class TrayPanel : BasePanel
{
    protected override void PaintContent(Graphics g)
    {
        using var font = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        using var dimBrush = new SolidBrush(TextDim);

        int cy = (Height - 12) / 2;
        g.DrawString("SYSTEM TRAY", font, dimBrush, Pad, cy);

        var headerSize = g.MeasureString("SYSTEM TRAY", font);
        g.DrawString("Coming soon", font, dimBrush, Pad + headerSize.Width + 12, cy);
    }
}
