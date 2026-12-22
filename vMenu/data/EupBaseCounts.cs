using System;
using System.Collections.Generic;

using CitizenFX.Core;

using static CitizenFX.Core.Native.API;

namespace vMenuClient.data
{
    /// <summary>
    /// Tells EUP clothing apart from base-game clothing for players without the EUP permission. It knows two ways:
    /// the base-game counts captured with "vmenuserver eupcapture", and the clothing pack (collection) names listed
    /// in Config.Addons.eup.collections. With neither, nothing is limited.
    /// </summary>
    public static class EupBaseCounts
    {
        private static Dictionary<uint, Dictionary<int, int>> baseCounts = new Dictionary<uint, Dictionary<int, int>>();
        private static HashSet<string> collections = new HashSet<string>();

        internal static void Load(AddonsManager.EupState eup)
        {
            baseCounts = new Dictionary<uint, Dictionary<int, int>>();
            foreach (var model in eup.baseCounts ?? new Dictionary<string, Dictionary<int, int>>())
            {
                baseCounts[Game.GenerateHashASCII(model.Key)] = model.Value;
            }
            collections = new HashSet<string>(eup.collections ?? new List<string>(), StringComparer.OrdinalIgnoreCase);

            if (eup.allowed)
            {
                return;
            }
            if (baseCounts.Count == 0 && collections.Count == 0)
            {
                Debug.WriteLine("[vMenu] [Addons] The EUP limit is on, but the server has no clothing counts or EUP collections yet, so nothing is limited. See Config.Addons.eup in config_server.lua.");
            }
            else if (baseCounts.Count > 0 && eup.build != GetGameBuildNumber())
            {
                Debug.WriteLine($"[vMenu] [Addons] The EUP clothing counts were captured on game build {eup.build}, but this is build {GetGameBuildNumber()}. Run eupcapture again, or newer base-game clothing stays hidden.");
            }
        }

        /// <summary>
        /// The number of base-game drawables of this component, or -1 when it isn't known.
        /// </summary>
        public static int For(uint model, int component)
        {
            return baseCounts.TryGetValue(model, out var components) && components.TryGetValue(component, out var count) ? count : -1;
        }

        /// <summary>
        /// Whether a whole clothing pack is off limits to this player.
        /// </summary>
        public static bool IsCollectionLocked(string collection)
        {
            return !AddonsManager.Eup.allowed && !string.IsNullOrEmpty(collection) && collections.Contains(collection);
        }

        /// <summary>
        /// Whether this drawable is EUP clothing the player isn't allowed to use.
        /// </summary>
        public static bool IsLocked(int ped, int component, int drawable)
        {
            if (AddonsManager.Eup.allowed || drawable < 0)
            {
                return false;
            }
            var baseCount = For((uint)GetEntityModel(ped), component);
            if (baseCount >= 0 && drawable >= baseCount)
            {
                return true;
            }
            return collections.Count > 0 && IsCollectionLocked(GetPedCollectionNameFromDrawable(ped, component, drawable));
        }
    }
}
