using System;
using System.Collections.Generic;

using CitizenFX.Core;

using Newtonsoft.Json;


using static CitizenFX.Core.Native.API;

namespace vMenuShared
{
    public static class ConfigManager
    {
        public enum Setting
        {
            // General settings
            vmenu_use_permissions,
            vmenu_menu_staff_only,
            vmenu_menu_toggle_key,
            vmenu_noclip_toggle_key,
            vmenu_keep_spawned_vehicles_persistent,
            vmenu_use_els_compatibility_mode,
            vmenu_handle_invisibility,
            vmenu_quit_session_in_rockstar_editor,
            vmenu_server_info_message,
            vmenu_server_info_website_url,
            vmenu_teleport_to_wp_keybind_key,
            vmenu_disable_spawning_as_default_character,
            vmenu_enable_animals_spawn_menu,
            vmenu_pvp_mode,
            keep_player_head_props,
            vmenu_player_names_distance,
            vmenu_disable_entity_outlines_tool,
            vmenu_disable_player_stats_setup,
            vmenu_outfit_codes,
            vmenu_vehicle_codes,
            vmenu_loadout_codes,
            vmenu_vehicle_spawner_cooldown,
            vmenu_delete_vehicle_distance,
            vmenu_using_custom_notify,

            // Vehicle Chameleon Colours
            vmenu_using_chameleon_colours,

            // Prevent Extras Abuse
            vmenu_prevent_extras_when_damaged,
            vmenu_allowed_engine_damage_for_extra_change,
            vmenu_allowed_body_damage_for_extra_change,

            // MP Ped preview setting,
            vmenu_mp_ped_preview,

            // Kick & ban settings
            vmenu_default_ban_message_information,
            vmenu_auto_ban_cheaters,
            vmenu_auto_ban_cheaters_ban_message,
            vmenu_log_ban_actions,
            vmenu_log_kick_actions,

            // Online players action rate limit
            vmenu_online_players_action_limit,
            vmenu_online_players_action_limit_seconds,

            // Freecam and prop sets
            vmenu_freecam_max_distance,
            vmenu_prop_set_limit,

            // Weather settings
            vmenu_enable_weather_sync,
            vmenu_enable_dynamic_weather,
            vmenu_dynamic_weather_timer,
            vmenu_current_weather,
            vmenu_weather_schedule,
            vmenu_blackout_enabled,
            vmenu_vehicle_blackout_enabled,
            vmenu_blackout_affect_vehicles,
            vmenu_weather_change_duration,
            vmenu_enable_snow,

            // Time settings
            vmenu_enable_time_sync,
            vmenu_freeze_time,
            vmenu_ingame_minute_duration,
            vmenu_current_hour,
            vmenu_current_minute,
            vmenu_sync_to_machine_time,
            vmenu_smooth_time_transitions,
            // Key Mapping
            vmenu_keymapping_id,

            // Theme
            vmenu_theme,

            // Menu search
            vmenu_enable_menu_search,
        }

        /// <summary>
        /// Get a boolean setting.
        /// </summary>
        /// <param name="setting"></param>
        /// <returns></returns>
        public static bool GetSettingsBool(Setting setting)
        {
            return GetConvar(setting.ToString(), "false") == "true";
        }

        /// <summary>
        /// Get an integer setting.
        /// </summary>
        /// <param name="setting"></param>
        /// <returns></returns>
        public static int GetSettingsInt(Setting setting, int defaultValue = -1)
        {
            var convarInt = GetConvarInt(setting.ToString(), defaultValue);
            if (convarInt == defaultValue)
            {
                if (int.TryParse(GetConvar(setting.ToString(), defaultValue.ToString()), out var convarIntAlt))
                {
                    return convarIntAlt;
                }
            }
            return convarInt;
        }

        /// <summary>
        /// Get a float setting.
        /// </summary>
        /// <param name="setting"></param>
        /// <returns></returns>
        public static float GetSettingsFloat(Setting setting, float defaultValue = -1f)
        {
            if (float.TryParse(GetConvar(setting.ToString(), ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// Get a string setting.
        /// </summary>
        /// <param name="setting"></param>
        /// <returns></returns>
        public static string GetSettingsString(Setting setting, string defaultValue = null)
        {
            var value = GetConvar(setting.ToString(), defaultValue ?? "");
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            return value;
        }

        /// <summary>
        /// Debugging mode
        /// </summary>
        public static bool DebugMode => IsDuplicityVersion() ? IsServerDebugModeEnabled() : IsClientDebugModeEnabled();

        /// <summary>
        /// Default value for server debugging mode.
        /// </summary>
        /// <returns></returns>
        public static bool IsServerDebugModeEnabled()
        {
            return (GetResourceMetadata(GetCurrentResourceName(), "server_debug_mode", 0) ?? "").ToLower() == "true";
        }

        /// <summary>
        /// Default value for client debugging mode.
        /// </summary>
        /// <returns></returns>
        public static bool IsClientDebugModeEnabled()
        {
            return (GetResourceMetadata(GetCurrentResourceName(), "client_debug_mode", 0) ?? "").ToLower() == "true";
        }

        #region Location data structures
        // Teleport locations and map blips are authored in config/locations.lua and pushed to
        // clients by the server (see vMenuServer/AddonsConfig.cs); these structs are just the
        // shared wire format. The client copies live in MiscSettings.TpLocations / AddonsManager.
        /// <summary>
        /// Struct used for deserializing json only.
        /// </summary>
        public struct Locations
        {
            public List<TeleportLocation> teleports;
            public List<LocationBlip> blips;
        }

        /// <summary>
        /// Teleport location struct.
        /// </summary>
        public struct TeleportLocation
        {
            public string name;
            public Vector3 coordinates;
            public float heading;

            public TeleportLocation(string name, Vector3 coordinates, float heading)
            {
                this.name = name;
                this.coordinates = coordinates;
                this.heading = heading;
            }
        }

        /// <summary>
        /// Location blip struct.
        /// </summary>
        public struct LocationBlip
        {
            public string name;
            public Vector3 coordinates;
            public int spriteID;
            public int color;

            public LocationBlip(string name, Vector3 coordinates, int spriteID, int color)
            {
                this.name = name;
                this.coordinates = coordinates;
                this.spriteID = spriteID;
                this.color = color;
            }
        }
        #endregion
    }




}
