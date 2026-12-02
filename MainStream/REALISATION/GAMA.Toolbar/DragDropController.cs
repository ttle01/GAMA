using System;
using System.Windows;
using System.Windows.Input;

namespace GAMA.Toolbar
{
    public class DragDropController
    {
        private readonly Window _window;
        public DragDropController(Window window)
        {
            _window = window;
            Subscribe();
        }
        
        private void Subscribe()
        {
            _window.PreviewMouseMove += MainWindow_PreviewMouseMove;
            _window.PreviewMouseLeftButtonUp += MainWindow_PreviewMouseLeftButtonUp;
            _window.PreviewMouseLeftButtonDown += MainWindow_PreviewMouseLeftButtonDown;
            _window.Closed += _window_Closed;
        }

        private void _window_Closed(object sender, EventArgs e)
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            _window.PreviewMouseMove -= MainWindow_PreviewMouseMove;
            _window.PreviewMouseLeftButtonUp -= MainWindow_PreviewMouseLeftButtonUp;
            _window.PreviewMouseLeftButtonDown -= MainWindow_PreviewMouseLeftButtonDown;
            _window.Closed -= _window_Closed;
        }

        private bool _dragArmed;           // True when mouse is down and we're watching for threshold
        private bool _dragStarted;         // True after we've started a drag (to cancel the click)
        private Point _dragStart;          // Start point in window coordinates

        private void MainWindow_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Arm the drag detection on any left press (even on buttons)
            _dragArmed = true;
            _dragStarted = false;
            _dragStart = e.GetPosition(_window);
        }

        private void MainWindow_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragArmed && e.LeftButton == MouseButtonState.Pressed)
            {
                var current = e.GetPosition(_window);

                if (HasMovedBeyondThreshold(_dragStart, current, 5))
                {
                    _dragArmed = false;     // We’re about to start the drag; don’t re-enter
                    _dragStarted = true;    // Remember that this turned into a drag

                    // Important: release mouse capture from child controls (Button, etc.)
                    // so the Window can begin the system drag.
                    try
                    {
                        Mouse.Capture(null);  // or ((IInputElement)this).ReleaseMouseCapture();

                        // Call DragMove exactly once. It will block until mouse up.
                        _window.DragMove();
                    }
                    catch (InvalidOperationException)
                    {
                        // Happens if the left button is no longer down; safe to ignore.
                    }
                }
            }
        }

        private void MainWindow_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // If a drag was started, consume the mouse-up so the Button doesn't fire click
            if (_dragStarted)
            {
                e.Handled = true;
            }

            _dragArmed = false;
            _dragStarted = false;
        }

        private static bool HasMovedBeyondThreshold(Point start, Point current, double threshold)
        {
            // Work in WPF DIPs (device-independent pixels)
            return Math.Abs(current.X - start.X) >= threshold ||
                   Math.Abs(current.Y - start.Y) >= threshold;
        }
    }
}
