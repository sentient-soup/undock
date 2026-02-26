using System.Runtime.InteropServices;
using Undock.Native;
using Undock.Overlay;

namespace Undock
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

            EnableEcoQoS();

            using var hostForm = new HostForm();
            Application.Run(hostForm);
        }

        private static void EnableEcoQoS()
        {
            try
            {
                var state = new PROCESS_POWER_THROTTLING_STATE
                {
                    Version = NativeConstants.PROCESS_POWER_THROTTLING_CURRENT_VERSION,
                    ControlMask = NativeConstants.PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
                    StateMask = NativeConstants.PROCESS_POWER_THROTTLING_EXECUTION_SPEED
                };
                NativeMethods.SetProcessInformation(
                    NativeMethods.GetCurrentProcess(),
                    NativeConstants.ProcessPowerThrottling,
                    ref state,
                    (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
            }
            catch
            {
                // EcoQoS not available on this OS version — continue without it
            }
        }
    }

    /// <summary>
    /// Hidden form that owns the Win32 message loop.
    /// Dispatches WM_HOTKEY and shell hook messages to the appropriate managers.
    /// </summary>
    internal sealed class HostForm : Form
    {
        private TaskbarHider? _taskbarHider;
        private HotkeyManager? _hotkeyManager;
        private ShellHookManager? _shellHookManager;
        private OverlayManager? _overlayManager;

        public HostForm()
        {
            // Invisible host — exists only for its HWND and message loop
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
            FormBorderStyle = FormBorderStyle.None;
            Opacity = 0;
            Size = new Size(0, 0);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            // Crash recovery — restore taskbar even if we blow up
            Application.ThreadException += (_, _) => EmergencyRestore();
            AppDomain.CurrentDomain.UnhandledException += (_, _) => EmergencyRestore();

            _taskbarHider = new TaskbarHider();
            _taskbarHider.Hide();

            _hotkeyManager = new HotkeyManager(Handle);
            _hotkeyManager.HotkeyPressed += OnHotkeyPressed;

            _shellHookManager = new ShellHookManager(Handle, _taskbarHider);

            _overlayManager = new OverlayManager(_taskbarHider);
        }

        private void OnHotkeyPressed()
        {
            _overlayManager?.Toggle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeConstants.WM_HOTKEY)
            {
                _hotkeyManager?.HandleWmHotkey(m.WParam.ToInt32());
                return;
            }

            if (_shellHookManager != null &&
                m.Msg == (int)_shellHookManager.ShellHookMessageId)
            {
                _shellHookManager.HandleShellHook(m.WParam, m.LParam);
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _overlayManager?.Dispose();
            _shellHookManager?.Dispose();
            _hotkeyManager?.Dispose();
            _taskbarHider?.Restore();
            base.OnFormClosing(e);
        }

        private void EmergencyRestore()
        {
            try { _taskbarHider?.Restore(); } catch { /* best effort */ }
        }
    }
}
