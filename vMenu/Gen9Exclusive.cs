using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using CitizenFX.Core;

using MenuAPI;

using static CitizenFX.Core.Native.API;

namespace vMenuClient
{
    /// <summary>
    /// FiveM's game lists the clothing and vehicle upgrades made for the newer version of GTA V, but refuses to
    /// use them. These helpers find them so menus can pass over them (idea from vMenu Enhanced 28f9f7c8 / a1edbbd8).
    /// </summary>
    internal static class Gen9Exclusive
    {
        private static bool vehicleModCheckUnavailable = false;

        internal static bool Component(int ped, int component, int drawable)
        {
            return drawable >= 0 && IsPedComponentVariationGen9Exclusive(ped, component, drawable);
        }

        /// <summary>
        /// Whether the player can't use this drawable: it is made for the newer game, or it is EUP clothing they
        /// have no permission for.
        /// </summary>
        internal static bool Blocked(int ped, int component, int drawable)
        {
            return Component(ped, component, drawable) || data.EupBaseCounts.IsLocked(ped, component, drawable);
        }

        internal static string BlockedReason(int ped, int component, int drawable)
        {
            return Component(ped, component, drawable)
                ? "That item only works in the newer version of GTA V."
                : "You don't have permission to use EUP clothing.";
        }

        internal static bool VehicleMod(int vehicle, int modType, int modIndex)
        {
            if (vehicleModCheckUnavailable || modIndex < 0)
            {
                return false;
            }

            try
            {
                return CallIsVehicleModGen9Exclusive(vehicle, modType, modIndex);
            }
            catch (Exception e)
            {
                // Older game builds don't have this native at all.
                vehicleModCheckUnavailable = true;
                Debug.WriteLine($"[vMenu] This game build can't check for newer-game vehicle upgrades, so they stay in the list: {e.Message}");
                return false;
            }
        }

        // Kept apart so that a client without this method fails here, inside the caller's try block.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool CallIsVehicleModGen9Exclusive(int vehicle, int modType, int modIndex)
        {
            return IsVehicleModGen9Exclusive(vehicle, modType, modIndex);
        }

        /// <summary>
        /// The mod indexes this vehicle can really fit for a mod type, starting with stock (-1).
        /// </summary>
        internal static List<int> FittableMods(int vehicle, int modType, int modCount)
        {
            var indexes = new List<int>(modCount + 1) { -1 };
            for (var i = 0; i < modCount; i++)
            {
                if (!VehicleMod(vehicle, modType, i))
                {
                    indexes.Add(i);
                }
            }
            return indexes;
        }

        /// <summary>
        /// For a list where the list index is the drawable id: when the player scrolls onto a drawable the game
        /// won't use, moves the list on in the same direction to the next one it will. Skipping instead of
        /// removing keeps every drawable's id the same. Returns the list index to use.
        /// </summary>
        internal static int SkipComponents(MenuListItem item, int ped, int component, int oldIndex, int newIndex)
        {
            var count = item.ItemsCount;
            if (!Blocked(ped, component, newIndex))
            {
                return newIndex;
            }

            // The list wraps around, so going from the last entry to the first still counts as moving right.
            var movedRight = newIndex == oldIndex + 1 || (oldIndex == count - 1 && newIndex == 0);
            var step = movedRight ? 1 : -1;

            var index = newIndex;
            for (var i = 0; i < count && Blocked(ped, component, index); i++)
            {
                index = (index + step + count) % count;
            }

            item.ListIndex = index;
            return index;
        }
    }
}
