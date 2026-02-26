using System.Drawing;

namespace Undock.Overlay;

/// <summary>
/// Right sidebar: notifications (placeholder).
/// </summary>
internal sealed class NotificationsPanel : BasePanel
{
    protected override void PaintContent(Graphics g)
    {
        using var headerFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        using var dimBrush = new SolidBrush(TextDim);

        g.DrawString("NOTIFICATIONS", headerFont, dimBrush, Pad, Pad);

        using var msgFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        int cy = (Height / 2) - 8;
        var size = g.MeasureString("No notifications", msgFont);
        float x = (Width - size.Width) / 2;
        g.DrawString("No notifications", msgFont, dimBrush, x, cy);
    }
}
