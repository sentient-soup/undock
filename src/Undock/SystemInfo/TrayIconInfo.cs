using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Automation;
using Undock.Native;

namespace Undock.SystemInfo;

internal sealed class TrayIconEntry : IDisposable
{
    public string Tooltip { get; init; } = "";
    public Bitmap? IconBitmap { get; init; }
    public System.Windows.Rect ScreenRect { get; init; }
    public bool IsSystemIcon { get; init; }

    public void Dispose()
    {
        IconBitmap?.Dispose();
    }
}

internal static class TrayIconInfo
{
    public static List<TrayIconEntry> Query()
    {
        var entries = new List<TrayIconEntry>();

        try
        {
            var shellTray = NativeMethods.FindWindow("Shell_TrayWnd", null);
            if (shellTray == IntPtr.Zero) return entries;

            // Capture the entire taskbar via PrintWindow (renders at full opacity,
            // ignoring WS_EX_LAYERED — so we get clean icons without wallpaper bleed)
            NativeMethods.GetWindowRect(shellTray, out RECT windowRect);
            int winW = windowRect.Right - windowRect.Left;
            int winH = windowRect.Bottom - windowRect.Top;

            Bitmap? taskbarBitmap = null;
            if (winW > 0 && winH > 0)
            {
                taskbarBitmap = new Bitmap(winW, winH, PixelFormat.Format32bppArgb);
                using var g = Graphics.FromImage(taskbarBitmap);
                IntPtr hdc = g.GetHdc();
                NativeMethods.PrintWindow(shellTray, hdc, NativeConstants.PW_RENDERFULLCONTENT);
                g.ReleaseHdc(hdc);
            }

            var shellElement = AutomationElement.FromHandle(shellTray);

            // Find the XAML input site pane
            var xamlPane = shellElement.FindFirst(TreeScope.Children,
                new PropertyCondition(AutomationElement.ClassNameProperty,
                    "Windows.UI.Input.InputSite.WindowClass"));
            if (xamlPane == null)
            {
                taskbarBitmap?.Dispose();
                return entries;
            }

            var allChildren = xamlPane.FindAll(TreeScope.Children,
                Condition.TrueCondition);

            foreach (AutomationElement child in allChildren)
            {
                try
                {
                    string autoId = child.Current.AutomationId;
                    if (autoId != "NotifyItemIcon" && autoId != "SystemTrayIcon")
                        continue;

                    string name = child.Current.Name ?? "";
                    string className = child.Current.ClassName ?? "";

                    // Skip non-icon system elements
                    if (className == "SystemTray.ShowDesktopButton") continue;
                    if (name == "Show Hidden Icons") continue;
                    if (name.StartsWith("Clock")) continue;

                    bool isSystem = autoId == "SystemTrayIcon";

                    // Get the icon image rect (prefer the Image child for tighter crop)
                    var elementRect = child.Current.BoundingRectangle;
                    System.Windows.Rect iconRect = elementRect;

                    try
                    {
                        var imageChild = child.FindFirst(TreeScope.Children,
                            new PropertyCondition(AutomationElement.ClassNameProperty, "Image"));
                        if (imageChild != null)
                            iconRect = imageChild.Current.BoundingRectangle;
                    }
                    catch { }

                    // Crop from the PrintWindow bitmap
                    Bitmap? iconBitmap = CropIcon(taskbarBitmap, windowRect, iconRect);

                    entries.Add(new TrayIconEntry
                    {
                        Tooltip = CleanTooltip(name),
                        IconBitmap = iconBitmap,
                        ScreenRect = elementRect,
                        IsSystemIcon = isSystem
                    });
                }
                catch { }
            }

            taskbarBitmap?.Dispose();
        }
        catch { }

        return entries;
    }

    private static Bitmap? CropIcon(Bitmap? source, RECT windowRect, System.Windows.Rect iconRect)
    {
        if (source == null || iconRect.IsEmpty || iconRect.Width <= 0 || iconRect.Height <= 0)
            return null;

        try
        {
            // Convert screen coordinates to window-local coordinates
            int x = (int)(iconRect.X - windowRect.Left);
            int y = (int)(iconRect.Y - windowRect.Top);
            int w = (int)Math.Ceiling(iconRect.Width);
            int h = (int)Math.Ceiling(iconRect.Height);

            // Clamp to bitmap bounds
            if (x < 0) { w += x; x = 0; }
            if (y < 0) { h += y; y = 0; }
            if (x + w > source.Width) w = source.Width - x;
            if (y + h > source.Height) h = source.Height - y;
            if (w <= 0 || h <= 0) return null;

            var cropRect = new Rectangle(x, y, w, h);
            return source.Clone(cropRect, source.PixelFormat);
        }
        catch
        {
            return null;
        }
    }

    private static string CleanTooltip(string raw)
    {
        int nl = raw.IndexOf('\n');
        if (nl >= 0) raw = raw[..nl];
        return raw.Trim();
    }

    public static void SendClick(TrayIconEntry entry, bool rightClick, TaskbarHider? hider)
    {
        if (entry.ScreenRect.IsEmpty) return;

        try
        {
            int x = (int)(entry.ScreenRect.X + entry.ScreenRect.Width / 2);
            int y = (int)(entry.ScreenRect.Y + entry.ScreenRect.Height / 2);

            // Temporarily make taskbar accept input
            hider?.SuspendClickThrough();

            NativeMethods.SetCursorPos(x, y);
            Thread.Sleep(30);

            if (rightClick)
            {
                NativeMethods.mouse_event(NativeConstants.MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, IntPtr.Zero);
                NativeMethods.mouse_event(NativeConstants.MOUSEEVENTF_RIGHTUP, 0, 0, 0, IntPtr.Zero);
            }
            else
            {
                NativeMethods.mouse_event(NativeConstants.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, IntPtr.Zero);
                NativeMethods.mouse_event(NativeConstants.MOUSEEVENTF_LEFTUP, 0, 0, 0, IntPtr.Zero);
            }

            // Brief delay so the target app processes the click before we block input again
            Thread.Sleep(50);
            hider?.RestoreClickThrough();
        }
        catch
        {
            // Ensure we always restore click-through even on error
            hider?.RestoreClickThrough();
        }
    }
}
