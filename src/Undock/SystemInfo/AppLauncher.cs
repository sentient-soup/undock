using System.Drawing;
using System.Runtime.InteropServices;
using Undock.Native;

namespace Undock.SystemInfo;

internal sealed class AppEntry
{
    public string Name { get; init; } = "";
    public string AppUserModelId { get; init; } = "";
    public string Path { get; init; } = "";
    public string Type { get; init; } = "";
    public Bitmap? Icon { get; set; }
}

internal static class AppLauncher
{
    // IApplicationActivationManager COM interface
    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IApplicationActivationManager
    {
        int ActivateApplication(
            [MarshalAs(UnmanagedType.LPWStr)] string appUserModelId,
            [MarshalAs(UnmanagedType.LPWStr)] string? arguments,
            uint options,
            out uint processId);
    }

    // ApplicationActivationManager CLSID
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    private class ApplicationActivationManager { }

    private static List<AppEntry>? _cache;
    private static readonly object _cacheLock = new();

    /// <summary>
    /// Pre-warm the cache on a background thread so first show is instant.
    /// </summary>
    public static void PreLoad()
    {
        Task.Run(() => QueryAll());
    }

    public static List<AppEntry> QueryAll()
    {
        lock (_cacheLock)
        {
            if (_cache != null)
                return _cache;
        }

        var apps = new List<AppEntry>();

        try
        {
            // Use Shell.Application COM to enumerate shell:AppsFolder
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType == null) return apps;

            dynamic? shell = Activator.CreateInstance(shellType);
            if (shell == null) return apps;

            // shell:AppsFolder contains all installed apps
            dynamic folder = shell.NameSpace("shell:AppsFolder");
            dynamic items = folder.Items();

            foreach (dynamic item in items)
            {
                try
                {
                    string name = item.Name ?? "";
                    string path = item.Path ?? "";

                    if (string.IsNullOrWhiteSpace(name))
                        continue;

                    string type = "";
                    try { type = folder.GetDetailsOf(item, 2) ?? ""; } catch { }

                    apps.Add(new AppEntry
                    {
                        Name = name,
                        AppUserModelId = path, // For AppsFolder items, Path is the AUMID
                        Path = path,
                        Type = type
                    });
                }
                catch
                {
                    // Skip inaccessible items
                }
            }

            Marshal.ReleaseComObject(items);
            Marshal.ReleaseComObject(folder);
            Marshal.ReleaseComObject(shell);
        }
        catch
        {
            // Best effort
        }

        apps.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        // Extract icons in batch
        ExtractIcons(apps);

        lock (_cacheLock)
        {
            _cache = apps;
        }
        return apps;
    }

    private static void ExtractIcons(List<AppEntry> apps)
    {
        var iidImageFactory = typeof(IShellItemImageFactory).GUID;
        var size = new SIZE { cx = 32, cy = 32 };

        foreach (var app in apps)
        {
            try
            {
                NativeMethods.SHCreateItemFromParsingName(
                    $"shell:AppsFolder\\{app.AppUserModelId}",
                    IntPtr.Zero, ref iidImageFactory, out object item);

                var factory = (IShellItemImageFactory)item;
                factory.GetImage(size, 0, out IntPtr hbm);

                app.Icon = Bitmap.FromHbitmap(hbm);
                NativeMethods.DeleteObject(hbm);

                Marshal.ReleaseComObject(item);
            }
            catch
            {
                // Icon extraction can fail for many reasons; leave null
            }
        }
    }

    /// <summary>Invalidate cache so next QueryAll re-enumerates.</summary>
    public static void InvalidateCache()
    {
        lock (_cacheLock)
        {
            if (_cache != null)
            {
                foreach (var app in _cache)
                {
                    app.Icon?.Dispose();
                    app.Icon = null;
                }
            }
            _cache = null;
        }
    }

    public static void Launch(AppEntry app)
    {
        try
        {
            // Try IApplicationActivationManager first (works for Store/UWP apps)
            var mgr = (IApplicationActivationManager)new ApplicationActivationManager();
            mgr.ActivateApplication(app.AppUserModelId, null, 0, out _);
        }
        catch
        {
            // Fallback: ShellExecute
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = $"shell:AppsFolder\\{app.AppUserModelId}",
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }
    }
}
