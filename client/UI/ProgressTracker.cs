using System;
using UnityEngine;
using UnityEngine.UI;

namespace APMenu
{
    public partial class Menu
    {
        private GameObject login, dashboard;

        private Text progressGoal;
        private Text totals;
        private Text target;
        private Text cityName;
        private Text cityState;
        private Text rewards;
        private Text weekly;
        private Text nextScore;
        private Text position;

        private RectTransform progressBar;

        private string rendered;
        private string[][] rows;
        private int index;

        private Text TrackerLabel(
            Transform parent,
            int size,
            float y,
            float width = 410)
        {
            var label = Label(
                parent, "", size, 0, y, width, 30, ink
            );

            label.alignment = TextAnchor.MiddleCenter;

            return label;
        }

        private void BuildProgress(Transform card)
        {
            var view = Box(card, "Progress", 0, 0, 440, 400);
            dashboard = view.gameObject;

            // Goal progress
            progressGoal = TrackerLabel(view, 23, 165);

            var track = Box(view, "Goal progress", 0, 139, 410, 8);
            Fill(track, new Color(.83f, .86f, .83f));

            progressBar = Box(track, "Completed", 0, 0, 0, 8);

            progressBar.anchorMin =
                progressBar.anchorMax = new Vector2(0, .5f);

            progressBar.pivot = new Vector2(0, .5f);

            Fill(progressBar, new Color(.12f, .57f, .4f));

            // Overall statistics
            totals = TrackerLabel(view, 17, 111);
            target = TrackerLabel(view, 16, 84);

            // City information
            var tile = Box(view, "City details", 0, -23, 420, 152);
            Fill(tile, new Color(.85f, .94f, .88f));

            cityName = TrackerLabel(tile, 22, 53);
            cityState = TrackerLabel(tile, 15, 25);
            rewards = TrackerLabel(tile, 17, -2);
            weekly = TrackerLabel(tile, 17, -29);
            nextScore = TrackerLabel(tile, 16, -55);

            // City navigation
            ButtonAt(
                view,
                "Previous",
                -139,
                -143,
                142,
                ink,
                Color.white,
                () => MoveCity(-1)
            );

            position = TrackerLabel(view, 18, -143, 120);

            ButtonAt(
                view,
                "Next",
                139,
                -143,
                142,
                ink,
                Color.white,
                () => MoveCity(1)
            );

            dashboard.SetActive(false);
        }

        private bool RefreshProgress(string snapshot)
        {
            // Avoid rebuilding unchanged information every frame.
            if (snapshot == rendered)
                return dashboard.activeSelf;

            // Restore login screen when disconnected.
            if (string.IsNullOrEmpty(snapshot))
            {
                rendered = null;
                rows = null;
                index = 0;

                dashboard.SetActive(false);
                login.SetActive(true);

                return false;
            }

            var parts = snapshot.Split('|');
            var header = parts[0].Split(',');

            if (header.Length != 7 || parts.Length < 2)
                return dashboard.activeSelf;

            var values = new int[7];

            for (int i = 0; i < values.Length; i++)
            {
                if (!int.TryParse(header[i], out values[i])
                    || values[i] < 0)
                {
                    return dashboard.activeSelf;
                }
            }

            if (values[3] == 0 || values[0] != parts.Length - 1)
                return dashboard.activeSelf;

            // Preserve the selected city during inventory updates.
            var previous = rows == null ? null : rows[index][0];

            var next = new string[parts.Length - 1][];
            int selected = 0;

            for (int i = 0; i < next.Length; i++)
            {
                next[i] = parts[i + 1].Split(',');

                if (next[i].Length != 5)
                    return dashboard.activeSelf;

                if (next[i][0] == previous)
                    selected = i;
            }

            rendered = snapshot;
            rows = next;
            index = selected;

            // Overall progress
            progressGoal.text = values[2] >= values[3]
                ? "Goal complete!"
                : $"Goal progress   {values[2]} / {values[3]} cities";

            progressBar.sizeDelta = new Vector2(
                410f * Math.Min(values[2], values[3]) / values[3],
                8
            );

            totals.text =
                $"Cities open   {values[0]}/{values[1]}" +
                $"     |     Checks   {values[4]}/{values[5]}";

            target.text =
                $"Target   {values[6]:N0} trips per city";

            MoveCity(0);

            login.SetActive(false);
            dashboard.SetActive(true);

            return true;
        }

        private void MoveCity(int delta)
        {
            if (rows == null)
                return;

            index = (index + delta + rows.Length) % rows.Length;

            var row = rows[index];

            cityName.text = row[0];
            cityState.text = row[1];

            rewards.text =
                "Weekly upgrades unlocked   " + row[2];

            weekly.text =
                "Weekly checks   " + row[3];

            nextScore.text = row[4];

            position.text = $"{index + 1} / {rows.Length}";
        }
    }
}