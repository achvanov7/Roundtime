using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Roundtime.Core;

namespace Roundtime.App
{
    internal sealed partial class MainWindow
    {
        private readonly DispatcherTimer preferencesSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        private ResourceDictionary themePalette;
        private ListBoxItem previewCard;

        private void WirePreferences()
        {
            var sound = Control<ComboBox>("OvertimeSoundPicker");
            var theme = Control<ListBox>("ThemePicker");
            var volume = Control<Slider>("VolumeSlider");
            var enabled = Control<CheckBox>("SoundCheck");
            // Keep the display order independent of the IDs stored in existing settings.
            sound.SelectedValuePath = "Tag";
            var match = new ComboBoxItem { Tag = OvertimeSound.MatchTheme };
            sound.Items.Add(match);
            foreach (var choice in SoundNames)
                sound.Items.Add(new ComboBoxItem { Tag = choice.Key, Content = choice.Value });
            match.Content = ThemeSoundLabel();
            var cards = new Style(typeof(ListBoxItem), theme.ItemContainerStyle);
            cards.Setters.Add(new EventSetter(Mouse.MouseEnterEvent, new MouseEventHandler(OnCardHover)));
            cards.Setters.Add(new EventSetter(Mouse.MouseLeaveEvent, new MouseEventHandler(OnCardHover)));
            theme.ItemContainerStyle = cards;
            Control<TabControl>("WorkspaceTabs").SelectionChanged += delegate {
                if (previewCard != null && !Control<TabItem>("SettingsTab").IsSelected) ShowFocusPreview(null);
            };
            theme.ItemsSource = new[] {
                ThemePreview(ColorTheme.Classic, "Classic"), ThemePreview(ColorTheme.Forest, "Forest"),
                ThemePreview(ColorTheme.Plum, "Plum"), ThemePreview(ColorTheme.Holiday, "Christmas & New Year"),
                ThemePreview(ColorTheme.Light, "Light"), ThemePreview(ColorTheme.Midnight, "Midnight")
            };
            sound.SelectedValue = configuration.OvertimeSound;
            theme.SelectedValue = configuration.Theme;
            volume.Value = configuration.AlertVolume;
            enabled.IsChecked = configuration.Settings.SoundEnabled;
            ApplyTheme();
            SystemParameters.StaticPropertyChanged += OnDisplaySettingsChanged;
            Window.Closed += delegate {
                SystemParameters.StaticPropertyChanged -= OnDisplaySettingsChanged;
                ShowFocusPreview(null);
            };

            sound.SelectionChanged += delegate {
                if (sound.SelectedIndex < 0) return;
                configuration.OvertimeSound = (OvertimeSound)((ComboBoxItem)sound.SelectedItem).Tag;
                SchedulePreferenceSave();
            };
            theme.SelectionChanged += delegate {
                if (theme.SelectedIndex < 0) return;
                configuration.Theme = ((ThemeOption)theme.SelectedItem).Theme;
                match.Content = ThemeSoundLabel();
                ApplyTheme();
                SchedulePreferenceSave();
            };
            enabled.Checked += delegate { SetSoundEnabled(true); };
            enabled.Unchecked += delegate { SetSoundEnabled(false); };
            Control<Button>("TestSoundButton").Click += delegate { PlayAlert(AlertKind.PersonalExpired); };

            volume.ValueChanged += delegate {
                configuration.AlertVolume = (int)volume.Value;
                if (configuration.AlertVolume == 0) sounds.Stop();
                SchedulePreferenceSave();
            };
            preferencesSave.Tick += delegate { Save(false); };
        }

        private static readonly Dictionary<OvertimeSound, string> SoundNames =
            new Dictionary<OvertimeSound, string> {
                { OvertimeSound.ClockChime, "Clock chime" }, { OvertimeSound.Birdsong, "Birdsong" },
                { OvertimeSound.PetalHarp, "Petal harp" }, { OvertimeSound.JingleBells, "Jingle Bells" },
                { OvertimeSound.Sunbeam, "Sunbeam" }, { OvertimeSound.Starlight, "Starlight" },
                { OvertimeSound.Classic, "Classic" }, { OvertimeSound.GlassChime, "Glass chime" },
                { OvertimeSound.MorningAlarm, "Morning alarm" }
            };

        private string ThemeSoundLabel()
        {
            return "Match theme  ·  " + SoundNames[SoundService.ThemeSound(configuration.Theme)];
        }

        private void OnCardHover(object sender, MouseEventArgs e)
        {
            if (e.RoutedEvent == Mouse.MouseEnterEvent) ShowFocusPreview((ListBoxItem)sender);
            else if (sender == previewCard) ShowFocusPreview(null);
        }

        private void ShowFocusPreview(ListBoxItem card)
        {
            // Only the hovered card owns animation clocks. Its palette is independent of the live meeting.
            if (previewCard != null)
            {
                var previous = (Decorator)previewCard.Template.FindName("PreviewHost", previewCard);
                if (previous != null) previous.Child = null;
            }
            previewCard = card;
            if (card == null || SystemParameters.HighContrast) return;

            var host = (Decorator)card.Template.FindName("PreviewHost", card);
            if (host == null || host.ActualHeight <= 0 || host.ActualWidth <= 0) return;
            var option = (ThemeOption)card.Content;
            bool animate = SystemParameters.ClientAreaAnimation;
            var preview = (FrameworkElement)((DataTemplate)Window.Resources["FocusThumbnail"]).LoadContent();
            preview.Resources["TimerFaceBrush"] = option.Face;
            preview.DataContext = new {
                Palette = option,
                Scenery = FocusArt.Background(option.Theme, host.RenderSize, animate, (Geometry)Window.Resources["Flake"], thumbnail: true),
                Dial = option.Theme == ColorTheme.Classic ? FocusArt.MakeDial(animate, thumbnail: true) : null,
                Bauble = option.Theme == ColorTheme.Holiday ? Window.Resources["BaubleArt"] : null
            };
            host.Child = preview;
        }

        private sealed class ThemeOption
        {
            public ColorTheme Theme { get; set; }
            public string Name { get; set; }
            public object Canvas { get; set; }
            public object Surface { get; set; }
            public object Accent { get; set; }
            public object Face { get; set; }
            public object Progress { get; set; }
            public object Track { get; set; }
            public object Digits { get; set; }
        }

        private ThemeOption ThemePreview(ColorTheme theme, string name)
        {
            var palette = theme == ColorTheme.Classic ? Window.Resources.MergedDictionaries[0]
                : (ResourceDictionary)Window.Resources[theme + "Palette"];
            return new ThemeOption {
                Theme = theme, Name = name, Canvas = palette["CanvasBrush"], Surface = palette["SurfaceBrush"],
                Accent = palette["AccentBrush"], Face = palette["TimerFaceBrush"], Progress = palette["TimerProgressBrush"],
                Track = palette["TimerTrackBrush"], Digits = palette["TimerTextBrush"] ?? Window.Resources.MergedDictionaries[0]["TimerTextBrush"]
            };
        }

        private void SchedulePreferenceSave()
        {
            canPersist = true;
            preferencesSave.Stop();
            preferencesSave.Start();
        }

        private void OnDisplaySettingsChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "HighContrast") ApplyTheme();
            if (e.PropertyName == "ClientAreaAnimation" && focusMode) UpdateFocusScenery();
            if (previewCard != null && (e.PropertyName == "HighContrast" || e.PropertyName == "ClientAreaAnimation"))
                ShowFocusPreview(previewCard);
        }

        private static ResourceDictionary ContrastPalette()
        {
            var palette = new ResourceDictionary();
            foreach (var key in new[] { "PanelBrush", "CanvasBrush", "SurfaceBrush", "ButtonBrush", "HoverBrush",
                "AlternateBrush", "ActiveBrush", "SelectionBrush", "TimerFaceBrush", "NoticeBrush", "OnAccentBrush" })
                palette[key] = SystemColors.WindowBrush;
            foreach (var key in new[] { "Muted", "TextBrush", "TimerTextBrush", "DangerBrush", "NoticeTextBrush",
                "WarningBrush", "UrgentBrush", "AccentBrush", "TimerProgressBrush", "ButtonBorderBrush", "DividerBrush", "InputBorderBrush" })
                palette[key] = SystemColors.WindowTextBrush;
            palette["InputSelectionBrush"] = SystemColors.HighlightBrush;
            palette["TimerTrackBrush"] = SystemColors.WindowBrush;
            return palette;
        }

        private void ApplyTheme()
        {
            var resources = Window.Resources;
            var nextPalette = SystemParameters.HighContrast ? ContrastPalette() : configuration.Theme == ColorTheme.Classic ? null
                : (ResourceDictionary)resources[configuration.Theme + "Palette"];
            if (themePalette != null) resources.MergedDictionaries.Remove(themePalette);
            themePalette = nextPalette;
            if (themePalette != null) resources.MergedDictionaries.Add(themePalette);
            Control<TextBlock>("ThemePreviewHint").Visibility = SystemParameters.HighContrast
                ? Visibility.Collapsed : Visibility.Visible;
            Control<Canvas>("HolidayOrnaments").Visibility = !SystemParameters.HighContrast && configuration.Theme == ColorTheme.Holiday
                ? Visibility.Visible : Visibility.Collapsed;
            if (focusMode)
            {
                UpdateFocusScenery();
                UpdateRing();
            }
        }

        private void SetSoundEnabled(bool enabled)
        {
            configuration.Settings.SoundEnabled = enabled;
            if (!enabled) sounds.Stop();
            SchedulePreferenceSave();
        }

        private void PlayAlert(AlertKind kind)
        {
            var sound = configuration.OvertimeSound == OvertimeSound.MatchTheme
                ? SoundService.ThemeSound(configuration.Theme) : configuration.OvertimeSound;
            if (!sounds.Play(kind, sound, configuration.AlertVolume))
                ShowNotice("The alert sound could not be played. Check your Windows audio output.");
        }
    }
}
