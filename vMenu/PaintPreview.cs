using CitizenFX.Core;

using MenuAPI;

using vMenuClient.menus;

using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;

namespace vMenuClient
{
    /// <summary>
    /// Makes the paint menus work like the mod shop: scrolling only previews a paint, Enter keeps it, and leaving
    /// the menu without pressing Enter puts the old paint back.
    /// </summary>
    internal static class PaintPreview
    {
        private sealed class Paint
        {
            private readonly Vehicle vehicle;
            private readonly int primary, secondary, pearlescent, wheels, dashboard, interior;
            private readonly bool customPrimary, customSecondary;
            private readonly int r1, g1, b1, r2, g2, b2;
            private readonly int? primaryFinish, secondaryFinish;
            private readonly float enveff;

            internal Paint(Vehicle vehicle)
            {
                this.vehicle = vehicle;
                var handle = vehicle.Handle;
                GetVehicleColours(handle, ref primary, ref secondary);
                GetVehicleExtraColours(handle, ref pearlescent, ref wheels);
                GetVehicleDashboardColour(handle, ref dashboard);
                GetVehicleInteriorColour(handle, ref interior);
                customPrimary = GetIsVehiclePrimaryColourCustom(handle);
                customSecondary = GetIsVehicleSecondaryColourCustom(handle);
                if (customPrimary)
                {
                    GetVehicleCustomPrimaryColour(handle, ref r1, ref g1, ref b1);
                }
                if (customSecondary)
                {
                    GetVehicleCustomSecondaryColour(handle, ref r2, ref g2, ref b2);
                }
                primaryFinish = VehicleOptions.GetPaintFinishState(vehicle, true);
                secondaryFinish = VehicleOptions.GetPaintFinishState(vehicle, false);
                enveff = GetVehicleEnveffScale(handle);
            }

            internal int Handle => vehicle.Handle;

            internal bool Restore()
            {
                if (!vehicle.Exists())
                {
                    return false;
                }
                var handle = vehicle.Handle;
                ClearVehicleCustomPrimaryColour(handle);
                ClearVehicleCustomSecondaryColour(handle);
                SetVehicleColours(handle, primary, secondary);
                SetVehicleExtraColours(handle, pearlescent, wheels);

                // Before the custom colours: changing the paint type resets those.
                RestoreFinish(true, primaryFinish);
                RestoreFinish(false, secondaryFinish);

                if (customPrimary)
                {
                    SetVehicleCustomPrimaryColour(handle, r1, g1, b1);
                }
                if (customSecondary)
                {
                    SetVehicleCustomSecondaryColour(handle, r2, g2, b2);
                }
                SetVehicleDashboardColour(handle, dashboard);
                SetVehicleInteriorColour(handle, interior);
                SetVehicleEnveffScale(handle, enveff);
                return true;
            }

            private void RestoreFinish(bool isPrimary, int? finish)
            {
                if (finish.HasValue)
                {
                    VehicleOptions.ApplyPaintFinish(vehicle, isPrimary, finish.Value);
                }
                else
                {
                    VehicleOptions.SetPaintFinishState(vehicle, isPrimary, null);
                }
            }
        }

        private static Paint kept = null;
        private static bool changed = false;

        /// <summary>
        /// Remembers the paint when one of these menus opens, and restores it when that menu closes. MenuAPI closes a
        /// menu before opening the next, so going into a submenu also undoes a preview that wasn't kept.
        /// </summary>
        internal static void Watch(params Menu[] menus)
        {
            foreach (var menu in menus)
            {
                menu.OnMenuOpen += (_) => Remember();
                menu.OnMenuClose += (_) => Undo();
            }
        }

        private static void Remember()
        {
            var vehicle = GetVehicle();
            kept = vehicle != null && vehicle.Exists() ? new Paint(vehicle) : null;
            changed = false;
        }

        /// <summary>Call right before previewing something on this vehicle.</summary>
        internal static void Changed(Vehicle vehicle)
        {
            // The player may have switched vehicles, or got in one, with the menu open.
            if (kept == null || kept.Handle != vehicle.Handle)
            {
                Undo();
                Remember();
            }
            changed = true;
        }

        /// <summary>Call after the player picked something with Enter.</summary>
        internal static void Keep()
        {
            Remember();
            Notify.Success("Paint applied.");
        }

        private static void Undo()
        {
            if (changed && kept != null && kept.Restore())
            {
                Notify.Info("Your old paint is back. Press enter on a color to keep it.");
            }
            changed = false;
            kept = null;
        }
    }
}
