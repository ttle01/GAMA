using GAMA.Tracing.Controllers;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace GAMA.Toolbar
{
    public partial class FlyoutWindow : UserControl
    {
        private AppEntry _entry;
        private Point _anchorScreen;
        private FlyoutWindowViewModel _viewModel;

        public bool IsPopupOpen => FlyoutPopup.IsOpen;

        public FlyoutWindow()
        {
            InitializeComponent();
        }

        public void Show(AppEntry entry, Point anchorScreen)
        {
            Tracer.TraceInfoStart($"{nameof(entry)}:{entry?.Id}");

            _entry = entry;
            _anchorScreen = anchorScreen;
            _viewModel = new FlyoutWindowViewModel(_entry, Dispatcher);

            var dashboards = _viewModel.FilterDashboardsFor(entry) ?? new FlyoutMenuToken[0];

            Header.Background = (Brush)new BrushConverter().ConvertFromString(_entry.Hex);
            HeaderText.Text = $"{_entry.Id} Dashboards";

            Rows.Children.Clear();
            foreach (var dashboard in dashboards)
                Rows.Children.Add(CreateRow(dashboard, (Color)ColorConverter.ConvertFromString(_entry.Hex)));

            double itemsHeight = dashboards.Length > 0 ? dashboards.Length * (44 + 8) - 8 : 0;
            FlyoutRoot.Height = 44 + 10 + itemsHeight + 10;

            AttachToToolbar();
            FlyoutPopup.IsOpen = true;
            Dispatcher.BeginInvoke(new Action(() => { if (FlyoutPopup.IsOpen) FlyoutRoot.Focus(); }), DispatcherPriority.ContextIdle);

            Tracer.TraceInfoEnd();
        }

        public void Close()
        {
            Tracer.TraceInfo($"Fermeture du popup");
            FlyoutPopup.IsOpen = false;
        }

        public void AttachToToolbar()
        {
            try
            {
                Tracer.TraceInfoStart();
                double gap = 4;

                var pt = new POINT { x = (int)Math.Round(_anchorScreen.X), y = (int)Math.Round(_anchorScreen.Y) };
                IntPtr hMon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                var mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(hMon, ref mi))
                {
                    var wa = SystemParameters.WorkArea;
                    PlaceWithin(new RECT { left = (int)wa.Left, top = (int)wa.Top, right = (int)wa.Right, bottom = (int)wa.Bottom }, gap);
                    return;
                }
                PlaceWithin(mi.rcWork, gap);
            }
            finally
            {
                Tracer.TraceInfoEnd();
            }
        }

        private void PlaceWithin(RECT work, double gap)
        {
            Tracer.TraceInfoStart($"{nameof(work)}:{work.left},{work.top},{work.right},{work.bottom}");

            double popupWidth = FlyoutRoot.Width;
            double popupHeight = FlyoutRoot.Height;

            double leftRight = _anchorScreen.X + gap;
            bool fitsRight = (leftRight + popupWidth) <= work.right - 1;
            double left = fitsRight ? leftRight : (_anchorScreen.X - gap - popupWidth);

            if (left < work.left) left = work.left + gap;
            if (left + popupWidth > work.right) left = work.right - popupWidth - gap;

            double top = _anchorScreen.Y - 4;
            if (top + popupHeight > work.bottom) top = work.bottom - popupHeight - gap;
            if (top < work.top) top = work.top + gap;

            FlyoutPopup.HorizontalOffset = left;
            FlyoutPopup.VerticalOffset = top;

            Tracer.TraceInfoEnd();
        }

        private FrameworkElement CreateRow(FlyoutMenuToken menuToken, Color accent)
        {
            Tracer.TraceInfoStart($"{nameof(menuToken)}:{menuToken?.Key}");
            var row = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderBrush = (Brush)new BrushConverter().ConvertFrom("#DDE1E8"),
                BorderThickness = new Thickness(1),
                Background = (Brush)new BrushConverter().ConvertFrom("#F6F8FC"),
                Margin = new Thickness(0, 0, 0, 8),
                Height = 44
            };

            row.Child = GetGrid(menuToken, accent);

            row.IsEnabled = menuToken.IsActive;
            ToolTipService.SetShowOnDisabled(row, true);
            row.ToolTip = menuToken.ToolTip;

            var key = menuToken.Key;
            row.MouseLeftButtonUp += (s, e) =>
            {
                if (key == "Exit")
                {
                    if (_viewModel.ExitAppCommand.CanExecute())
                        _viewModel.ExitAppCommand.Execute();
                }
                else if (key == "Start")
                {
                    if (_viewModel.StartAppCommand.CanExecute())
                        _viewModel.StartAppCommand.Execute();
                }
                else
                {
                    if (_viewModel.OpenFormCommand.CanExecute())
                    {
                        var formMenuToken = menuToken as FormFlyoutMenuToken;
                        _viewModel.OpenFormCommand.Execute(formMenuToken?.FormToken);
                    }
                }
                Close();
            };

            Tracer.TraceInfoEnd();
            return row;
        }

        private Grid GetGrid(FlyoutMenuToken menuToken, Color accent)
        {
            var grid = new Grid() { Cursor = Cursors.Hand };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var band = new Border { Background = new SolidColorBrush(accent) };
            Grid.SetColumn(band, 0); grid.Children.Add(band);

            var textControl = GetTextControl(menuToken);
            Grid.SetColumn(textControl, 2);
            grid.Children.Add(textControl);

            return grid;
        }

        private TextBlock GetTextControl(FlyoutMenuToken menuToken)
        {
            var textControl = new TextBlock { Text = menuToken.DisplayText, VerticalAlignment = VerticalAlignment.Center, FontSize = 13, Margin = new Thickness(4, 0, 10, 0) };
            if (menuToken.IsActive)
            {
                textControl.Foreground = (Brush)new BrushConverter().ConvertFrom("#1C2128");
            }
            else
            {
                textControl.Foreground = new SolidColorBrush(Colors.LightGray);
                textControl.FontStyle = FontStyles.Italic;
            }
            return textControl;
        }

        #region Win32 monitors API
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int left, top, right, bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        #endregion

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
        private void Window_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); }
    }
}
