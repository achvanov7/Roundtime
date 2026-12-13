using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Roundtime.Core;

namespace Roundtime.App
{
    internal sealed partial class MainWindow
    {
        private sealed class RankingTeam
        {
            public Guid? Id { get; set; }
            public string Name { get; set; }
        }

        private void WireRankings()
        {
            var filter = Control<ComboBox>("RankingFilter");
            filter.SelectionChanged += delegate { if (filter.SelectedItem != null) ShowRankings(); };
            var table = Control<ListBox>("OvertimeTable");
            table.SizeChanged += delegate { table.Tag = table.ActualWidth < 620 ? "Stacked" : "Wide"; };
            RenderOvertimeHistory();
        }

        private void RenderOvertimeHistory()
        {
            var filter = Control<ComboBox>("RankingFilter");
            var selected = filter.SelectedItem as RankingTeam;
            var options = configuration.Teams.Select(team => new RankingTeam { Id = team.Id, Name = team.Name }).ToList();
            options.Insert(0, new RankingTeam { Name = "All teams" });
            // Saved team IDs are always nonempty. Keep former teams separate even if a name is reused.
            options.Add(new RankingTeam { Id = Guid.Empty, Name = "Previous teams" });
            filter.ItemsSource = options;
            filter.SelectedItem = selected == null ? options[0] : options.FirstOrDefault(team => team.Id == selected.Id) ?? options[0];
        }

        private void ShowRankings()
        {
            var filter = (RankingTeam)Control<ComboBox>("RankingFilter").SelectedItem;
            var names = configuration.Teams.ToDictionary(team => team.Id, team => team.Name);
            Func<OvertimeRecord, string> teamLabel = record => {
                string name;
                if (names.TryGetValue(record.TeamId.GetValueOrDefault(), out name)) return name;
                if (record.TeamName == null) return "Previous team";
                return names.Values.Contains(record.TeamName, StringComparer.OrdinalIgnoreCase)
                    ? record.TeamName + " (previous)" : record.TeamName;
            };
            // Number collisions in saved order before filtering or sorting so the labels stay stable.
            var labels = configuration.OvertimeHistory.GroupBy(record => new { Team = teamLabel(record), record.Name })
                .SelectMany(group => group.Select((record, index) => new {
                    record.SpeakerId, Label = group.Count() == 1 ? record.Name : record.Name + " (" + (index + 1) + ")"
                })).ToDictionary(row => row.SpeakerId, row => row.Label);
            var rows = configuration.OvertimeHistory
                .Where(record => !filter.Id.HasValue || (filter.Id == Guid.Empty
                    ? !names.ContainsKey(record.TeamId.GetValueOrDefault()) : record.TeamId == filter.Id))
                .OrderByDescending(record => record.OvertimeRate)
                .ThenBy(record => record.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(record => new {
                    Name = labels[record.SpeakerId], record.OvertimeRate,
                    Counts = record.OvertimeTurns + " / " + record.CompletedTurns,
                    TeamName = teamLabel(record)
                }).ToList();
            var table = Control<ListBox>("OvertimeTable");
            table.ItemsSource = rows;
            table.Visibility = rows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            var empty = Control<TextBlock>("EmptyOvertimeHistory");
            empty.Text = filter.Id.HasValue ? "No completed turns for this selection." : "Rankings appear after the first completed turn.";
            empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
