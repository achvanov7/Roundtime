using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Roundtime.Core;

namespace Roundtime.App
{
    internal sealed partial class MainWindow
    {
        private readonly DispatcherTimer preferencesSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        private ResourceDictionary themePalette;

        private void WirePreferences()
        {
            var sound = Control<ComboBox>("OvertimeSoundPicker");
            var theme = Control<ListBox>("ThemePicker");
            var volume = Control<Slider>("VolumeSlider");
            var enabled = Control<CheckBox>("SoundCheck");
            sound.ItemsSource = new[] { "Classic", "Glass chime", "Morning alarm", "Jingle Bells" };
            theme.ItemsSource = new[] {
                ThemePreview(ColorTheme.Classic, "Classic"), ThemePreview(ColorTheme.Forest, "Forest"),
                ThemePreview(ColorTheme.Plum, "Plum"), ThemePreview(ColorTheme.Holiday, "Christmas & New Year"),
                ThemePreview(ColorTheme.Light, "Light"), ThemePreview(ColorTheme.Midnight, "Midnight")
            };
            sound.SelectedIndex = (int)configuration.OvertimeSound;
            theme.SelectedValue = configuration.Theme;
            volume.Value = configuration.AlertVolume;
            enabled.IsChecked = configuration.Settings.SoundEnabled;
            ApplyTheme();
            SystemParameters.StaticPropertyChanged += OnDisplaySettingsChanged;
            Window.Closed += delegate { SystemParameters.StaticPropertyChanged -= OnDisplaySettingsChanged; };

            sound.SelectionChanged += delegate {
                if (sound.SelectedIndex < 0) return;
                configuration.OvertimeSound = (OvertimeSound)sound.SelectedIndex;
                SchedulePreferenceSave();
            };
            theme.SelectionChanged += delegate {
                if (theme.SelectedIndex < 0) return;
                configuration.Theme = ((ThemeOption)theme.SelectedItem).Theme;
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

        private sealed class ThemeOption
        {
            public ColorTheme Theme { get; set; }
            public string Name { get; set; }
            public object Canvas { get; set; }
            public object Surface { get; set; }
            public object Accent { get; set; }
            public object Face { get; set; }
            public object Progress { get; set; }
        }

        private ThemeOption ThemePreview(ColorTheme theme, string name)
        {
            var palette = theme == ColorTheme.Classic ? Window.Resources.MergedDictionaries[0]
                : (ResourceDictionary)Window.Resources[theme + "Palette"];
            return new ThemeOption {
                Theme = theme, Name = name, Canvas = palette["CanvasBrush"], Surface = palette["SurfaceBrush"],
                Accent = palette["AccentBrush"], Face = palette["TimerFaceBrush"], Progress = palette["TimerProgressBrush"]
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
            if (!sounds.Play(kind, configuration.OvertimeSound, configuration.AlertVolume))
                ShowNotice("The alert sound could not be played. Check your Windows audio output.");
        }
    }
}
