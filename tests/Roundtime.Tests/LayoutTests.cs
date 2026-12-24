using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Roundtime.App;
using Roundtime.Core;

internal static class LayoutTests
{
    private sealed class QueueRow
    {
        public string Name { get; set; }
        public string Status { get { return "Waiting"; } }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            CheckTimerScale();
            CheckMeetingFits();
            CheckQueueLabels();
            CheckCompactFocus();
            CheckRankingFilter();
            CheckNamesakeLabels();
            Window window;
            using (var input = File.OpenRead(args[0])) window = (Window)XamlReader.Load(input);
            if (window.MinWidth > 640 || window.MinHeight > 480)
                throw new Exception("Window cannot fit a 640x480 logical work area.");
            var root = (FrameworkElement)window.Content;
            var tabs = (TabControl)window.FindName("WorkspaceTabs");
            var meetingTab = (TabItem)window.FindName("MeetingTab");
            var teamsTab = (TabItem)window.FindName("TeamsTab");
            var rulesTab = (TabItem)window.FindName("RulesTab");
            var settingsTab = (TabItem)window.FindName("SettingsTab");
            Arrange(root, 640, 440);
            if (tabs == null || meetingTab == null || teamsTab == null || rulesTab == null || settingsTab == null ||
                tabs.Items.Count != 4 || tabs.SelectedItem != meetingTab)
                throw new Exception("The meeting must open alongside Teams, Rules & rankings, and Settings.");
            var meetingViewport = (ScrollViewer)meetingTab.Content;
            CheckQueueScroll(window, root, meetingViewport, 1132, 740);
            if (meetingViewport.ScrollableHeight > 0)
                throw new Exception("The meeting workspace should fit the standard window.");
            CheckQueueScroll(window, root, meetingViewport, 640, 440);
            Console.WriteLine("PASS Long speaker queues scroll independently of timers and meeting controls");
            CheckReachable(window, root, meetingViewport, "MeetingTeam", "StartButton", "DiscussButton", "NextButton", "ResetButton");
            ((Button)window.FindName("DiscussButton")).Visibility = Visibility.Collapsed;
            ((Button)window.FindName("ReturnButton")).Visibility = Visibility.Visible;
            root.UpdateLayout();
            CheckReachable(window, root, meetingViewport, "ReturnButton");

            tabs.SelectedItem = teamsTab;
            Arrange(root, 640, 440);
            CheckReachable(window, root, (ScrollViewer)teamsTab.Content,
                "TeamNameInput", "AddTeamButton", "RenameTeamButton", "DeleteTeamButton",
                "MemberNameInput", "MemberPersonalTimeInput", "AddMemberButton", "SaveMemberButton", "MoveMemberUpButton", "MoveMemberDownButton", "RemoveMemberButton");
            Console.WriteLine("PASS Team and roster controls are reachable in a small work area");

            tabs.SelectedItem = rulesTab;
            var rulesViewport = (ScrollViewer)rulesTab.Content;
            ((TextBox)window.FindName("PersonalSetting")).Text = "60:00";
            ((TextBox)window.FindName("SharedSetting")).Text = "240:00";
            Arrange(root, 1132, 740);
            foreach (string name in new[] { "PersonalSetting", "SharedSetting" })
            {
                var input = (TextBox)window.FindName(name);
                if (input.ViewportWidth <= 0 || input.ExtentWidth > input.ViewportWidth + 1)
                    throw new Exception(name + " clips the longest supported duration.");
            }
            Console.WriteLine("PASS Duration fields show the longest supported values without horizontal scrolling");
            var table = (ItemsControl)window.FindName("OvertimeTable");
            table.ItemsSource = new[] { new { Name = "Avery", TeamName = "Engineering", OvertimeRate = 0.25m, OvertimeTurns = 1, CompletedTurns = 4 } };
            table.Visibility = Visibility.Visible;
            ((TextBlock)window.FindName("EmptyOvertimeHistory")).Visibility = Visibility.Collapsed;
            Arrange(root, 640, 440);
            CheckReachable(window, root, rulesViewport, "ApplySettingsButton", "TopmostCheck", "OvertimeTable");
            Console.WriteLine("PASS Meeting controls and rankings are reachable in a small work area");
            tabs.SelectedItem = settingsTab;
            Arrange(root, 640, 440);
            CheckReachable(window, root, (ScrollViewer)settingsTab.Content,
                "SoundCheck", "OvertimeSoundPicker", "VolumeSlider", "TestSoundButton", "ThemePicker");
            Console.WriteLine("PASS Sound and theme settings are reachable in a small work area");
            CheckFocusTransitions();
            CheckHolidayFocus();
            CheckFocusArt();
            CheckThemeHover();
            CheckTimerCues();
            CheckTimerColon();
            CheckThemeContrast();
            CheckBrandMark();
            CheckPreferences();
            Console.WriteLine("PASS Themes apply immediately and alert preferences survive relaunch");
            CheckAlertAudio();
            Console.WriteLine("PASS Overtime tones are distinct and volume scales personal and shared alerts");
            CheckTeamQueueIsolation();
            Console.WriteLine("PASS Teams stay separate and Reset restores saved rosters after local queue changes");
            CheckRestoreSpeakers();
            Console.WriteLine("PASS Removed speakers can rejoin the current meeting without resetting the queue");
            CheckRosterAvailability();
            Console.WriteLine("PASS Roster availability persists and only affects new or unedited meetings");
            CheckSavedRosterRules();
            Console.WriteLine("PASS Saved-roster dragging and timer overrides carry through to new meetings");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL Layout: " + ex.Message); return 1; }
    }

    private static void Arrange(FrameworkElement root, double width, double height)
    {
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(0, 0, width, height));
        root.UpdateLayout();
    }

    private static void WithMeeting(string json, Action<MainWindow> check, Func<double> clock = null)
    {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Guid.NewGuid() + ".json");
        File.WriteAllText(path, json);
        try
        {
            var app = new MainWindow(path, clock);
            var window = app.Window;
            try { check(app); }
            finally { window.Close(); }
        }
        finally { File.Delete(path); }
    }

    private static void CheckQueueLabels()
    {
        WithMeeting("{\"Names\":[\"Alex\",\"Sam\",\"Casey\"]}", app => {
            var window = app.Window;
            var queue = (ListBox)window.FindName("SpeakerList");
            Action<string> check = first => {
                var labels = queue.Items.Cast<QueueEntry>().Select(row => row.Status);
                if (!labels.SequenceEqual(new[] { first, "Next", "Waiting" }))
                    throw new Exception("Expected " + first + " at the front of the queue, got " + string.Join(", ", labels));
            };
            check("First up");
            queue.SelectedIndex = 1;
            ClickButton(window, "UpButton");
            AssertQueue(queue, "Sam", "Alex", "Casey");
            check("First up");
            ClickButton(window, "StartButton");
            check("Now");
        });
        Console.WriteLine("PASS First up follows queue edits and becomes Now when the meeting starts");
    }

    private static void CheckTimerScale()
    {
        double time = 0;
        WithMeeting("{\"Names\":[\"Sam\"],\"Settings\":{\"PersonalSeconds\":20,\"SharedSeconds\":20,\"SoundEnabled\":false}}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            ClickButton(window, "StartButton");
            ClickButton(window, "FocusButton");
            foreach (string name in new[] { "PersonalTime", "SharedTime" })
            {
                var digits = (TextBlock)window.FindName(name);
                double start = time;
                double height = 0;
                for (int elapsed = 0; elapsed < 20; elapsed++)
                {
                    time = start + elapsed;
                    app.RefreshMeeting();
                    Arrange(root, 1920, 1080);
                    double current = digits.TransformToAncestor(root).TransformBounds(new Rect(digits.RenderSize)).Height;
                    if (elapsed == 0) height = current;
                    if (Math.Abs(current - height) > .01)
                        throw new Exception(name + " changed size at " + digits.Text);
                }
                if (name == "PersonalTime") ClickButton(window, "DiscussButton");
            }
        }, () => time);
        Console.WriteLine("PASS Focus keeps both countdowns the same size through 17 and 07");
    }

    private static void CheckMeetingFits()
    {
        WithMeeting("{\"Names\":[\"Avery\",\"Avery\",\"Casey\",\"D\",\"E\",\"F\"],\"Settings\":{\"PersonalSeconds\":3600,\"SharedSeconds\":14400}}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            var view = (ScrollViewer)((TabItem)window.FindName("MeetingTab")).Content;
            foreach (var size in new[] { new Size(624,300), new Size(640,440), new Size(800,600), new Size(960,540),
                new Size(1007,659), new Size(1008,660), new Size(1080,660), new Size(1132,740), new Size(1440,900) })
            {
                Arrange(root, size.Width, size.Height);
                var presenter = (ScrollContentPresenter)view.Template.FindName("PART_ScrollContentPresenter", view);
                foreach (string name in new[] { "PersonalTime", "SharedTime", "CurrentName", "StartButton", "DiscussButton", "NextButton", "PhaseLabel" })
                {
                    var item = (FrameworkElement)window.FindName(name);
                    if (item == null || item.ActualWidth == 0 || !new Rect(presenter.RenderSize).Contains(
                        item.TransformToAncestor(presenter).TransformBounds(new Rect(item.RenderSize))))
                        throw new Exception(name + " is not visible without scrolling at " + size);
                }
                var digits = (TextBlock)window.FindName("PersonalTime");
                if (digits.TransformToAncestor(root).TransformBounds(new Rect(digits.RenderSize)).Height < 42)
                    throw new Exception("Countdown collapsed at " + size);
                if (size.Width == 1080)
                {
                    var list = (ListBox)window.FindName("SpeakerList");
                    var fifth = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(4);
                    if (fifth == null || fifth.TranslatePoint(new Point(), list).Y + fifth.ActualHeight > list.ActualHeight)
                        throw new Exception("Five speakers should fit.");
                }
            }
            Arrange(root, 640, 440);
            ClickButton(window, "QueueToggle");
            root.UpdateLayout();
            CheckReachable(window, root, view, "SpeakerList", "RemoveButton");
            ClickButton(window, "QueueToggle");
            var next = (TextBlock)window.FindName("UpNext");
            if (!next.Text.Contains("Avery")) throw new Exception("Namesakes must be separate turns.");
            ClickButton(window, "StartButton");
            ClickButton(window, "NextButton");
            if (!next.Text.Contains("Casey")) throw new Exception("Up next did not advance.");
            ClickButton(window, "DiscussButton");
            ClickButton(window, "StartButton");
            Arrange(root, 640, 440);
            if (!next.Text.Contains("Casey") || view.ScrollableHeight > 0 || view.ScrollableWidth > 0)
                throw new Exception("Paused discussion should retain a visible next speaker.");
        });
        WithMeeting("{}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            Arrange(root, 640, 440);
            ClickButton(window, "QueueToggle");
            CheckQueueScroll(window, root, (ScrollViewer)((TabItem)window.FindName("MeetingTab")).Content, 640, 440);
        });
        Console.WriteLine("PASS Meeting fits without panning and previews the next speaker");
    }

    private static void CheckCompactFocus()
    {
        WithMeeting("{\"Names\":[\"Alex\",\"Sam\"]}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            Arrange(root, 640, 440);
            ClickButton(window, "QueueToggle");
            var queue = (FrameworkElement)window.FindName("QueuePanel");
            var notice = (FrameworkElement)window.FindName("NoticeBorder");
            using (var source = new HwndSource(new HwndSourceParameters("Roundtime focus input") { WindowStyle = 0 }))
            {
                Action<Key> press = key => window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) {
                    RoutedEvent = Keyboard.PreviewKeyDownEvent
                });
                press(Key.F11);
                press(Key.Escape);
                if (window.WindowStyle == WindowStyle.None || queue.Visibility != Visibility.Visible)
                    throw new Exception("Escape should restore the open compact queue when leaving Focus.");
                notice.Visibility = Visibility.Visible;
                press(Key.F11);
                Arrange(root, 1280, 720);
                if (notice.Visibility == Visibility.Visible) throw new Exception("Focus exposed private notices.");
                press(Key.F11);
                Arrange(root, 640, 440);
                if (notice.Visibility != Visibility.Visible || queue.Visibility != Visibility.Visible)
                    throw new Exception("Restore outstanding notices and the compact queue after leaving Focus.");
            }
        });
        Console.WriteLine("PASS F11 and Escape preserve the compact queue and defer private notices");
    }

    private static void CheckNamesakeLabels()
    {
        var config = new SavedConfiguration();
        var team = config.Teams.Single();
        foreach (var id in new[] { team.Id, team.Id, Guid.NewGuid() })
            config.OvertimeHistory.Add(new OvertimeRecord { SpeakerId = Guid.NewGuid(), TeamId = id,
                TeamName = team.Name, Name = "Alex", CompletedTurns = 2, OvertimeTurns = 1 });
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Guid.NewGuid() + ".json");
        try
        {
            if (new SettingsStore(path).Save(config) != null) throw new Exception("Save namesake fixture");
            var window = new MainWindow(path).Window;
            try
            {
                ((TabControl)window.FindName("WorkspaceTabs")).SelectedItem = window.FindName("RulesTab");
                var list = (ListBox)window.FindName("OvertimeTable");
                Arrange((FrameworkElement)window.Content, 1080, 660);
                var labels = Enumerable.Range(0, 3).Select(i => {
                    var item = (FrameworkElement)list.ItemContainerGenerator.ContainerFromIndex(i);
                    var name = FindDescendant<TextBlock>(item, label => label.Text.StartsWith("Alex"));
                    var group = FindDescendant<TextBlock>(item, label => label.Text.StartsWith(team.Name));
                    return name.Text + " " + group.Text;
                }).ToList();
                if (labels.Distinct().Count() != 3) throw new Exception("Current and former namesakes need distinct ranking labels.");
            }
            finally { window.Close(); }
        }
        finally { File.Delete(path); }
    }

    private static void CheckRankingFilter()
    {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Guid.NewGuid() + ".json");
        var settings = new SavedConfiguration();
        var first = settings.Teams.Single();
        first.Members.Add(new RosterMember { Id = Guid.NewGuid(), Name = "Avery" });
        var second = new TeamRoster { Id = Guid.NewGuid(), Name = "Design" };
        settings.Teams.Add(second);
        settings.Teams.Add(new TeamRoster { Id = Guid.NewGuid(), Name = "No turns" });
        settings.OvertimeHistory.Add(new OvertimeRecord { SpeakerId = first.Members[0].Id, TeamId = first.Id, Name = "Avery", CompletedTurns = 2, OvertimeTurns = 1 });
        settings.OvertimeHistory.Add(new OvertimeRecord { SpeakerId = Guid.NewGuid(), TeamId = second.Id, Name = "Avery", CompletedTurns = 20, OvertimeTurns = 10 });
        settings.OvertimeHistory.Add(new OvertimeRecord { SpeakerId = Guid.NewGuid(), TeamId = Guid.NewGuid(), TeamName = "Old team", Name = "Morgan", CompletedTurns = 4, OvertimeTurns = 0 });
        if (new SettingsStore(path).Save(settings) != null) throw new Exception("Could not save ranking fixture");
        try
        {
            var window = new MainWindow(path).Window;
            try
            {
                string original = File.ReadAllText(path);
                ClickButton(window, "StartButton");
                ((TabControl)window.FindName("WorkspaceTabs")).SelectedItem = window.FindName("RulesTab");
                var filter = (ComboBox)window.FindName("RankingFilter");
                var table = (ItemsControl)window.FindName("OvertimeTable");
                if (filter == null || table.Items.Count != 3) throw new Exception("Rankings need an independent team filter.");
                Action<int, string, string> verify = (index, team, counts) => {
                    filter.SelectedIndex = index;
                    Arrange((FrameworkElement)window.Content, 640, 440);
                    if (table.Items.Count != 1) throw new Exception("Filter merged names or selected the wrong team");
                    var item = (FrameworkElement)table.ItemContainerGenerator.ContainerFromIndex(0);
                    if (FindDescendant<TextBlock>(item, label => label.Text == team) == null ||
                        FindDescendant<TextBlock>(item, label => label.Text.Contains(counts)) == null ||
                        FindDescendant<ProgressBar>(item, bar => bar.Value == (index == 4 ? 0 : .5)) == null)
                        throw new Exception("Incorrect rate, team or count for " + team);
                };
                verify(1, first.Name, "1 / 2");
                verify(2, second.Name, "10 / 20");
                verify(4, "Old team", "0 / 4");
                filter.SelectedIndex = 3;
                if (table.Items.Count != 0 || ((TextBlock)window.FindName("EmptyOvertimeHistory")).Visibility != Visibility.Visible)
                    throw new Exception("No-turn team needs its own empty state.");
                filter.SelectedIndex = 0;
                if (table.Items.Count != 3 || File.ReadAllText(path) != original ||
                    ((TeamRoster)((ComboBox)window.FindName("MeetingTeam")).SelectedItem).Id != first.Id)
                    throw new Exception("Filter changed the meeting, history or stored data.");
            }
            finally { window.Close(); }
        }
        finally { File.Delete(path); }
        Console.WriteLine("PASS Ranking filters preserve live teams and show exact namesake and archived counts");
    }

    private static void CheckHolidayFocus()
    {
        double time = 0;
        WithMeeting("{\"Names\":[\"Maya\",\"Sam\"],\"Theme\":3}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            var bauble = (FrameworkElement)window.FindName("HolidayBauble");
            if (bauble == null) throw new Exception("Missing Christmas Focus ornament.");
            Arrange(root, 1280, 720);
            ClickButton(window, "StartButton");
            ClickButton(window, "FocusButton");
            time = 30;
            app.RefreshMeeting();
            Arrange(root, 1280, 720);
            var arc = (System.Windows.Shapes.Path)window.FindName("RingArc");
            if ((bauble.Visibility == Visibility.Visible) == SystemParameters.HighContrast || arc.Data == null)
                throw new Exception("The ornament should preserve progress and respect Windows high contrast.");
            if (!SystemParameters.HighContrast)
            {
                foreach (string timer in new[] { "PersonalTime", "SharedTime" })
                {
                    if (timer == "SharedTime") ClickButton(window, "DiscussButton");
                    Arrange(root, 1920, 1080);
                    var digits = (TextBlock)window.FindName(timer);
                    var center = digits.TranslatePoint(new Point(digits.ActualWidth / 2, digits.ActualHeight / 2), arc);
                    if (Math.Abs(center.X - 200) > 2 || Math.Abs(center.Y - 200) > 2)
                        throw new Exception("Center the active countdown in the bauble, excluding its hanger.");
                }
            }
            Arrange(root, 640, 440);
            if (bauble.Visibility == Visibility.Visible)
                throw new Exception("Keep the compact line free of ornaments.");
            ClickButton(window, "ExitFocusButton");
            ((ListBox)window.FindName("ThemePicker")).SelectedValue = ColorTheme.Classic;
            ClickButton(window, "FocusButton");
            Arrange(root, 1280, 720);
            if (bauble.Visibility == Visibility.Visible || arc.Data == null)
                throw new Exception("Classic should retain the countdown ring without the bauble.");
        }, () => time);
        Console.WriteLine("PASS Christmas Focus decorates both countdowns and preserves the compact and Classic views");
    }

    private static void CheckFocusArt()
    {
        WithMeeting("{\"Names\":[\"Alex\",\"Sam\"]}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            var scenery = (Border)window.FindName("FocusScenery");
            var dial = (Border)window.FindName("ClassicDial");
            var picker = (ListBox)window.FindName("ThemePicker");
            Arrange(root, 1280, 720);
            if (scenery.IsHitTestVisible || scenery.Background != null)
                throw new Exception("Focus scenery must be decorative and absent in Meeting.");
            var flake = (Geometry)window.Resources["Flake"];
            ClickButton(window, "FocusButton");
            foreach (ColorTheme theme in Enum.GetValues(typeof(ColorTheme)))
            {
                picker.SelectedValue = theme;
                Arrange(root, 1280, 720);
                bool classic = theme == ColorTheme.Classic;
                Func<bool, Brush> create = animate => classic ? FocusArt.MakeDial(animate)
                    : FocusArt.Background(theme, new Size(1280, 720), animate, flake);
                if (!create(false).IsFrozen || create(true).CanFreeze)
                    throw new Exception("Expected distinct still and animated artwork for " + theme);
                if ((dial.Background != null) != (classic && !SystemParameters.HighContrast) ||
                    (scenery.Background != null) != (!classic && !SystemParameters.HighContrast))
                    throw new Exception("Incorrect Focus decorations for " + theme);
                if (SystemParameters.HighContrast) continue;
                var target = classic ? dial : scenery;
                var art = (DrawingBrush)target.Background;
                if (art.IsFrozen == SystemParameters.ClientAreaAnimation || art.Drawing.Bounds.IsEmpty)
                    throw new Exception("Focus motion must follow Windows settings for " + theme);
                app.RefreshMeeting();
                if (art != target.Background) throw new Exception("Refreshing the timer restarted Focus scenery.");
            }
            picker.SelectedValue = ColorTheme.Holiday;
            Arrange(root, 640, 440);
            ClickButton(window, "ExitFocusButton");
            if (scenery.Background != null || dial.Background != null)
                throw new Exception("Leaving Focus should release the animated artwork.");
        });
        Console.WriteLine("PASS Focus details follow the theme, motion preferences and exit");
    }

    private static void CheckThemeHover()
    {
        WithMeeting("{\"Names\":[\"Alex\",\"Sam\"],\"Theme\":5}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            var picker = (ListBox)window.FindName("ThemePicker");
            var sound = (ComboBox)window.FindName("OvertimeSoundPicker");
            ((TabItem)window.FindName("SettingsTab")).IsSelected = true;
            Arrange(root, 1080, 660);
            string originalSound = sound.Text;
            var originalPalette = window.Background;
            Action<ListBoxItem, RoutedEvent> hover = (card, action) => {
                card.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = action });
                root.UpdateLayout();
            };
            for (int i = 0; i < picker.Items.Count; i++)
            {
                var card = (ListBoxItem)picker.ItemContainerGenerator.ContainerFromIndex(i);
                var host = (Decorator)card.Template.FindName("PreviewHost", card);
                var size = card.RenderSize;
                if (host.Child != null) throw new Exception("Idle theme cards should not run previews.");
                hover(card, Mouse.MouseEnterEvent);
                if (card.RenderSize != size || host.IsHitTestVisible || (ColorTheme)picker.SelectedValue != ColorTheme.Midnight ||
                    window.Background != originalPalette || sound.Text != originalSound)
                    throw new Exception("Previewing a theme must preserve card layout, selection, palette and audio.");
                if (SystemParameters.HighContrast)
                {
                    if (host.Child != null) throw new Exception("Hide previews in high contrast.");
                }
                else
                {
                    var layer = FindDescendant<Border>(host, border => border.Background is DrawingBrush);
                    if (layer == null || layer.Background.IsFrozen == SystemParameters.ClientAreaAnimation)
                        throw new Exception("Missing Focus preview or incorrect motion for theme " + i);
                    var ornament = FindDescendant<Canvas>(host, canvas => canvas.Height == 468);
                    if ((ornament != null) != (i == (int)ColorTheme.Holiday))
                        throw new Exception("Only the Christmas card should preview a bauble.");
                }
                if (i == picker.Items.Count - 1) ((TabItem)window.FindName("MeetingTab")).IsSelected = true;
                else hover(card, Mouse.MouseLeaveEvent);
                if (host.Child != null) throw new Exception("Leaving a card or Settings should release its preview.");
            }
        });
        Console.WriteLine("PASS Hover previews show Focus art without selecting a theme or changing sound");
    }

    private static void CheckFocusTransitions()
    {
        double time = 0;
        WithMeeting("{\"Names\":[\"Alex\",\"Sam\"],\"Settings\":{\"PersonalSeconds\":1,\"SharedSeconds\":2,\"SoundEnabled\":false}}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            Arrange(root, 1280, 720);
            if (window.FindName("FocusButton") == null) throw new Exception("Meeting needs a Focus action.");
            var meeting = (Meeting)typeof(MainWindow).GetField("meeting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
            int alerts = 0;
            meeting.Alert += kind => alerts++;
            var style = window.WindowStyle;
            var resize = window.ResizeMode;
            var topmost = window.Topmost;
            Action toggle = () => {
                var state = meeting.State;
                var speaker = meeting.ActiveSpeaker;
                double personal = meeting.PersonalRemaining, shared = meeting.SharedRemaining;
                ClickButton(window, "FocusButton");
                Arrange(root, 1280, 720);
                if (window.WindowStyle != WindowStyle.None || ((FrameworkElement)window.FindName("QueuePanel")).Visibility != Visibility.Collapsed ||
                    ((FrameworkElement)window.FindName("ResetButton")).Visibility != Visibility.Collapsed ||
                    (shared >= 0 && ((FrameworkElement)window.FindName("RingHost")).Visibility != Visibility.Visible))
                    throw new Exception("Focus should show the ring and hide queue and reset at " + state + " shared=" + shared + " ring=" + ((FrameworkElement)window.FindName("RingHost")).Visibility);
                if (meeting.Phase == MeetingState.Discussion && shared < 0 && ((System.Windows.Shapes.Path)window.FindName("RingArc")).Data != null)
                    throw new Exception("Overtime ring must be empty.");
                if (((TabItem)window.FindName("TeamsTab")).IsEnabled) throw new Exception("Hidden tabs still accessible.");
                Arrange(root, 640, 440);
                if (((ProgressBar)window.FindName("PersonalProgress")).Visibility != Visibility.Visible)
                    throw new Exception("Short Focus windows must keep a visible progress line.");
                ClickButton(window, "ExitFocusButton");
                Arrange(root, 1280, 720);
                if (window.WindowStyle != style || window.ResizeMode != resize || window.Topmost != topmost ||
                    meeting.State != state || meeting.ActiveSpeaker != speaker || personal != meeting.PersonalRemaining || shared != meeting.SharedRemaining)
                    throw new Exception("Switching view changed the window, active speaker or timer.");
            };
            toggle();
            ClickButton(window, "StartButton");
            toggle();
            ClickButton(window, "DiscussButton");
            ClickButton(window, "StartButton");
            toggle();
            ClickButton(window, "ReturnButton");
            toggle();
            ClickButton(window, "StartButton");
            ClickButton(window, "FocusButton");
            time = 4;
            app.RefreshMeeting();
            ClickButton(window, "ExitFocusButton");
            toggle();
            app.RefreshMeeting();
            if (alerts != 2 || meeting.SharedRemaining != -1) throw new Exception("Focus changed expiry behavior.");
            ClickButton(window, "NextButton");
            ClickButton(window, "NextButton");
            toggle();
        }, () => time);
        Console.WriteLine("PASS Focus preserves the meeting and alerts through pause, expiry and finish");
    }

    private static void CheckTimerCues()
    {
        double time = 0;
        WithMeeting("{\"Names\":[\"Sam\"],\"Settings\":{\"PersonalSeconds\":90,\"SharedSeconds\":18,\"SoundEnabled\":false}}", app => {
            var window = app.Window;
            var phase = (TextBlock)window.FindName("PhaseLabel");
            ClickButton(window, "StartButton");
            if (phase.Text != "Speaking") throw new Exception("Unexpected initial warning");
            Action<double, string> expect = (now, label) => {
                time = now;
                app.RefreshMeeting();
                if (!phase.Text.Contains(label)) throw new Exception("Expected " + label + " at " + now + " but saw " + phase.Text);
            };
            expect(75, "Wrap up");
            expect(85, "Ending soon");
            expect(90, "Discussion");
            expect(104, "Discussion");
            expect(105, "Wrap up");
            expect(107, "Ending soon");
            ClickButton(window, "StartButton");
            if (phase.Text != "Paused · Discussion") throw new Exception("Paused warning");
            ClickButton(window, "StartButton");
            expect(109, "Shared overtime");
            if (((TextBlock)window.FindName("SharedTime")).Text != "−00:01")
                throw new Exception("Signed overtime must remain visible");
        }, () => time);
        Console.WriteLine("PASS Warnings scale with each budget and pause freezes the phase");
    }

    private static void CheckTimerColon()
    {
        double time = 0;
        WithMeeting("{\"Names\":[\"Sam\"],\"Settings\":{\"PersonalSeconds\":150,\"SharedSeconds\":6000,\"SoundEnabled\":false}}", app => {
            var window = app.Window;
            var root = (FrameworkElement)window.Content;
            ClickButton(window, "StartButton");
            Action<double, string> check = (now, name) => {
                time = now;
                app.RefreshMeeting();
                Arrange(root, 1132, 740);
                var digits = (TextBlock)window.FindName(name);
                int width = (int)Math.Ceiling(digits.ActualWidth);
                int height = (int)Math.Ceiling(digits.ActualHeight);
                var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                image.Render(digits);
                var pixels = new int[width * height];
                image.CopyPixels(pixels, width * 4, 0);

                // The colon is the third glyph from the right, even with a sign or three minute digits.
                var colon = Rect.Empty;
                var numbers = Rect.Empty;
                int glyph = 0;
                bool gap = true;
                for (int x = width - 1; x >= 0; x--)
                {
                    var column = Rect.Empty;
                    for (int y = 0; y < height; y++)
                        if (((uint)pixels[y * width + x] >> 24) >= 128) column.Union(new Point(x, y));
                    if (gap && !column.IsEmpty) glyph++;
                    gap = column.IsEmpty;
                    if (glyph == 3) colon.Union(column);
                    else numbers.Union(column);
                }
                double offset = (colon.Top + colon.Bottom - numbers.Top - numbers.Bottom) / 2;
                if (glyph != digits.Text.Length || Math.Abs(offset) > 2)
                    throw new Exception("Off-center colon in " + digits.Text + " at " + colon + " beside " + numbers);
            };
            check(0, "PersonalTime");
            check(13, "PersonalTime");
            check(150, "SharedTime");
            check(151, "SharedTime");
            check(6151, "SharedTime");
        }, () => time);
        Console.WriteLine("PASS Timer colons stay centered through countdown, long durations and overtime");
    }

    private static double Luminance(Color color)
    {
        Func<byte, double> linear = channel => channel <= 10 ? channel / 3294.6 : Math.Pow((channel / 255.0 + 0.055) / 1.055, 2.4);
        return linear(color.R) * .2126 + linear(color.G) * .7152 + linear(color.B) * .0722;
    }

    private static void CheckThemeContrast()
    {
        WithMeeting("{}", app => {
            var window = app.Window;
            var picker = (System.Windows.Controls.Primitives.Selector)window.FindName("ThemePicker");
            Action<string, string> check = (text, background) => {
                double fg = Luminance(((SolidColorBrush)window.FindResource(text)).Color);
                double bg = Luminance(((SolidColorBrush)window.FindResource(background)).Color);
                if ((Math.Max(fg, bg) + .05) / (Math.Min(fg, bg) + .05) < 4.5)
                    throw new Exception(picker.SelectedItem + " insufficient contrast for " + text + " on " + background);
            };
            for (int i = picker.Items.Count - 1; i >= 0; i--)
            {
                picker.SelectedIndex = i;
                check("Muted", "HoverBrush");
                check("Muted", "SelectionBrush");
                check("TextBrush", "SurfaceBrush");
                check("AccentBrush", "ActiveBrush");
                check("OnAccentBrush", "AccentBrush");
                check("TimerTextBrush", "TimerFaceBrush");
                check("WarningBrush", "TimerFaceBrush");
                check("UrgentBrush", "TimerFaceBrush");
            }
        });
        Console.WriteLine("PASS Theme contrast for timers, warnings and controls");
    }

    private static void CheckBrandMark()
    {
        WithMeeting("{\"Theme\":5}", app => {
            var window = app.Window;
            var picker = (ListBox)window.FindName("ThemePicker");
            var image = (DrawingImage)((Image)window.FindName("BrandMark")).Source;
            var parts = ((DrawingGroup)image.Drawing).Children.Cast<GeometryDrawing>().ToArray();
            Action check = () => {
                if (parts[1].Brush != window.FindResource("CanvasBrush") ||
                    parts[2].Pen.Brush != window.FindResource("AccentBrush") ||
                    parts[3].Pen.Brush != window.FindResource("AccentBrush") ||
                    parts[4].Pen.Brush != window.FindResource("TextBrush"))
                    throw new Exception("Header logo does not match " + picker.SelectedValue);
            };
            check();
            foreach (ColorTheme theme in Enum.GetValues(typeof(ColorTheme)))
            {
                picker.SelectedValue = theme;
                check();
            }
        });
        Console.WriteLine("PASS Header logo follows the saved theme and live palette changes");
    }

    private static void CheckPreferences()
    {
        string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preferences-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(settings, "{\"Names\":[\"Avery\"]}");
        try
        {
            var window = new MainWindow(settings).Window;
            Color holiday;
            try
            {
                var sound = (ComboBox)window.FindName("OvertimeSoundPicker");
                var theme = (ListBox)window.FindName("ThemePicker");
                var volume = (Slider)window.FindName("VolumeSlider");
                var enabled = (CheckBox)window.FindName("SoundCheck");
                if (sound.Items.Count != Enum.GetValues(typeof(OvertimeSound)).Length || theme.Items.Count != 6 ||
                    volume.Minimum != 0 || volume.Maximum != 100 || (OvertimeSound)sound.SelectedValue != OvertimeSound.MatchTheme ||
                    theme.SelectedIndex != 0 || volume.Value != 100 || enabled.IsChecked != true)
                    throw new Exception("When no sound has been chosen, follow the theme at full volume.");
                var names = new[] { "Clock chime", "Birdsong", "Petal harp", "Jingle Bells", "Sunbeam", "Starlight" };
                for (int i = 0; i < names.Length; i++)
                {
                    theme.SelectedIndex = i;
                    if ((OvertimeSound)sound.SelectedValue != OvertimeSound.MatchTheme || !sound.Text.EndsWith(names[i]))
                        throw new Exception("The sound picker should display the matching alert for " + theme.SelectedValue);
                }
                theme.SelectedValue = ColorTheme.Classic;
                sound.SelectedValue = OvertimeSound.Classic;

                var classic = ((SolidColorBrush)window.Background).Color;
                theme.SelectedIndex = 1;
                var forest = ((SolidColorBrush)window.Background).Color;
                theme.SelectedIndex = 2;
                var plum = ((SolidColorBrush)window.Background).Color;
                theme.SelectedValue = ColorTheme.Holiday;
                holiday = ((SolidColorBrush)window.Background).Color;
                if (!SystemParameters.HighContrast && new[] { classic, forest, plum, holiday }.Distinct().Count() != 4)
                    throw new Exception("Each theme should update the visible window palette immediately.");
                var ornaments = (Canvas)window.FindName("HolidayOrnaments");
                if ((ornaments.Visibility == Visibility.Visible) == SystemParameters.HighContrast ||
                    (OvertimeSound)sound.SelectedValue != OvertimeSound.Classic)
                    throw new Exception("The holiday theme should show ornaments and preserve the selected sound.");
                sound.SelectedValue = OvertimeSound.JingleBells;
                theme.SelectedIndex = 0;
                if (((SolidColorBrush)window.Background).Color != classic || ornaments.Visibility != Visibility.Collapsed)
                    throw new Exception("Re-selecting Classic should restore the original palette.");
                var colors = new System.Collections.Generic.HashSet<Color>();
                foreach (ColorTheme choice in Enum.GetValues(typeof(ColorTheme)))
                {
                    theme.SelectedValue = choice;
                    colors.Add(((SolidColorBrush)window.Background).Color);
                }
                if (!SystemParameters.HighContrast && colors.Count != 6) throw new Exception("Each preview must select its own palette.");
                theme.SelectedValue = ColorTheme.Holiday;
                enabled.IsChecked = false;
                volume.Value = 35;
            }
            finally { window.Close(); }

            var reopened = new MainWindow(settings).Window;
            try
            {
                if ((OvertimeSound)((ComboBox)reopened.FindName("OvertimeSoundPicker")).SelectedValue != OvertimeSound.JingleBells ||
                    (ColorTheme)((ListBox)reopened.FindName("ThemePicker")).SelectedValue != ColorTheme.Holiday ||
                    ((SolidColorBrush)reopened.Background).Color != holiday ||
                    ((Slider)reopened.FindName("VolumeSlider")).Value != 35 ||
                    ((CheckBox)reopened.FindName("SoundCheck")).IsChecked != false)
                    throw new Exception("Restore the saved sound, theme, volume and sound checkbox on relaunch.");
                AssertQueue((ListBox)reopened.FindName("SpeakerList"), "Avery");
            }
            finally { reopened.Close(); }
        }
        finally { File.Delete(settings); }
    }

    private static void CheckAlertAudio()
    {
        var classic = AlertSamples(AlertKind.PersonalExpired, OvertimeSound.Classic, 100);
        var glass = AlertSamples(AlertKind.PersonalExpired, OvertimeSound.GlassChime, 100);
        var alarm = AlertSamples(AlertKind.PersonalExpired, OvertimeSound.MorningAlarm, 100);
        var bells = AlertSamples(AlertKind.PersonalExpired, OvertimeSound.JingleBells, 100);
        if (bells.SequenceEqual(classic) || bells.SequenceEqual(glass) || bells.SequenceEqual(alarm))
            throw new Exception("Jingle Bells should have its own melody.");
        if (classic.SequenceEqual(glass) || classic.SequenceEqual(alarm) || glass.SequenceEqual(alarm))
            throw new Exception("Each overtime sound should use its own tone.");
        if (alarm.Length <= glass.Length || alarm.Length <= classic.Length)
            throw new Exception("The morning alarm should play a longer pulse sequence than the chimes.");

        var matches = Enum.GetValues(typeof(ColorTheme)).Cast<ColorTheme>().Select(SoundService.ThemeSound).ToArray();
        if (matches.Distinct().Count() != matches.Length || matches.Contains(OvertimeSound.MatchTheme))
            throw new Exception("Each theme should map to its own playable overtime alert.");
        var clips = new System.Collections.Generic.List<short[]>();
        foreach (OvertimeSound sound in Enum.GetValues(typeof(OvertimeSound)))
        {
            if (sound == OvertimeSound.MatchTheme) continue;
            foreach (var kind in new[] { AlertKind.PersonalExpired, AlertKind.SharedExpired })
            {
                var full = AlertSamples(kind, sound, 100);
                var quiet = AlertSamples(kind, sound, 25);
                var silent = AlertSamples(kind, sound, 0);
                if (kind == AlertKind.PersonalExpired)
                {
                    if (clips.Any(clip => clip.SequenceEqual(full))) throw new Exception("Duplicate audio for " + sound);
                    clips.Add(full);
                }
                if (full.All(sample => sample == 0) || quiet.Length != full.Length || silent.Length != full.Length ||
                    full.Zip(quiet, (loud, reduced) => Math.Abs(loud / 4.0 - reduced)).Any(error => error >= 1) ||
                    silent.Any(sample => sample != 0))
                    throw new Exception("Alert volume should scale the audio samples without changing the timing.");
            }
            if (!AlertSamples(AlertKind.SharedExpired, OvertimeSound.Classic, 100)
                .SequenceEqual(AlertSamples(AlertKind.SharedExpired, sound, 100)))
                throw new Exception("Changing the overtime sound should keep the shared time expiry tone distinct.");
        }
    }

    private static short[] AlertSamples(AlertKind kind, OvertimeSound sound, int volume)
    {
        using (var audio = SoundService.CreateAlert(kind, sound, volume))
        using (var reader = new BinaryReader(audio))
        {
            audio.Position = 40;
            int dataLength = reader.ReadInt32();
            if (dataLength != audio.Length - audio.Position || dataLength < 2 || dataLength % 2 != 0)
                throw new Exception("The WAV header must match its 16-bit audio data.");
            var samples = new short[dataLength / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = reader.ReadInt16();
            return samples;
        }
    }

    private static void CheckTeamQueueIsolation()
    {
        string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "teams-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(settings, "{\"Names\":[\"Avery\",\"Morgan\",\"Casey\"]}");
        try
        {
            var window = new MainWindow(settings).Window;
            try
            {
                var tabs = (TabControl)window.FindName("WorkspaceTabs");
                var chooser = (ComboBox)window.FindName("MeetingTeam");
                var teams = (ListBox)window.FindName("TeamsList");
                var roster = (ListBox)window.FindName("RosterList");
                var queue = (ListBox)window.FindName("SpeakerList");
                if (((TeamRoster)chooser.SelectedItem).Name != "Default team")
                    throw new Exception("The existing roster should be selected as the default team.");
                AssertQueue(queue, "Avery", "Morgan", "Casey");

                tabs.SelectedItem = window.FindName("TeamsTab");
                ((TextBox)window.FindName("TeamNameInput")).Text = "Product";
                ClickButton(window, "AddTeamButton");
                ((TextBox)window.FindName("MemberNameInput")).Text = "Robin";
                ClickButton(window, "AddMemberButton");
                tabs.SelectedItem = window.FindName("MeetingTab");
                chooser.SelectedIndex = 1;
                AssertQueue(queue, "Robin");
                chooser.SelectedIndex = 0;
                AssertQueue(queue, "Avery", "Morgan", "Casey");

                ClickButton(window, "StartButton");
                if (chooser.IsEnabled) throw new Exception("The team picker must be locked during a meeting.");
                Arrange((FrameworkElement)window.Content, 1132, 740);
                var moving = (QueueEntry)queue.Items[1];
                var target = (ListBoxItem)queue.ItemContainerGenerator.ContainerFromIndex(2);
                var dragData = new DataObject(typeof(QueueEntry).FullName, moving.Id);
                RaiseDragEvent(target, dragData, DragDrop.PreviewDropEvent);
                AssertQueue(queue, "Avery", "Casey", "Morgan");
                if (!((TextBlock)window.FindName("UpNext")).Text.Contains("Casey")) throw new Exception("Stale next speaker after drag.");
                queue.SelectedIndex = 1;
                ClickButton(window, "RemoveButton");
                AssertQueue(queue, "Avery", "Morgan");

                tabs.SelectedItem = window.FindName("TeamsTab");
                teams.SelectedIndex = 0;
                if (!roster.Items.Cast<RosterMember>().Select(member => member.Name).SequenceEqual(new[] { "Avery", "Morgan", "Casey" }))
                    throw new Exception("Meeting-only edits reached the saved roster.");
                roster.SelectedIndex = 1;
                ((TextBox)window.FindName("MemberNameInput")).Text = "Morgan Park";
                ClickButton(window, "SaveMemberButton");
                ClickButton(window, "RemoveMemberButton");
                ((TextBox)window.FindName("MemberNameInput")).Text = "Drew";
                ClickButton(window, "AddMemberButton");
                AssertQueue(queue, "Avery", "Morgan");

                tabs.SelectedItem = window.FindName("MeetingTab");
                ClickButton(window, "NextButton");
                ClickButton(window, "NextButton");
                string notice;
                var saved = new SettingsStore(settings).Load(out notice);
                if (notice != null || !saved.OvertimeHistory.Any(record => record.Name == "Morgan Park"))
                    throw new Exception("Completing a turn should record the speaker's corrected roster name.");
                ClickButton(window, "ResetButton");
                AssertQueue(queue, "Avery", "Casey", "Drew");
                chooser.SelectedIndex = 1;
            }
            finally { window.Close(); }

            var reopened = new MainWindow(settings).Window;
            try { AssertQueue((ListBox)reopened.FindName("SpeakerList"), "Robin"); }
            finally { reopened.Close(); }
        }
        finally { File.Delete(settings); }
    }

    private static void CheckRestoreSpeakers()
    {
        string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "restore-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(settings, "{\"Names\":[\"Avery\",\"Morgan\",\"Casey\"]}");
        try
        {
            var window = new MainWindow(settings).Window;
            try
            {
                var queue = (ListBox)window.FindName("SpeakerList");
                var removed = (ComboBox)window.FindName("RemovedSpeakers");
                queue.SelectedIndex = 1;
                ClickButton(window, "RemoveButton");
                AssertQueue(queue, "Avery", "Casey");
                if (removed == null || removed.Items.Count != 1 || ((Speaker)removed.SelectedItem).Name != "Morgan")
                    throw new Exception("Offer to restore the removed speaker before starting.");
                ClickButton(window, "StartButton");
                queue.SelectedIndex = 1;
                ClickButton(window, "RemoveButton");
                var root = (FrameworkElement)window.Content;
                Arrange(root, 640, 440);
                ClickButton(window, "QueueToggle");
                root.UpdateLayout();
                CheckReachable(window, root, (ScrollViewer)((TabItem)window.FindName("MeetingTab")).Content,
                    "RemovedSpeakers", "RestoreButton");
                removed.SelectedItem = removed.Items.Cast<Speaker>().Single(s => s.Name == "Morgan");
                ClickButton(window, "RestoreButton");
                AssertQueue(queue, "Avery", "Morgan");
                ClickButton(window, "NextButton");
                ClickButton(window, "NextButton");
                AssertQueue(queue);
                if (((TextBlock)window.FindName("UpNext")).Visibility == Visibility.Visible) throw new Exception("Unexpected next speaker after finish.");
                ClickButton(window, "RestoreButton");
                AssertQueue(queue, "Casey");
                if (removed.Items.Count != 0 || ((Grid)window.FindName("RestorePanel")).Visibility != Visibility.Collapsed ||
                    ((ComboBox)window.FindName("MeetingTeam")).IsEnabled)
                    throw new Exception("Reopening the meeting should lock the team and clear the restore list.");
                ClickButton(window, "NextButton");
                ClickButton(window, "ResetButton");
                AssertQueue(queue, "Avery", "Morgan", "Casey");
            }
            finally { window.Close(); }
        }
        finally { File.Delete(settings); }
    }

    private static void CheckRosterAvailability()
    {
        string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "availability-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(settings, "{\"Names\":[\"Avery\",\"Morgan\"]}");
        try
        {
            var window = new MainWindow(settings).Window;
            try
            {
                var queue = (ListBox)window.FindName("SpeakerList");
                var first = ((QueueEntry)queue.Items[0]).Id;
                var tabs = (TabControl)window.FindName("WorkspaceTabs");
                tabs.SelectedItem = window.FindName("TeamsTab");
                Arrange((FrameworkElement)window.Content, 640, 440);
                ToggleActive(window, 0, true);
                AssertQueue(queue, "Morgan");
                ToggleActive(window, 1, true);
                AssertQueue(queue);
                if (((Button)window.FindName("StartButton")).IsEnabled ||
                    ((ComboBox)window.FindName("RemovedSpeakers")).Items.Count != 0)
                    throw new Exception("Inactive speakers should be excluded from Start and Restore.");
                ToggleActive(window, 0, false);
                AssertQueue(queue, "Avery");
                if (((QueueEntry)queue.Items[0]).Id != first) throw new Exception("Reactivation must preserve identity.");
                ClickButton(window, "StartButton");
                ToggleActive(window, 0, true);
                ToggleActive(window, 1, false);
                AssertQueue(queue, "Avery");
                if (!((TextBlock)window.FindName("MemberSaveStatus")).Text.Contains("Reset"))
                    throw new Exception("Explain when a saved availability change takes effect.");
                ClickButton(window, "NextButton");
                ClickButton(window, "ResetButton");
                AssertQueue(queue, "Morgan");
            }
            finally { window.Close(); }

            var reopened = new MainWindow(settings).Window;
            try
            {
                var queue = (ListBox)reopened.FindName("SpeakerList");
                AssertQueue(queue, "Morgan");
                queue.SelectedIndex = 0;
                ClickButton(reopened, "RemoveButton");
                ((TabControl)reopened.FindName("WorkspaceTabs")).SelectedItem = reopened.FindName("TeamsTab");
                Arrange((FrameworkElement)reopened.Content, 1132, 740);
                ToggleActive(reopened, 0, false);
                AssertQueue(queue);
                ClickButton(reopened, "RestoreButton");
                AssertQueue(queue, "Morgan");
                ClickButton(reopened, "ResetButton");
                AssertQueue(queue, "Avery", "Morgan");
            }
            finally { reopened.Close(); }
        }
        finally { File.Delete(settings); }
    }

    private static void ToggleActive(Window window, int index, bool expected)
    {
        var roster = (ListBox)window.FindName("RosterList");
        roster.ScrollIntoView(roster.Items[index]);
        roster.UpdateLayout();
        var row = (ListBoxItem)roster.ItemContainerGenerator.ContainerFromIndex(index);
        var check = FindDescendant<CheckBox>(row, box => box.Name == "MemberActive");
        if (check == null || check.IsChecked != expected) throw new Exception("Show saved availability on each roster row.");
        check.SetCurrentValue(CheckBox.IsCheckedProperty, !expected);
        check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent, check));
    }

    private static void CheckSavedRosterRules()
    {
        string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "roster-rules-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(settings, "{\"Names\":[\"Avery\",\"Morgan\"]}");
        try
        {
            var window = new MainWindow(settings).Window;
            try
            {
                var root = (FrameworkElement)window.Content;
                var tabs = (TabControl)window.FindName("WorkspaceTabs");
                var roster = (ListBox)window.FindName("RosterList");
                var duration = (TextBox)window.FindName("MemberPersonalTimeInput");
                var saveStatus = (TextBlock)window.FindName("MemberSaveStatus");
                var personalTime = (TextBlock)window.FindName("PersonalTime");
                tabs.SelectedItem = window.FindName("TeamsTab");
                Arrange(root, 1132, 740);
                roster.SelectedIndex = 1;
                duration.Text = "30";
                PressEnter(duration);
                root.UpdateLayout();
                var source = (RosterMember)roster.Items[1];
                var target = (ListBoxItem)roster.ItemContainerGenerator.ContainerFromIndex(0);
                if (source.PersonalSeconds != 30 || target == null)
                    throw new Exception("Pressing Enter in Personal time did not save the selected speaker's override.");
                if (!saveStatus.Text.Contains("0:30"))
                    throw new Exception("Confirm the saved duration after pressing Enter.");
                var sourceRow = (ListBoxItem)roster.ItemContainerGenerator.ContainerFromIndex(1);
                var timeLabel = FindDescendant<TextBlock>(sourceRow, label => label.Name == "PersonalOverride");
                if (timeLabel == null || timeLabel.Visibility != Visibility.Visible || timeLabel.Text != "30 s")
                    throw new Exception("The roster should show which speakers have a custom duration.");

                var data = new DataObject(typeof(RosterMember).FullName, source.Id);
                RaiseDragEvent(target, data, DragDrop.PreviewDragOverEvent);
                if (((TextBlock)window.FindName("QueueDragName")).Text != "Morgan" ||
                    ((Border)window.FindName("QueueDropMarker")).Visibility != Visibility.Visible)
                    throw new Exception("The roster drag must show the dragged name and drop position.");
                RaiseDragEvent(target, data, DragDrop.PreviewDropEvent);
                if (roster.Items[0] != source || ((Border)window.FindName("QueueDragPreview")).Visibility == Visibility.Visible)
                    throw new Exception("Dropping must reorder the saved roster and clear feedback.");

                tabs.SelectedItem = window.FindName("MeetingTab");
                AssertQueue((ListBox)window.FindName("SpeakerList"), "Morgan", "Avery");
                if (personalTime.Text != "00:30") throw new Exception("Preview the reordered speaker's custom time.");
                ClickButton(window, "StartButton");
                tabs.SelectedItem = window.FindName("TeamsTab");
                duration.Text = "0:45";
                if (!string.IsNullOrEmpty(saveStatus.Text)) throw new Exception("An edit must clear the previous save confirmation.");
                ClickButton(window, "SaveMemberButton");
                if (personalTime.Text != "00:30") throw new Exception("Roster edits must leave the live timer intact.");
                if (!saveStatus.Text.Contains("0:45") || !saveStatus.Text.Contains("Reset"))
                    throw new Exception("Confirm that the saved time applies after Reset during a meeting.");
                tabs.SelectedItem = window.FindName("MeetingTab");
                ClickButton(window, "NextButton");
                if (personalTime.Text != "01:30") throw new Exception("Use the meeting default for a speaker with no override.");
                ClickButton(window, "NextButton");
                ClickButton(window, "ResetButton");
                if (personalTime.Text != "00:45") throw new Exception("Reset must reload the saved override.");
            }
            finally { window.Close(); }

            var reopened = new MainWindow(settings).Window;
            try
            {
                AssertQueue((ListBox)reopened.FindName("SpeakerList"), "Morgan", "Avery");
                if (((TextBlock)reopened.FindName("PersonalTime")).Text != "00:45")
                    throw new Exception("The custom duration must persist across app launches.");
                var roster = (ListBox)reopened.FindName("RosterList");
                roster.SelectedIndex = 0;
                ((TextBox)reopened.FindName("MemberPersonalTimeInput")).Clear();
                PressEnter((TextBox)reopened.FindName("MemberPersonalTimeInput"));
                if (((TextBlock)reopened.FindName("PersonalTime")).Text != "01:30")
                    throw new Exception("A blank override must restore the default.");
            }
            finally { reopened.Close(); }
        }
        finally { File.Delete(settings); }
    }

    private static void PressEnter(TextBox input)
    {
        using (var source = new HwndSource(new HwndSourceParameters("Roundtime test input") { WindowStyle = 0 }))
        {
            var enter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            input.RaiseEvent(enter);
        }
    }

    private static void RaiseDragEvent(ListBoxItem target, DataObject data, RoutedEvent routedEvent)
    {
        var dragEvent = (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs), BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { data, DragDropKeyStates.LeftMouseButton, DragDropEffects.Move, target, new Point(30, 20) }, null);
        dragEvent.RoutedEvent = routedEvent;
        target.RaiseEvent(dragEvent);
    }

    private static void ClickButton(Window window, string name)
    {
        var button = (Button)window.FindName(name);
        if (!button.IsEnabled) throw new Exception(name + " is disabled.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
    }

    private static void AssertQueue(ListBox queue, params string[] names)
    {
        if (!queue.Items.Cast<QueueEntry>().Select(entry => entry.Name).SequenceEqual(names))
            throw new Exception("Expected the meeting queue to contain " + string.Join(", ", names) + " in order.");
    }

    private static void CheckQueueScroll(Window window, FrameworkElement root, ScrollViewer viewport, double width, double height)
    {
        var list = (ListBox)window.FindName("SpeakerList");
        var emptyQueue = (FrameworkElement)window.FindName("EmptyQueue");
        emptyQueue.Visibility = Visibility.Collapsed;
        var rows = Enumerable.Range(1, 50).Select(i => new QueueRow { Name = "Speaker " + i }).ToArray();
        list.ItemsSource = rows.Take(1).ToArray();
        Arrange(root, width, height);

        var controls = new[] { "SpeakerList", "PersonalCard", "SharedCard", "StartButton", "RemoveButton" }
            .Select(name => (FrameworkElement)window.FindName(name)).ToArray();
        Func<Rect[]> bounds = () => controls.Select(control =>
            new Rect(control.TranslatePoint(new Point(), root), control.RenderSize)).ToArray();
        var initialBounds = bounds();
        double initialScrollableHeight = viewport.ScrollableHeight;
        double initialOffset = viewport.VerticalOffset;

        list.ItemsSource = rows;
        Arrange(root, width, height);
        if (viewport.ScrollableHeight != initialScrollableHeight || !initialBounds.SequenceEqual(bounds()))
            throw new Exception(string.Format("Adding speakers resized the meeting workspace or moved its controls at {0}x{1}.", width, height));

        var queueViewport = FindDescendant<ScrollViewer>(list, viewer => true);
        if (queueViewport == null || queueViewport.ScrollableHeight <= 0)
            throw new Exception("A long speaker queue must have its own scrollable area.");
        var firstRow = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(rows.First());
        var nameLabel = firstRow == null ? null : FindDescendant<TextBlock>(firstRow, label => label.Name == "QueueSpeakerName");
        if (nameLabel == null)
            throw new Exception("The first speaker's name was not laid out.");
        double queueOffset = queueViewport.VerticalOffset;
        nameLabel.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120) { RoutedEvent = Mouse.MouseWheelEvent });
        root.UpdateLayout();
        if (queueViewport.VerticalOffset <= queueOffset)
            throw new Exception("The mouse wheel must scroll the queue over a speaker name.");

        queueViewport.ScrollToBottom();
        root.UpdateLayout();
        var lastRow = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(rows.Last());
        double lastRowTop = lastRow == null ? -1 : lastRow.TranslatePoint(new Point(), queueViewport).Y;
        if (lastRowTop < 0 || lastRowTop + lastRow.ActualHeight > queueViewport.ActualHeight + 1)
            throw new Exception("The last speaker could not be scrolled into view inside the queue.");
        if (viewport.VerticalOffset != initialOffset || !initialBounds.SequenceEqual(bounds()))
            throw new Exception("Scrolling the speaker queue moved the meeting workspace.");

        list.ItemsSource = null;
        emptyQueue.Visibility = Visibility.Visible;
        root.UpdateLayout();
    }

    private static T FindDescendant<T>(DependencyObject element, Predicate<T> matches) where T : DependencyObject
    {
        var candidate = element as T;
        if (candidate != null && matches(candidate)) return candidate;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            candidate = FindDescendant(VisualTreeHelper.GetChild(element, i), matches);
            if (candidate != null) return candidate;
        }
        return null;
    }

    private static void CheckReachable(Window window, FrameworkElement root, ScrollViewer viewport, params string[] names)
    {
        var presenter = (ScrollContentPresenter)viewport.Template.FindName("PART_ScrollContentPresenter", viewport);
        foreach (string name in names)
        {
            var control = (FrameworkElement)window.FindName(name);
            Point position = control.TransformToAncestor(presenter).Transform(new Point(0, 0));
            viewport.ScrollToHorizontalOffset(viewport.HorizontalOffset + position.X - 12);
            viewport.ScrollToVerticalOffset(viewport.VerticalOffset + position.Y - 12);
            root.UpdateLayout();
            position = control.TransformToAncestor(presenter).Transform(new Point(0, 0));
            if (position.X < -1 || position.Y < -1 || position.X + control.ActualWidth > viewport.ViewportWidth + 1 || position.Y + control.ActualHeight > viewport.ViewportHeight + 1)
                throw new Exception(name + " cannot be fully scrolled into view.");
        }
    }
}
