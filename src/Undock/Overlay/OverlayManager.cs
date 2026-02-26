using System.Drawing;
using Undock.Native;
using Undock.SystemInfo;

namespace Undock.Overlay;

/// <summary>
/// Coordinates showing, hiding, positioning, and dismissal of all 5 overlay panels.
/// Pre-creates HWNDs and uses DeferWindowPos for atomic appearance.
/// </summary>
internal sealed class OverlayManager : IDisposable
{
    private const int Gap = 14;

    private readonly TopBarPanel _topBar = new();
    private readonly DevicePanel _device = new();
    private readonly SearchPanel _search = new();
    private readonly NotificationsPanel _notifications = new();
    private readonly TrayPanel _tray;

    private readonly BasePanel[] _panels;
    private bool _visible;

    public OverlayManager(TaskbarHider? taskbarHider = null)
    {
        _tray = new TrayPanel(taskbarHider);
        _panels = new BasePanel[] { _topBar, _device, _search, _notifications, _tray };

        foreach (var panel in _panels)
        {
            panel.EscapePressed += HideAll;
            _ = panel.Handle; // force HWND creation upfront
        }

        // Pre-warm app cache in background so first show is instant
        AppLauncher.PreLoad();
    }

    public void Toggle()
    {
        if (_visible)
            HideAll();
        else
            ShowAll();
    }

    public void ShowAll()
    {
        ComputeLayout();

        // Refresh data before showing (cheap now — app list is cached)
        foreach (var panel in _panels)
        {
            panel.OnBeforeShow();
            panel.Invalidate();
        }

        // Show all 5 panels in one atomic screen update
        IntPtr hdwp = NativeMethods.BeginDeferWindowPos(_panels.Length);
        if (hdwp != IntPtr.Zero)
        {
            foreach (var panel in _panels)
            {
                hdwp = NativeMethods.DeferWindowPos(hdwp, panel.Handle, IntPtr.Zero,
                    panel.Location.X, panel.Location.Y, panel.Size.Width, panel.Size.Height,
                    NativeConstants.SWP_SHOWWINDOW | NativeConstants.SWP_NOZORDER);

                if (hdwp == IntPtr.Zero) break;
            }

            if (hdwp != IntPtr.Zero)
                NativeMethods.EndDeferWindowPos(hdwp);
        }

        // Ensure WinForms state is synced
        foreach (var panel in _panels)
            panel.Visible = true;

        _search.Activate();
        _visible = true;
    }

    public void HideAll()
    {
        foreach (var panel in _panels)
            panel.Hide();

        _visible = false;
    }

    private void ComputeLayout()
    {
        var screen = Screen.PrimaryScreen!.WorkingArea;

        int totalW = (int)(screen.Width * 0.34);
        int totalH = (int)(screen.Height * 0.46);

        totalW = Math.Clamp(totalW, 560, 720);
        totalH = Math.Clamp(totalH, 400, 560);

        int startX = screen.X + (screen.Width - totalW) / 2;
        int startY = screen.Y + (screen.Height - totalH) / 2;

        int topBarH = 40;
        int bottomBarH = 32;
        int middleH = totalH - topBarH - bottomBarH - (Gap * 2);

        int sideW = (int)(totalW * 0.20);
        int centerW = totalW - sideW * 2 - (Gap * 2);

        _topBar.Location = new Point(startX, startY);
        _topBar.Size = new Size(totalW, topBarH);

        int middleY = startY + topBarH + Gap;

        _device.Location = new Point(startX, middleY);
        _device.Size = new Size(sideW, middleH);

        _search.Location = new Point(startX + sideW + Gap, middleY);
        _search.Size = new Size(centerW, middleH);

        _notifications.Location = new Point(startX + sideW + Gap + centerW + Gap, middleY);
        _notifications.Size = new Size(sideW, middleH);

        _tray.Location = new Point(startX, middleY + middleH + Gap);
        _tray.Size = new Size(totalW, bottomBarH);
    }

    public void Dispose()
    {
        foreach (var panel in _panels)
        {
            panel.Close();
            panel.Dispose();
        }
    }
}
