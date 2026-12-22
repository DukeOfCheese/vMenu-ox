using System;
using System.Collections.Generic;
using System.Linq;

using CitizenFX.Core;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using vMenuShared;

using static CitizenFX.Core.Native.API;

namespace vMenuServer
{
    /// <summary>
    /// Outfits that staff publish for everyone, grouped by category. Each category has its own ACE,
    /// vMenu.OutfitPresets.&lt;category&gt; (lower case, letters and digits only). Stored in the server's KVP.
    /// </summary>
    public class OutfitPresets : BaseScript
    {
        private const string KvpKey = "vmenu_outfit_presets";
        private const int MaxPresets = 300;
        private const int MaxNameLength = 40;
        private const int MaxOutfitLength = 4096;

        private class Preset
        {
            public string id;
            public string category;
            public string name;
            public bool male;
            /// <summary>The same JSON as an outfit code (see server/outfitCodes.lua).</summary>
            public string outfit;
        }

        private class PresetInfo
        {
            public string id;
            public string category;
            public string name;
            public bool male;
        }

        private static List<Preset> presets = null;

        private static List<Preset> GetPresets()
        {
            if (presets == null)
            {
                var stored = GetResourceKvpString(KvpKey);
                // Let a read error surface instead of starting empty, or the next save would wipe every preset.
                presets = string.IsNullOrEmpty(stored) ? new List<Preset>() : JsonConvert.DeserializeObject<List<Preset>>(stored);
            }
            return presets;
        }

        private static void Store() => SetResourceKvp(KvpKey, JsonConvert.SerializeObject(presets));

        private static string Slug(string category) => new string(category.ToLowerInvariant().Where(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')).ToArray());

        private static bool CanManage(Player player) => PermissionsManager.IsAllowed(PermissionsManager.Permission.SMManagePresets, player);

        private static bool CanWear(Player player, string category)
        {
            return !ConfigManager.GetSettingsBool(ConfigManager.Setting.vmenu_use_permissions)
                || CanManage(player)
                || IsPlayerAceAllowed(player.Handle, "vMenu.OutfitPresets." + Slug(category));
        }

        private static void SendList(Player player)
        {
            var visible = GetPresets()
                .Where(p => CanWear(player, p.category))
                .Select(p => new PresetInfo { id = p.id, category = p.category, name = p.name, male = p.male });
            player.TriggerEvent("vMenu:OutfitPresets:List", JsonConvert.SerializeObject(visible));
        }

        [EventHandler("vMenu:OutfitPresets:Request")]
        internal void Request([FromSource] Player source)
        {
            if (source != null && !MainServer.RateLimiter.IsLimited(source, "OutfitPresetList", 500))
            {
                SendList(source);
            }
        }

        [EventHandler("vMenu:OutfitPresets:Wear")]
        internal void Wear([FromSource] Player source, string id)
        {
            if (source == null || MainServer.RateLimiter.IsLimited(source, "OutfitPresetWear", 500))
            {
                return;
            }
            var preset = GetPresets().Find(p => p.id == id);
            if (preset == null || !CanWear(source, preset.category))
            {
                source.TriggerEvent("vMenu:Notify", "~r~That outfit is no longer available.");
                SendList(source);
                return;
            }
            source.TriggerEvent("vMenu:OutfitPresets:Apply", preset.name, preset.outfit);
        }

        [EventHandler("vMenu:OutfitPresets:Save")]
        internal void Save([FromSource] Player source, string category, string name, bool male, string outfit)
        {
            if (!StaffMenu.IsStaffAllowed(source, PermissionsManager.Permission.SMManagePresets))
            {
                return;
            }

            category = category?.Trim();
            name = name?.Trim();
            if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(name) || category.Length > MaxNameLength || name.Length > MaxNameLength || Slug(category).Length == 0)
            {
                source.TriggerEvent("vMenu:Notify", $"~r~The category and name need 1 to {MaxNameLength} characters, and the category at least one letter or digit.");
                return;
            }
            if (!IsValidOutfit(outfit))
            {
                source.TriggerEvent("vMenu:Notify", "~r~That outfit could not be read, nothing was saved.");
                return;
            }

            var all = GetPresets();
            // Categories that share a permission are the same category, however they were typed.
            category = all.Find(p => Slug(p.category) == Slug(category))?.category ?? category;
            var existing = all.Find(p => p.category == category && p.male == male && string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.outfit = outfit;
            }
            else if (all.Count >= MaxPresets)
            {
                source.TriggerEvent("vMenu:Notify", $"~r~There are already {MaxPresets} server outfits, delete some first.");
                return;
            }
            else
            {
                all.Add(new Preset { id = Guid.NewGuid().ToString("N"), category = category, name = name, male = male, outfit = outfit });
            }

            Store();
            ServerLog.Staff(existing != null ? "Updated a server outfit" : "Added a server outfit", source, details: $"{category}: {name}");
            source.TriggerEvent("vMenu:Notify", $"~g~Server outfit {(existing != null ? "updated" : "added")}: {name}~s~. Its permission is vMenu.OutfitPresets.{Slug(category)}");
            SendList(source);
        }

        [EventHandler("vMenu:OutfitPresets:Delete")]
        internal void Delete([FromSource] Player source, string id)
        {
            if (!StaffMenu.IsStaffAllowed(source, PermissionsManager.Permission.SMManagePresets))
            {
                return;
            }
            var preset = GetPresets().Find(p => p.id == id);
            if (preset != null)
            {
                presets.Remove(preset);
                Store();
                ServerLog.Staff("Deleted a server outfit", source, details: $"{preset.category}: {preset.name}");
                source.TriggerEvent("vMenu:Notify", $"Server outfit deleted: {preset.name}");
            }
            SendList(source);
        }

        private static bool IsValidOutfit(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > MaxOutfitLength)
            {
                return false;
            }
            try
            {
                var root = JObject.Parse(json);
                return IsSlotList(root["Clothes"], 11) && IsSlotList(root["Props"], 12) && ((JObject)root["Clothes"]).Count > 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsSlotList(JToken token, int maxSlot)
        {
            return token is JObject slots && slots.Properties().All(slot =>
                int.TryParse(slot.Name, out var id) && id >= 0 && id <= maxSlot
                && slot.Value is JObject item
                && item["Item"]?.Type == JTokenType.Integer && (int)item["Item"] >= -1 && (int)item["Item"] <= 100000
                && item["Texture"]?.Type == JTokenType.Integer && (int)item["Texture"] >= -1 && (int)item["Texture"] <= 1000);
        }
    }
}
