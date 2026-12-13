# Roundtime

A standup timer for Windows with saved team rosters. By default, each speaker gets **1:30** and the team shares **10:00** for discussion.

[Download for Windows (.zip)](https://github.com/achvanov7/Roundtime/releases/latest/download/Roundtime-Windows.zip)

Extract the ZIP and open `Roundtime.exe` from the extracted folder. Requires .NET Framework 4.8 or later.

Recent builds are also available under **Artifacts** on successful runs. [Windows build workflow](https://github.com/achvanov7/Roundtime/actions/workflows/windows-build.yml)

![Roundtime’s Meeting tab showing the speaker queue, personal timer, and shared discussion timer](assets/screenshots/roundtime-screenshot.jpg)

## Run a standup

1. Add your team and speakers in **Teams**. Use **Personal time** to give someone a different speaking limit.
2. Open **Meeting**, choose a team, and select **Start meeting**.
3. Select **Start discussion** to switch to shared time early. Discussion also starts when the speaker’s time runs out.
4. Select **Next speaker** to advance and **Finish meeting** after the last turn.

**First up** marks the opening speaker and changes to **Now** when the meeting starts. **Up next** follows the current queue. In a narrow window, select **Queue** to show the list and press **Esc** to close it. Drag a grip or use **Up** and **Down** to reorder waiting speakers.

Remove speakers in **Meeting** for the current standup. To bring someone back, choose their name below the queue and select **Restore**. They rejoin at the end with their full personal time. If the meeting already finished, select **Resume** to continue. **Reset** reloads the saved roster from **Teams**.

For longer absences, clear **Active** beside a speaker in **Teams**. Roundtime saves the change immediately and keeps their place in the roster, personal time, and rankings. Check **Active** again when they return. If you already started or edited the meeting queue, the change takes effect after **Reset**.

## Share the timer

In **Meeting**, choose **Focus** or press **F11** to fill the screen. The timer keeps running while the queue and navigation are hidden. The countdown uses a ring when space allows and a line in smaller windows. Press **Esc** or **F11** to return.

![Focus mode showing the speaker, countdown ring, next speaker and shared time](assets/screenshots/roundtime-focus.jpg)

Each theme adds gentle motion in Focus. Turn off Windows animations to keep the artwork still. High contrast hides the decorations.

| Theme | Focus animation | Matching overtime sound |
| --- | --- | --- |
| Classic | A highlight sweeps around the dial | Clock chime |
| Forest | Pine trees sway and birds glide | Birdsong |
| Plum | Petals flutter down past the blossoms | Petal harp |
| Christmas & New Year | Snow falls around the bauble | Jingle Bells |
| Light | Ribbons of color drift along the edges | Sunbeam |
| Midnight | Stars twinkle around the constellations | Starlight |

On a 90-second turn, **Wrap up** appears at 15 seconds and **Ending soon** at 5 seconds. Shorter turns get proportionally shorter warnings. The same cues apply to shared discussion. If you enter discussion early, choose **Back to speaker** to resume their remaining time.

Use **Alt+S** to start, pause or resume, **Alt+D** to start discussion and **Alt+N** to advance or finish.

## Settings and rankings

- **Rules & rankings** lets you change timer lengths, keep the window on top, and filter all-time results by team. **Previous teams** includes saved results for deleted teams. Each row shows the percentage and count of completed turns where personal time expired. Starting discussion early does not count as overtime.
- Hover over a color theme in **Settings** to preview its Focus animation. Click the card to apply the theme to the app, including the Roundtime logo.
- In **Settings**, choose **Match theme** under **Overtime sound** to switch alerts with the color theme, or pick a sound to keep it across themes. New setups use **Match theme**. Existing sound selections stay in place.
- Adjust **Alert volume** and select **Test sound** to preview the speaker alert. When alerts are enabled, a separate tone signals that shared time has run out.

![Roundtime’s Settings tab showing the overtime sound, volume, and color theme controls](assets/screenshots/roundtime-settings.jpg)

Roundtime saves your rosters, rankings, and preferences in `%LOCALAPPDATA%\Roundtime\settings.json`. To carry them over from an older install, copy its `settings.json` there before opening the updated app.
