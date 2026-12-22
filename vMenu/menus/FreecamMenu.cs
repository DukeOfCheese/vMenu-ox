using System;
using System.Collections.Generic;
using System.Linq;

using MenuAPI;

using static vMenuClient.CommonFunctions;

namespace vMenuClient.menus
{
    /// <summary>
    /// Recording Options > Freecam.
    /// </summary>
    public class FreecamMenu
    {
        private static readonly float[] Speeds = { 0.5f, 1f, 2f, 5f, 10f, 20f, 40f };
        private static readonly float[] Fovs = Enumerable.Range(1, 24).Select(i => i * 5f).ToArray();
        private static readonly float[] Rolls = Enumerable.Range(-18, 37).Select(i => i * 5f).ToArray();
        private static readonly float[] Distances = { 0.5f, 1f, 2f, 3f, 5f, 8f, 12f, 20f, 35f, 60f, 100f };
        private static readonly float[] Percentages = Enumerable.Range(1, 10).Select(i => i / 10f).ToArray();
        private static readonly float[] Durations = { 1f, 2f, 3f, 4f, 5f, 7f, 10f, 15f, 20f, 30f };

        // Name in the menu, timecycle modifier.
        private static readonly string[,] Filters =
        {
            { "None", null },
            { "Black & White", "blackNwhite" },
            { "Black & White Camera", "CAMERA_BW" },
            { "Cinema", "cinema" },
            { "Cinematic Crane", "crane_cam_cinematic" },
            { "Film 1", "NG_filmic01" },
            { "Film 2", "NG_filmic05" },
            { "Film 3", "NG_filmic10" },
            { "Film 4", "NG_filmic15" },
            { "Film 5", "NG_filmic20" },
            { "Film 6", "NG_filmic25" },
            { "Phone 1", "phone_cam1" },
            { "Phone 2", "phone_cam5" },
            { "Phone 3", "phone_cam9" },
            { "Security Camera", "scanline_cam" },
        };

        private Menu menu;

        private void CreateMenu()
        {
            menu = new Menu("Freecam", "Freecam");

            var enabled = new MenuCheckboxItem("Freecam", "Fly the camera around while your character stays in place. You can also set a key for this in the pause menu under Settings > Key Bindings > FiveM.", Freecam.IsActive);
            var speed = List("Speed", "How fast the camera moves. Hold sprint to go faster and duck to go slower.", Speeds, Freecam.Speed, v => $"{v:0.#} m/s");
            var fov = List("Field Of View", "Lower zooms in, higher shows more.", Fovs, Freecam.Fov, v => $"{v:0}°");
            var roll = List("Roll", "Tilt the camera sideways.", Rolls, Freecam.Roll, v => $"{v:0}°");
            var hideHud = new MenuCheckboxItem("Hide HUD", "Hide the HUD, minimap and vMenu's names above players while the freecam is on. Close this menu for a clean shot.", Freecam.HideHud);
            var depthOfField = new MenuCheckboxItem("Depth Of Field", "Blur everything that is closer or further away than the focus distance.", Freecam.DepthOfField);
            var focus = List("Focus Distance", "How far from the camera things are sharp.", Distances, Freecam.FocusDistance, v => $"{v:0.#} m");
            var blur = List("Blur Strength", "How strong the depth of field blur is.", Percentages, Freecam.BlurStrength, v => $"{v * 100f:0}%");
            var filterNames = Enumerable.Range(0, Filters.GetLength(0)).Select(i => Filters[i, 0]).ToList();
            var filter = new MenuListItem("Filter", filterNames, 0, "Change the colors of the picture. Only you see this.");
            var filterStrength = List("Filter Strength", "How strong the filter is.", Percentages, 1f, v => $"{v * 100f:0}%");

            var addPoint = new MenuItem("Add Camera Point", "Save the current camera position, angle and field of view as the next point of the camera path.");
            var removePoint = new MenuItem("Remove Last Point", "Remove the point you added last.");
            var clearPoints = new MenuItem("Clear Camera Path", "Remove every camera point.");
            var duration = List("Time Between Points", "How long the camera takes from each point to the next.", Durations, Freecam.SecondsPerSection, v => $"{v:0} s");
            var loop = new MenuCheckboxItem("Loop Camera Path", "Go back to the first point and keep playing until you stop it.", Freecam.Loop);
            var play = new MenuItem("Play Camera Path", "Fly smoothly through all camera points. Select this again to stop.");

            foreach (var item in new MenuItem[] { enabled, speed, fov, roll, hideHud, depthOfField, focus, blur, filter, filterStrength, addPoint, removePoint, clearPoints, duration, loop, play })
            {
                menu.AddMenuItem(item);
            }

            void Refresh()
            {
                enabled.Checked = Freecam.IsActive;
                addPoint.Label = $"{Freecam.Points.Count}/{Freecam.MaxPoints}";
            }
            Refresh();
            menu.OnMenuOpen += (_) => Refresh();

            menu.OnCheckboxChange += (sender, item, index, isChecked) =>
            {
                if (item == enabled)
                {
                    if (isChecked)
                    {
                        Freecam.Start();
                    }
                    else
                    {
                        Freecam.Stop();
                    }
                    Refresh();
                }
                else if (item == hideHud)
                {
                    Freecam.HideHud = isChecked;
                }
                else if (item == depthOfField)
                {
                    Freecam.DepthOfField = isChecked;
                }
                else if (item == loop)
                {
                    Freecam.Loop = isChecked;
                }
            };

            menu.OnListIndexChange += (sender, item, oldIndex, newIndex, itemIndex) =>
            {
                if (item == speed)
                {
                    Freecam.Speed = Speeds[newIndex];
                }
                else if (item == fov)
                {
                    Freecam.Fov = Fovs[newIndex];
                }
                else if (item == roll)
                {
                    Freecam.Roll = Rolls[newIndex];
                }
                else if (item == focus)
                {
                    Freecam.FocusDistance = Distances[newIndex];
                }
                else if (item == blur)
                {
                    Freecam.BlurStrength = Percentages[newIndex];
                }
                else if (item == filter || item == filterStrength)
                {
                    Freecam.SetFilter(Filters[filter.ListIndex, 1], Percentages[filterStrength.ListIndex]);
                }
                else if (item == duration)
                {
                    Freecam.SecondsPerSection = Durations[newIndex];
                }
            };

            menu.OnItemSelect += async (sender, item, index) =>
            {
                if (item == addPoint)
                {
                    if (!Freecam.IsActive)
                    {
                        Notify.Error("Turn the freecam on first.");
                    }
                    else if (Freecam.Points.Count >= Freecam.MaxPoints)
                    {
                        Notify.Error($"A camera path can have at most {Freecam.MaxPoints} points.");
                    }
                    else
                    {
                        Freecam.AddPoint();
                    }
                }
                else if (item == removePoint)
                {
                    Freecam.RemoveLastPoint();
                }
                else if (item == clearPoints)
                {
                    if (Freecam.Points.Count > 0 && await GetUserConfirmation("Clear Camera Path", $"Remove all {Freecam.Points.Count} camera points?"))
                    {
                        Freecam.ClearPoints();
                    }
                }
                else if (item == play)
                {
                    if (Freecam.IsPlaying)
                    {
                        Freecam.StopPlaying();
                    }
                    else
                    {
                        var error = Freecam.Play();
                        if (error != "")
                        {
                            Notify.Error(error);
                        }
                    }
                }
                Refresh();
            };
        }

        private static MenuListItem List(string text, string description, float[] values, float current, Func<float, string> format)
        {
            return new MenuListItem(text, values.Select(format).ToList(), Math.Max(0, Array.IndexOf(values, current)), description);
        }

        public Menu GetMenu()
        {
            if (menu == null)
            {
                CreateMenu();
            }
            return menu;
        }
    }
}
