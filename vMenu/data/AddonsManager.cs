using System.Collections.Generic;

using CitizenFX.Core;

using Newtonsoft.Json;

using static vMenuShared.ConfigManager;

namespace vMenuClient.data
{
    /// <summary>
    /// Everything this player is permitted to see that was authored in the server's Lua config:
    /// addon vehicles/weapons/peds/engine sounds/tattoos, named vehicle extras, and the map locations.
    /// Populated from the server's "vMenu:SetAddons" payload (see vMenuServer/AddonsConfig.cs).
    ///
    /// The server has already applied ACE permissions before sending, so anything in here is
    /// allowed by definition -- there is no client-side filtering left to do. Menu construction
    /// waits on MainMenu.AddonsSetupComplete, so this is fully populated before any menu is built.
    ///
    /// Field names are lower-case to match the JSON keys.
    /// </summary>
    public static class AddonsManager
    {
        public class AddonItem
        {
            public string spawn;
            public string label;
        }

        public class AddonWeapon
        {
            public string spawn;
            public string label;
            public List<AddonItem> components;
        }

        public class AddonPed
        {
            public string spawn;
            public string label;
            /// <summary>main, animal, male, female or other.</summary>
            public string category;
        }

        public class EupState
        {
            // Default true => "no restriction" (also used when EUP gating is disabled server-side).
            public bool allowed = true;
            /// <summary>Base-game drawable counts per freemode model and component, only sent when not allowed.</summary>
            public Dictionary<string, Dictionary<int, int>> baseCounts;
            /// <summary>The game build the counts were captured on.</summary>
            public int build;
            /// <summary>Clothing packs that count as EUP, only sent when not allowed.</summary>
            public List<string> collections;
        }

        public class RestrictedModels
        {
            public List<string> vehicles;
            public List<string> peds;
            public List<string> weapons;
        }

        private class Payload
        {
            [JsonProperty("vehicles")]     public List<AddonItem>   vehicles     { get; set; }
            [JsonProperty("weapons")]      public List<AddonWeapon> weapons      { get; set; }
            [JsonProperty("peds")]         public List<AddonPed>    peds         { get; set; }
            [JsonProperty("engineSounds")] public List<AddonItem>   engineSounds { get; set; }
            [JsonProperty("tattoos")]      public List<Tattoo>      tattoos      { get; set; }
            [JsonProperty("extraBlendableFaces")] public List<string> extraBlendableFaces { get; set; }
            [JsonProperty("extras")]       public Dictionary<string, Dictionary<int, string>> extras { get; set; }
            [JsonProperty("locations")]    public Locations         locations    { get; set; }
            [JsonProperty("eup")]          public EupState          eup          { get; set; }
            [JsonProperty("restricted")]   public RestrictedModels  restricted   { get; set; }
            [JsonProperty("weatherSchedules")] public List<string> weatherSchedules { get; set; }
        }

        // Whitelisted base-game models this player may not use (Config.ModelWhitelist), as model hashes.
        private static HashSet<uint> restrictedVehicles = new HashSet<uint>();
        private static HashSet<uint> restrictedPeds = new HashSet<uint>();
        private static HashSet<uint> restrictedWeapons = new HashSet<uint>();

        public static bool IsVehicleRestricted(uint model) => restrictedVehicles.Contains(model);
        public static bool IsPedRestricted(uint model) => restrictedPeds.Contains(model);
        public static bool IsWeaponRestricted(uint hash) => restrictedWeapons.Contains(hash);

        private static HashSet<uint> Hashes(List<string> names)
        {
            var hashes = new HashSet<uint>();
            foreach (var name in names ?? new List<string>())
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    hashes.Add(Game.GenerateHashASCII(name));
                }
            }
            return hashes;
        }

        public static List<AddonItem> Vehicles { get; private set; } = new List<AddonItem>();
        public static List<AddonWeapon> Weapons { get; private set; } = new List<AddonWeapon>();
        public static List<AddonPed> Peds { get; private set; } = new List<AddonPed>();
        public static List<AddonItem> EngineSounds { get; private set; } = new List<AddonItem>();
        /// <summary>Custom overlay-pack tattoos (not ACE gated); only collectionName, name and gender are set.</summary>
        public static List<Tattoo> Tattoos { get; private set; } = new List<Tattoo>();
        /// <summary>
        /// Labels for addon head-blend faces (not ACE gated). Entry i is head blend index
        /// (base-game face count + i), so order matters and entries are never dropped server-side.
        /// </summary>
        public static List<string> ExtraBlendableFaces { get; private set; } = new List<string>();
        public static Dictionary<string, Dictionary<int, string>> Extras { get; private set; } = new Dictionary<string, Dictionary<int, string>>();
        public static List<TeleportLocation> Teleports { get; private set; } = new List<TeleportLocation>();
        public static List<LocationBlip> Blips { get; private set; } = new List<LocationBlip>();
        public static EupState Eup { get; private set; } = new EupState();
        /// <summary>Names of the server's weather schedules, empty when this player may not start one.</summary>
        public static List<string> WeatherSchedules { get; private set; } = new List<string>();

        public static void Load(string json)
        {
            try
            {
                var payload = JsonConvert.DeserializeObject<Payload>(json) ?? new Payload();
                Vehicles = payload.vehicles ?? new List<AddonItem>();
                Weapons = payload.weapons ?? new List<AddonWeapon>();
                Peds = payload.peds ?? new List<AddonPed>();
                EngineSounds = payload.engineSounds ?? new List<AddonItem>();
                Tattoos = payload.tattoos ?? new List<Tattoo>();
                ExtraBlendableFaces = payload.extraBlendableFaces ?? new List<string>();
                Extras = payload.extras ?? new Dictionary<string, Dictionary<int, string>>();
                Teleports = payload.locations.teleports ?? new List<TeleportLocation>();
                Blips = payload.locations.blips ?? new List<LocationBlip>();
                Eup = payload.eup ?? new EupState();
                EupBaseCounts.Load(Eup);
                WeatherSchedules = payload.weatherSchedules ?? new List<string>();
                restrictedVehicles = Hashes(payload.restricted?.vehicles);
                restrictedPeds = Hashes(payload.restricted?.peds);
                restrictedWeapons = Hashes(payload.restricted?.weapons);
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"[vMenu] [Addons] Failed to parse addon payload: {ex.Message}");
                Reset();
            }
        }

        private static void Reset()
        {
            Vehicles = new List<AddonItem>();
            Weapons = new List<AddonWeapon>();
            Peds = new List<AddonPed>();
            EngineSounds = new List<AddonItem>();
            Tattoos = new List<Tattoo>();
            ExtraBlendableFaces = new List<string>();
            Extras = new Dictionary<string, Dictionary<int, string>>();
            Teleports = new List<TeleportLocation>();
            Blips = new List<LocationBlip>();
            Eup = new EupState();
            WeatherSchedules = new List<string>();
            restrictedVehicles = new HashSet<uint>();
            restrictedPeds = new HashSet<uint>();
            restrictedWeapons = new HashSet<uint>();
        }
    }
}
