using GAMA.Tracing.Controllers;
using System;
using System.Configuration;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace GAMA.Toolbar
{
    public partial class MainWindow : Window
    {
        private const double BAR_WIDTH = 96;

        private MainWindowViewModel _viewModel;
        private readonly DragDropController _dragDropController;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool SetForeground(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        // Constants
        private const uint MOD_CONTROL = 2;  // Ctrl key
        private const uint VK_T = 0x54;      // T key; M key 0x4D
        private const int HOTKEY_ID = 9000;
        private const int SW_RESTORE = 9;   // Restore window

        private IntPtr _windowHandle;
        private HwndSource _hwndSource;

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Get window handle
            _windowHandle = new WindowInteropHelper(this).Handle;

            // Hook into window messages
            _hwndSource = HwndSource.FromHwnd(_windowHandle);

            _hwndSource.AddHook(HwndHook);

            // Register Ctrl+T hotkey
            if (!RegisterHotKey(_windowHandle, HOTKEY_ID, MOD_CONTROL, VK_T))
            {
                MessageBox.Show("Failed to register hotkey Ctrl+T");
            }
        }
        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            System.Diagnostics.Debug.WriteLine($"HwndHook called - msg: {msg}");
            // WM_HOTKEY = 0x0312
            if (msg == 0x0312)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID)
                {
                    ActivateWindow();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        // new activate windows
        private const int SWP_NOSIZE = 0x0001;
        private const int SWP_NOMOVE = 0x0002;
        private const int SWP_NOACTIVATE = 0x0010;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            int uFlags);

        public void ActivateWindow()
        {
            if (this.WindowState == WindowState.Minimized)
            {
                this.WindowState = WindowState.Normal;
            }

            var hwnd = new WindowInteropHelper(this).Handle;

            // Optional: return to non-topmost if you just want a "bring to front" effect
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

            // Make topmost without activating
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Unregister the hotkey
            UnregisterHotKey(_windowHandle, HOTKEY_ID);

            // Remove the message hook
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(HwndHook);
            }
        }
        public MainWindow()
        {
            Tracer.TraceInfoStart();

            InitializeComponent();
            this.Loaded += MainWindow_Loaded;
            this.Closing += MainWindow_Closing;
            _viewModel = new();
            DataContext = _viewModel;

            Width = BAR_WIDTH;
            var top = 0;
            int.TryParse(ConfigurationManager.AppSettings["Top"], out top);
            Top = top;

            var left = 0;
            int.TryParse(ConfigurationManager.AppSettings["Left"], out left);
            Left = left;

            _dragDropController = new DragDropController(this);

            this.Deactivated += (s, e) => FlyoutPanel.Close();
            _viewModel.PropertyChanged += (s, e) =>
            {
                //Le Resize via le Grip Handle change le SizeToContent à Manual.
                //Pour que le changement d'orientation refonctionne, il faut le réinitialisé à WidthAndHeight.
                if (e.PropertyName == nameof(MainWindowViewModel.Orientation))
                    SizeToContent = SizeToContent.WidthAndHeight;
            };

            Tracer.TraceInfoEnd();
        }

        public FrameworkElement _previousButton;

        public bool TopMost { get; private set; }

        private void Chip_Click(object sender, RoutedEventArgs e)
        {
            Tracer.TraceInfoStart();
            if ((sender as FrameworkElement)?.Tag is AppEntry entry && sender is FrameworkElement fe)
            {
                if (_previousButton == sender && FlyoutPanel.IsPopupOpen)
                {
                    FlyoutPanel.Close();
                }
                else
                {
                    ShowFlyoutFor(entry, fe);
                }
                Tracer.TraceInfo($"Changer {nameof(_previousButton)} pour le courant.");
                _previousButton = sender as FrameworkElement;
            }
            Tracer.TraceInfoEnd();
        }

        private void ShowFlyoutFor(AppEntry entry, FrameworkElement fe)
        {
            Tracer.TraceInfoStart($"{nameof(entry)}:{entry?.Id}");
            if (PresentationSource.FromVisual(fe) == null)
            {
                Tracer.TraceWarning("Cannot show flyout: the visual is not connected to a presentation source.");
                return;
            }
            var p = fe.PointToScreen(new Point(fe.ActualWidth, 0));
            FlyoutPanel.Show(entry, new Point(p.X, p.Y));
            Tracer.TraceInfoEnd();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Tracer.TraceInfoStart();
            Close();
            Tracer.TraceInfoEnd();
        }
    }
}
