using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using Undock.SystemInfo;

namespace Undock.Overlay;

/// <summary>
/// Left sidebar: Bluetooth toggle, Network status, USB devices.
/// </summary>
internal sealed class DevicePanel : BasePanel
{
    private static readonly Color CardBg = Color.FromArgb(20, 255, 255, 255);
    private static readonly Color CardHover = Color.FromArgb(40, 255, 255, 255);
    private static readonly Color OnColor = Color.FromArgb(255, 80, 200, 120);
    private static readonly Color OffColor = Color.FromArgb(255, 180, 80, 80);

    private BluetoothStatus _bt;
    private NetworkStatus _net;
    private List<UsbDevice> _usb = new();

    private Rectangle _btRect;
    private Rectangle _netRect;
    private List<Rectangle> _usbItemRects = new();
    private int _hoveredCard = -1;
    private int _hoveredUsbItem = -1;

    public override void OnBeforeShow()
    {
        _bt = BluetoothInfo.Query();
        _net = NetworkInfo.Query();
        _usb = UsbInfo.Query();
        _usbItemRects.Clear();
        _hoveredCard = -1;
        _hoveredUsbItem = -1;
    }

    protected override void PaintContent(Graphics g)
    {
        using var headerFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        using var labelFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var statusFont = new Font("Segoe UI", 8f, FontStyle.Regular);
        using var dimBrush = new SolidBrush(TextDim);
        using var mainBrush = new SolidBrush(TextMain);

        int y = Pad;
        int cardW = Width - Pad * 2;
        int cardH = 44;

        // Bluetooth card
        _btRect = new Rectangle(Pad, y, cardW, cardH);
        PaintCard(g, _btRect, _hoveredCard == 0);
        g.DrawString("Bluetooth", labelFont, mainBrush, Pad + 8, y + 6);
        string btStatus = !_bt.IsAvailable ? "N/A" : _bt.IsOn ? "On" : "Off";
        using var btBrush = new SolidBrush(!_bt.IsAvailable ? TextDim : _bt.IsOn ? OnColor : OffColor);
        g.DrawString(btStatus, statusFont, btBrush, Pad + 8, y + 26);
        y += cardH + 6;

        // Network card
        _netRect = new Rectangle(Pad, y, cardW, cardH);
        PaintCard(g, _netRect, _hoveredCard == 1);
        g.DrawString("Network", labelFont, mainBrush, Pad + 8, y + 6);
        string netStatus = _net.EthernetUp ? "Ethernet" : _net.WifiUp ? "WiFi" : "Off";
        using var netBrush = new SolidBrush((_net.EthernetUp || _net.WifiUp) ? OnColor : OffColor);
        g.DrawString(netStatus, statusFont, netBrush, Pad + 8, y + 26);
        y += cardH + 10;

        // USB header
        using var sepPen = new Pen(SepColor, 1f);
        g.DrawLine(sepPen, Pad, y, Width - Pad, y);
        y += 6;
        g.DrawString($"USB ({_usb.Count})", headerFont, dimBrush, Pad, y);
        y += 16;

        // USB items
        _usbItemRects.Clear();
        int maxVisible = Math.Min(_usb.Count, 8);
        for (int i = 0; i < maxVisible; i++)
        {
            var itemRect = new Rectangle(Pad, y, cardW, 22);
            _usbItemRects.Add(itemRect);

            if (i == _hoveredUsbItem)
            {
                using var hoverBrush = new SolidBrush(CardHover);
                using var hoverPath = CreateRoundedRect(itemRect, 3);
                g.FillPath(hoverBrush, hoverPath);
            }

            string name = _usb[i].Name;
            int maxChars = (cardW - 12) / 6; // rough char width estimate
            if (name.Length > maxChars)
                name = name[..(maxChars - 3)] + "...";
            g.DrawString(name, statusFont, mainBrush, Pad + 4, y + 3);
            y += 22;
        }
    }

    private void PaintCard(Graphics g, Rectangle rect, bool hovered)
    {
        using var brush = new SolidBrush(hovered ? CardHover : CardBg);
        using var path = CreateRoundedRect(rect, 6);
        g.FillPath(brush, path);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int oldCard = _hoveredCard;
        int oldUsb = _hoveredUsbItem;
        _hoveredCard = -1;
        _hoveredUsbItem = -1;

        if (_btRect.Contains(e.Location)) _hoveredCard = 0;
        else if (_netRect.Contains(e.Location)) _hoveredCard = 1;
        else
        {
            for (int i = 0; i < _usbItemRects.Count; i++)
            {
                if (_usbItemRects[i].Contains(e.Location))
                {
                    _hoveredUsbItem = i;
                    break;
                }
            }
        }

        if (oldCard != _hoveredCard || oldUsb != _hoveredUsbItem)
            Invalidate();

        Cursor = (_hoveredCard >= 0 || _hoveredUsbItem >= 0) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        if (_btRect.Contains(e.Location))
        {
            if (_bt.IsAvailable)
            {
                _ = Task.Run(async () =>
                {
                    await BluetoothInfo.ToggleAsync();
                    _bt = BluetoothInfo.Query();
                    if (IsHandleCreated)
                        BeginInvoke(Invalidate);
                });
            }
            else
            {
                OpenSettings("ms-settings:bluetooth");
            }
            return;
        }

        if (_netRect.Contains(e.Location))
        {
            OpenSettings("ms-settings:network-status");
            return;
        }

        for (int i = 0; i < _usbItemRects.Count; i++)
        {
            if (_usbItemRects[i].Contains(e.Location) && i < _usb.Count)
            {
                string instanceId = _usb[i].DeviceInstanceId;
                if (!string.IsNullOrEmpty(instanceId))
                {
                    UsbInfo.Eject(instanceId);
                    _usb = UsbInfo.Query();
                    _usbItemRects.Clear();
                    Invalidate();
                }
                return;
            }
        }
    }

    private static void OpenSettings(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch { }
    }
}
