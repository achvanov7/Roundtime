using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Roundtime.Core;

namespace Roundtime.App
{
    internal sealed partial class MainWindow
    {
        private bool focusMode;
        private bool pendingNotice;
        private WindowStyle previousStyle;
        private ResizeMode previousResize;
        private WindowState previousState;
        private Rect previousBounds;
        private IInputElement previousFocus;
        private double lastFraction = -1;

        private void WireFocusMode()
        {
            Control<Button>("FocusButton").Click += delegate { SetFocusMode(true); };
            Control<Button>("ExitFocusButton").Click += delegate { SetFocusMode(false); };
            Control<Grid>("Stage").SizeChanged += delegate { UpdateRing(); };
            Control<Border>("FocusScenery").SizeChanged += delegate { UpdateFocusScenery(); };
            Window.Closed += delegate {
                Control<Border>("FocusScenery").Background = null;
                Control<Border>("ClassicDial").Background = null;
            };
            Window.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (Keyboard.Modifiers != ModifierKeys.None || !Control<TabItem>("MeetingTab").IsSelected) return;
                if (e.Key != Key.F11 && !(focusMode && e.Key == Key.Escape)) return;
                e.Handled = true;
                if (!e.IsRepeat) SetFocusMode(!focusMode);
            };
        }

        private void SetFocusMode(bool enabled)
        {
            if (enabled == focusMode) return;
            if (enabled) previousFocus = Keyboard.FocusedElement;
            focusMode = enabled;
            var tabs = Control<TabControl>("WorkspaceTabs");
            var exit = Control<Button>("ExitFocusButton");
            var notice = Control<Border>("NoticeBorder");
            if (enabled)
            {
                pendingNotice = notice.Visibility == Visibility.Visible;
                notice.Visibility = Visibility.Collapsed;
            }
            else if (pendingNotice) notice.Visibility = Visibility.Visible;
            foreach (TabItem tab in tabs.Items)
                if (tab != Control<TabItem>("MeetingTab")) tab.IsEnabled = !enabled;
            exit.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            foreach (string name in new[] { "Brand", "MeetingToolbar", "ResetButton" })
                Control<FrameworkElement>(name).Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;

            if (enabled)
            {
                previousStyle = Window.WindowStyle;
                previousResize = Window.ResizeMode;
                previousState = Window.WindowState;
                previousBounds = Window.RestoreBounds;
                Window.WindowState = WindowState.Normal;
                Window.ResizeMode = ResizeMode.NoResize;
                Window.WindowStyle = WindowStyle.None;
                Window.WindowState = WindowState.Maximized;
            }
            else
            {
                Window.WindowState = WindowState.Normal;
                Window.WindowStyle = previousStyle;
                Window.ResizeMode = previousResize;
                if (!previousBounds.IsEmpty && previousBounds.Width > 0 && previousBounds.Height > 0)
                {
                    Window.Left = previousBounds.Left;
                    Window.Top = previousBounds.Top;
                    Window.Width = previousBounds.Width;
                    Window.Height = previousBounds.Height;
                }
                Window.WindowState = previousState;
            }
            var root = Control<Grid>("Workspace");
            ApplyMeetingLayout(root.ActualWidth, root.ActualHeight);
            UpdateFocusScenery();
            UpdateRing();
            if (enabled) exit.Focus();
            else if (previousFocus == null || !previousFocus.Focus()) Control<Button>("FocusButton").Focus();
        }

        private void UpdateFocusScenery()
        {
            var scenery = Control<Border>("FocusScenery");
            bool show = focusMode && !SystemParameters.HighContrast;
            var dial = Control<Border>("ClassicDial");
            bool animate = SystemParameters.ClientAreaAnimation;
            if (!show || configuration.Theme != ColorTheme.Classic) dial.Background = null;
            else if (dial.Background == null || dial.Background.IsFrozen == animate)
                dial.Background = FocusArt.MakeDial(animate);
            scenery.Background = show && scenery.ActualWidth > 0 && scenery.ActualHeight > 0
                ? FocusArt.Background(configuration.Theme, scenery.RenderSize, animate,
                    (Geometry)Window.Resources["Flake"])
                : null;
        }

        private void UpdateRing()
        {
            var host = Control<Viewbox>("RingHost");
            var stage = Control<Grid>("Stage");
            var available = stage.RowDefinitions[1].ActualHeight - host.Margin.Top - host.Margin.Bottom;
            var diameter = Math.Min(stage.ActualWidth, available);
            var active = Control<Viewbox>("PersonalCard");
            var reserve = Control<Viewbox>("SharedCard");
            if (Grid.GetRow(active) != 1)
            {
                var swap = active;
                active = reserve;
                reserve = swap;
            }
            reserve.ClearValue(FrameworkElement.MaxWidthProperty);
            reserve.ClearValue(FrameworkElement.MarginProperty);
            var digits = (TextBlock)active.Child;
            bool ring = focusMode && diameter * .86 >= digits.DesiredSize.Width && diameter >= 380;
            var ornament = Control<Canvas>("HolidayBauble");
            bool holiday = ring && configuration.Theme == ColorTheme.Holiday && !SystemParameters.HighContrast;
            ornament.Visibility = holiday ? Visibility.Visible : Visibility.Collapsed;
            if (holiday)
            {
                // The ribbon adds height above the circle. Center the digits on the globe itself.
                double scale = Math.Min(stage.ActualWidth / ornament.Width, available / ornament.Height);
                diameter = ornament.Width * scale;
                active.Margin = new Thickness(12, (ornament.Height - ornament.Width) * scale, 12, 0);
            }
            else active.ClearValue(FrameworkElement.MarginProperty);
            host.Visibility = ring ? Visibility.Visible : Visibility.Collapsed;
            var progress = Control<ProgressBar>("PersonalProgress");
            progress.Visibility = ring ? Visibility.Hidden : Visibility.Visible;
            active.StretchDirection = ring ? StretchDirection.Both : StretchDirection.DownOnly;
            reserve.StretchDirection = StretchDirection.DownOnly;
            double widthRatio = holiday ? .78 : configuration.Theme == ColorTheme.Classic ? .81 : .86;
            active.MaxWidth = ring ? diameter * widthRatio : double.PositiveInfinity;
            double fraction = ring ? progress.Value : 0;
            if (fraction == lastFraction) return;
            lastFraction = fraction;
            var arc = Control<Path>("RingArc");
            if (fraction <= 0) { arc.Data = null; return; }
            var center = new Point(200, 200);
            const double radius = 192;
            if (fraction >= 1) { arc.Data = new EllipseGeometry(center, radius, radius); return; }
            var angle = fraction * 2 * Math.PI;
            var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(center.X, center.Y - radius), false, false);
                context.ArcTo(end, new Size(radius, radius), 0, fraction > .5, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            arc.Data = geometry;
        }
    }
}
