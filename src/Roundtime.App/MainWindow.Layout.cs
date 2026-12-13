using System.Windows;
using System.Windows.Controls;

namespace Roundtime.App
{
    internal sealed partial class MainWindow
    {
        private bool queueOpen;

        private void WireMeetingLayout()
        {
            var root = Control<Grid>("Workspace");
            root.SizeChanged += delegate { ApplyMeetingLayout(root.ActualWidth, root.ActualHeight); };
            var toggle = Control<Button>("QueueToggle");
            toggle.Click += delegate {
                queueOpen = !queueOpen;
                ApplyMeetingLayout(root.ActualWidth, root.ActualHeight);
                if (queueOpen) list.Focus();
                else toggle.Focus();
            };
        }

        private void ApplyMeetingLayout(double width, double height)
        {
            bool narrow = width < 1008;
            bool small = height < 660;
            bool compact = height < 400;
            Control<TabControl>("WorkspaceTabs").Tag = focusMode ? "Focus" : compact ? "Short" : null;
            Control<Grid>("Brand").Height = compact ? 44 : 60;
            Control<Viewbox>("OrnamentHost").Visibility = compact || width < 728 ? Visibility.Collapsed : Visibility.Visible;
            Control<Grid>("MeetingLayout").Margin = compact ? new Thickness(8, 4, 8, 4) : small ? new Thickness(12, 8, 12, 12) : new Thickness(20, 12, 20, 20);
            var queue = Control<Border>("QueuePanel");
            Control<Grid>("MeetingToolbar").Margin = new Thickness(0, 0, 0, compact ? 4 : 12);
            Control<DockPanel>("QueueHeading").Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            queue.Padding = new Thickness(compact ? 4 : 12);
            queue.Visibility = !focusMode && (!narrow || queueOpen) ? Visibility.Visible : Visibility.Collapsed;
            queue.Width = narrow ? 252 : 280;
            Grid.SetRowSpan(queue, narrow ? 1 : 2);
            Control<Button>("QueueToggle").Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
            UpdateQueueToggle();
            var actions = Control<Grid>("MeetingActions");
            Grid.SetColumn(actions, narrow ? 0 : 1);
            Grid.SetColumnSpan(actions, narrow ? 2 : 1);
            actions.Height = compact ? 40 : small ? 44 : 52;
            actions.Margin = new Thickness(0, compact ? 4 : 12, 0, 0);
            Control<Border>("ReservePanel").Padding = new Thickness(16, compact ? 5 : 12, 16, compact ? 5 : 12);
            Control<TextBlock>("PhaseLabel").FontSize = compact ? 13 : 16;
            Control<TextBlock>("UpNext").Margin = new Thickness(16, 0, 16, compact ? 12 : 24);
            Control<ProgressBar>("PersonalProgress").Margin = new Thickness(20, 0, 20, compact ? 4 : 12);
            Control<StackPanel>("SpeakerHeader").Margin = new Thickness(focusMode ? 144 : 16, small ? 4 : 16, focusMode ? 144 : 16, 0);
            Control<TextBlock>("CurrentName").FontSize = compact ? 18 : small ? 24 : 36;
            Control<TextBlock>("UpNext").FontSize = small ? 14 : 17;
            Control<Grid>("MeetingLayout").MaxWidth = focusMode ? double.PositiveInfinity : 1320;
            if (focusMode) UpdateRing();
        }

        private void UpdateQueueToggle()
        {
            Control<Button>("QueueToggle").Content = (queueOpen ? "Hide queue" : "Queue") + " (" + list.Items.Count + ")";
        }
    }
}
