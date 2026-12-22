using System;
using System.Collections.Generic;
using System.Linq;

using CitizenFX.Core;

using static CitizenFX.Core.Native.API;

namespace vMenuShared
{
    public static class PermissionsManager
    {
        public enum Permission
        {
            // Global
            #region global
            Everything,
            DontKickMe,
            DontBanMe,
            NoClip,
            Staff,
            Freecam,
            #endregion

            // Staff Menu
            #region staff menu
            SMMenu,
            SMAll,
            SMAnnounce,
            SMFreeze,
            SMClearVehicles,
            SMRefreshPermissions,
            SMManagePresets,
            #endregion

            // Prop Sets
            #region prop sets
            PSMenu,
            PSAll,
            PSPlace,
            PSSpawnSets,
            #endregion

            // Online Players
            #region online players
            OPMenu,
            OPAll,
            OPTeleport,
            OPWaypoint,
            OPSpectate,
            OPSendMessage,
            OPIdentifiers,
            OPSummon,
            OPKill,
            OPKick,
            OPPermBan,
            OPTempBan,
            OPUnban,
            OPViewBannedPlayers,
            OPSeePrivateMessages,
            #endregion

            // Player Options
            #region player options
            POMenu,
            POAll,
            POGod,
            POInvisible,
            POFastRun,
            POFastSwim,
            POSuperjump,
            PONoRagdoll,
            PONeverWanted,
            POSetWanted,
            POClearBlood,
            POSetBlood,
            POIgnored,
            POStayInVehicle,
            POMaxHealth,
            POMaxArmor,
            POCleanPlayer,
            PODryPlayer,
            POWetPlayer,
            POVehicleAutoPilotMenu,
            POFreeze,
            POScenarios,
            POUnlimitedStamina,
            #endregion

            // Vehicle Options
            #region vehicle options
            VOMenu,
            VOAll,
            VOGod,
            VOKeepClean,
            VORepair,
            VOWash,
            VOEngine,
            VODestroyEngine,
            VOFixEngine,
            VOBikeSeatbelt,
            VOSpeedLimiter,
            VOChangePlate,
            VOMod,
            VOHandling,
            VOColors,
            VOLiveries,
            VOEngineSound,
            VOComponents,
            VODoors,
            VOWindows,
            VOFreeze,
            VOInvisible,
            VOTorqueMultiplier,
            VOPowerMultiplier,
            VOBrakeMultiplier,
            VOFlip,
            VOAlarm,
            VOCycleSeats,
            VOEngineAlwaysOn,
            VONoSiren,
            VONoHelmet,
            VOLights,
            VOFixOrDestroyTires,
            VODelete,
            VOUnderglow,
            VOFlashHighbeamsOnHonk,
            VODisableTurbulence,
            VOAnchorBoat,
            VOInfiniteFuel,
            VOFlares,
            VOPlaneBombs,
            VOBulletproofTires,
            VOBypassExtraDamage,
            #endregion

            // Vehicle Spawner
            #region vehicle spawner
            VSMenu,
            VSAll,
            VSBypassRateLimit,
            VSDisableReplacePrevious,
            VSSpawnByName,
            VSCompacts,
            VSSedans,
            VSSUVs,
            VSCoupes,
            VSMuscle,
            VSSportsClassic,
            VSSports,
            VSSuper,
            VSMotorcycles,
            VSOffRoad,
            VSIndustrial,
            VSUtility,
            VSVans,
            VSCycles,
            VSBoats,
            VSHelicopters,
            VSPlanes,
            VSService,
            VSEmergency,
            VSMilitary,
            VSCommercial,
            VSTrains,
            VSOpenWheel,
            #endregion

            // Saved Vehicles
            #region saved vehicles
            SVMenu,
            SVAll,
            SVSpawn,
            #endregion

            // Personal Vehicle
            #region personal vehicle
            PVMenu,
            PVAll,
            PVToggleEngine,
            PVToggleLights,
            PVToggleStance,
            PVKickPassengers,
            PVLockDoors,
            PVDoors,
            PVSoundHorn,
            PVToggleAlarm,
            PVAddBlip,
            PVExclusiveDriver,
            #endregion

            // Player Appearance
            #region player appearance
            PAMenu,
            PAAll,
            PACustomize,
            PASpawnSaved,
            PASpawnNew,
            #endregion

            // Time Options
            #region time options
            TOMenu,
            TOAll,
            TOFreezeTime,
            TOSetTime,
            #endregion

            // Weather Options
            #region weather options
            WOMenu,
            WOAll,
            WODynamic,
            WOBlackout,
            WOVehBlackout,
            WOSetWeather,
            WORemoveClouds,
            WORandomizeClouds,
            WOSchedule,
            #endregion

            // Weapon Options
            #region weapon options
            WPMenu,
            WPAll,
            WPGetAll,
            WPRemoveAll,
            WPUnlimitedAmmo,
            WPNoReload,
            WPSpawn,
            WPEditStats,
            WPSpawnByName,
            WPSetAllAmmo,
            #endregion

            //Weapons Permissions
            #region weapon specific permissions
            WPAPPistol,
            WPAdvancedRifle,
            WPAssaultRifle,
            WPAssaultRifleMk2,
            WPAssaultSMG,
            WPAssaultShotgun,
            WPBZGas,
            WPBall,
            WPBat,
            WPBattleAxe,
            WPBottle,
            WPBullpupRifle,
            WPBullpupRifleMk2,
            WPBullpupShotgun,
            WPCarbineRifle,
            WPCarbineRifleMk2,
            WPCombatMG,
            WPCombatMGMk2,
            WPCombatPDW,
            WPCombatPistol,
            WPCompactGrenadeLauncher,
            WPCompactRifle,
            WPCrowbar,
            WPDagger,
            WPDoubleAction,
            WPDoubleBarrelShotgun,
            WPFireExtinguisher,
            WPFirework,
            WPFlare,
            WPFlareGun,
            WPFlashlight,
            WPGolfClub,
            WPGrenade,
            WPGrenadeLauncher,
            WPGrenadeLauncherSmoke,
            WPGusenberg,
            WPHammer,
            WPHatchet,
            WPHeavyPistol,
            WPHeavyShotgun,
            WPHeavySniper,
            WPHeavySniperMk2,
            WPHomingLauncher,
            WPKnife,
            WPKnuckleDuster,
            WPMG,
            WPMachete,
            WPMachinePistol,
            WPMarksmanPistol,
            WPMarksmanRifle,
            WPMarksmanRifleMk2,
            WPMicroSMG,
            WPMiniSMG,
            WPMinigun,
            WPMolotov,
            WPMusket,
            WPNightVision,
            WPNightstick,
            WPParachute,
            WPPetrolCan,
            WPPipeBomb,
            WPPistol,
            WPPistol50,
            WPPistolMk2,
            WPPoolCue,
            WPProximityMine,
            WPPumpShotgun,
            WPPumpShotgunMk2,
            WPRPG,
            WPRailgun,
            WPRevolver,
            WPRevolverMk2,
            WPSMG,
            WPSMGMk2,
            WPSNSPistol,
            WPSNSPistolMk2,
            WPSawnOffShotgun,
            WPSmokeGrenade,
            WPSniperRifle,
            WPSnowball,
            WPSpecialCarbine,
            WPSpecialCarbineMk2,
            WPStickyBomb,
            WPStunGun,
            WPSweeperShotgun,
            WPSwitchBlade,
            WPUnarmed,
            WPVintagePistol,
            WPWrench,
            WPPlasmaPistol,
            WPPlasmaCarbine,
            WPPlasmaMinigun,
            WPStoneHatchet,
            // MPHEIST3 DLC (v 1868)
            WPCeramicPistol,
            WPNavyRevolver,
            WPHazardCan,
            // MPHEIST4 DLC (v 2189)
            WPPericoPistol,
            WPMilitaryRifle,
            WPCombatShotgun,
            // MPSECURITY DLC (v 2545)
            WPEMPLauncher,
            WPHeavyRifle,
            WPFertilizerCan,
            WPStunGunMP,
            // MPSUM2 DLC (v 2699)
            WPPrecisionRifle,
            WPTacticalRifle,
            // MPCHRISTMAS3 DLC (V 2802)
            WPPistolXM3,
            WPCandyCane,
            WPRailgunXM3,
            WPAcidPackage,
            // MP2023_01 DLC (V 2944)
            WPTecPistol,
            // MP2023_02 DLC (V 3095)
            WPBattleRifle,
            WPSnowLauncher,
            WPHackingDevice,
            // MP2024_01 DLC (V 3258)
            WPStunRod,
            // MP2025_02 DLC (V 3717)
            WPNewspaper,
            #endregion

            // Weapon Loadouts Menu
            #region weapon loadouts
            WLMenu,
            WLAll,
            WLEquip,
            WLEquipOnRespawn,
            #endregion

            // Misc Settings
            #region misc settings
            MSAll,
            MSClearArea,
            MSTeleportToWp,
            MSTeleportToCoord,
            MSShowCoordinates,
            MSShowLocation,
            MSJoinQuitNotifs,
            MSDeathNotifs,
            MSNightVision,
            MSThermalVision,
            MSLocationBlips,
            MSPlayerBlips,
            MSOverheadNames,
            MSTeleportLocations,
            MSTeleportSaveLocation,
            MSConnectionMenu,
            MSRestoreAppearance,
            MSRestoreWeapons,
            MSDriftMode,
            MSEntitySpawner,
            MSDevTools,
            #endregion
        };

        public static Dictionary<Permission, bool> Permissions { get; private set; } = new Dictionary<Permission, bool>();
        public static bool ArePermissionsSetup { get; set; } = false;


#if SERVER
        /// <summary>
        /// Public function to check if a permission is allowed.
        /// </summary>
        /// <param name="permission"></param>
        /// <param name="source"></param>
        /// <returns></returns>
        public static bool IsAllowed(Permission permission, Player source) => IsAllowedServer(permission, source);

        /// <summary>
        /// Public function to check if a permission is allowed.
        /// </summary>
        /// <param name="permission"></param>
        /// <param name="playerHandle"></param>
        /// <returns></returns>
        public static bool IsAllowed(Permission permission, string playerHandle) => IsAllowedServer(permission, playerHandle);
#endif

#if CLIENT
        /// <summary>
        /// Public function to check if a permission is allowed.
        /// </summary>
        /// <param name="permission"></param>
        /// <param name="checkAnyway">if true, then the permissions will be checked even if they aren't setup yet.</param>
        /// <returns></returns>
        public static bool IsAllowed(Permission permission, bool checkAnyway = false) => IsAllowedClient(permission, checkAnyway);

        private static readonly Dictionary<Permission, bool> allowedPerms = new();
        private static bool staffOnly = false;
        /// <summary>
        /// Private function that handles client side permission requests.
        /// </summary>
        /// <param name="permission"></param>
        /// <returns></returns>
        private static bool IsAllowedClient(Permission permission, bool checkAnyway)
        {
            if (ArePermissionsSetup || checkAnyway)
            {
                var staffPermissionAllowed = (
                    Permissions.ContainsKey(Permission.Staff) && Permissions[Permission.Staff]
                ) || (
                    Permissions.ContainsKey(Permission.Everything) && Permissions[Permission.Everything]
                );
                // Return false immediately if the staff only convar is set and the user is not a staff member.
                if (staffOnly && !staffPermissionAllowed)
                {
                    return false;
                }

                if (allowedPerms.ContainsKey(permission) && allowedPerms[permission])
                {
                    return true;
                }
                else if (!allowedPerms.ContainsKey(permission))
                {
                    allowedPerms[permission] = false;
                }

                // Get a list of all permissions that are (parents) of the current permission, including the current permission.
                var permissionsToCheck = GetPermissionAndParentPermissions(permission);

                // Check if any of those permissions is allowed, if so, return true.
                if (permissionsToCheck.Any(p => Permissions.ContainsKey(p) && Permissions[p]))
                {
                    allowedPerms[permission] = true;
                    return true;
                }
            }
            return false;
        }
#endif
#if SERVER
        /// <summary>
        /// Checks if the player is allowed that specific permission.
        /// </summary>
        /// <param name="permission"></param>
        /// <param name="source"></param>
        /// <returns></returns>
        private static bool IsAllowedServer(Permission permission, Player source)
        {
            if (source == null)
            {
                return false;
            }

            return IsAllowedServer(permission, source.Handle);
        }

        /// <summary>
        /// Checks if the player is allowed that specific permission.
        /// </summary>
        /// <param name="permission"></param>
        /// <param name="playerHandle"></param>
        /// <returns></returns>
        private static bool IsAllowedServer(Permission permission, string playerHandle)
        {
            if (!DoesPlayerExist(playerHandle))
            {
                return false;
            }

            // Mirror what the client was told in SetPermissionsForPlayer, so a menu option the client
            // shows is never rejected (and auto-banned) by the server, and vice versa.
            if (!ConfigManager.GetSettingsBool(ConfigManager.Setting.vmenu_use_permissions))
            {
                return !permissionsDeniedWhenIgnored.Contains(permission);
            }

            if (ConfigManager.GetSettingsBool(ConfigManager.Setting.vmenu_menu_staff_only)
                && !IsAceAllowedExact(playerHandle, Permission.Staff)
                && !IsAceAllowedExact(playerHandle, Permission.Everything))
            {
                return false;
            }

            // Same parent resolution as the client: vMenu.Everything and the menu's .All permission
            // both grant the specific one.
            foreach (var p in GetPermissionAndParentPermissions(permission))
            {
                if (IsAceAllowedExact(playerHandle, p))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The raw ACE check for a single permission, without parent permissions or convars.
        /// </summary>
        private static bool IsAceAllowedExact(string playerHandle, Permission permission)
        {
            return IsPlayerAceAllowed(playerHandle, GetAceName(permission));
        }

        /// <summary>
        /// Permissions that are never granted when vmenu_use_permissions is false.
        /// </summary>
        private static readonly HashSet<Permission> permissionsDeniedWhenIgnored = new()
        {
            Permission.Everything,
            Permission.OPAll,
            Permission.OPKick,
            Permission.OPKill,
            Permission.OPPermBan,
            Permission.OPTempBan,
            Permission.OPUnban,
            Permission.OPIdentifiers,
            Permission.OPViewBannedPlayers,
            Permission.SMMenu,
            Permission.SMAll,
            Permission.SMAnnounce,
            Permission.SMFreeze,
            Permission.SMClearVehicles,
            Permission.SMRefreshPermissions,
            Permission.SMManagePresets,
        };
#endif

        private static readonly Dictionary<Permission, List<Permission>> parentPermissions = new();

        /// <summary>
        /// Permissions that only vMenu.Everything (or the permission itself) grants, not the menu's .All.
        /// </summary>
        private static readonly HashSet<Permission> permissionsNotGrantedByAll = new()
        {
            Permission.VSBypassRateLimit,
        };

        /// <summary>
        /// Gets the current permission and all parent permissions.
        /// </summary>
        /// <param name="permission"></param>
        /// <returns></returns>
        public static List<Permission> GetPermissionAndParentPermissions(Permission permission)
        {
            if (parentPermissions.ContainsKey(permission))
            {
                return parentPermissions[permission];
            }
            else
            {
                var list = new List<Permission>() { Permission.Everything, permission };
                var permStr = permission.ToString();

                // if the first 2 characters are both uppercase
                if (permStr.Substring(0, 2).ToUpper() == permStr.Substring(0, 2))
                {
                    // Exemptions are not handed out by a menu's .All permission, which servers commonly give everyone.
                    if (permStr.Substring(2) is not ("All" or "Menu") && !permissionsNotGrantedByAll.Contains(permission))
                    {
                        list.AddRange(Enum.GetValues(typeof(Permission)).Cast<Permission>().Where(a => a.ToString() == permStr.Substring(0, 2) + "All"));
                    }
                }
                //else // it's one of the .Everything, .DontKickMe, DontBanMe, NoClip, Staff, etc perms that are not menu specific.
                //{
                //    // do nothing
                //}
                parentPermissions[permission] = list;
                return list;
            }
        }

#if SERVER
        /// <summary>
        /// Sets the permissions for a specific player (checks server side, sends event to client side).
        /// </summary>
        /// <param name="player"></param>
        /// <returns>Whether the player lost a permission they were sent earlier.</returns>
        public static bool SetPermissionsForPlayer([FromSource] Player player)
        {
            if (player == null)
            {
                return false;
            }

            var perms = new Dictionary<Permission, bool>();

            if (!ConfigManager.GetSettingsBool(ConfigManager.Setting.vmenu_use_permissions))
            {
                foreach (var p in Enum.GetValues(typeof(Permission)))
                {
                    var permission = (Permission)p;
                    if (!permissionsDeniedWhenIgnored.Contains(permission))
                    {
                        perms.Add(permission, true);
                    }
                }
            }
            else
            {
                // Send the raw ACE result for each permission; the client applies the parent permissions
                // and the staff-only convar itself (see IsAllowedClient).
                // Since the client resolves parents, a permission whose parent (vMenu.Everything or the
                // menu's .All, per GetPermissionAndParentPermissions) is already granted needs no ACE
                // lookup of its own and is left out. vMenu.Everything alone therefore grants everything.
                if (IsAceAllowedExact(player.Handle, Permission.Everything))
                {
                    perms.Add(Permission.Everything, true);
                }
                else
                {
                    perms.Add(Permission.Everything, false);
                    // .All permissions come before their menu's other permissions in the enum, so they are
                    // already known when the children are reached. Out of order would only cost lookups.
                    foreach (var p in Enum.GetValues(typeof(Permission)))
                    {
                        var permission = (Permission)p;
                        if (perms.ContainsKey(permission))
                        {
                            continue;
                        }

                        var grantedByParent = false;
                        foreach (var parent in GetPermissionAndParentPermissions(permission))
                        {
                            if (parent != permission && perms.TryGetValue(parent, out var parentAllowed) && parentAllowed)
                            {
                                grantedByParent = true;
                                break;
                            }
                        }

                        if (!grantedByParent)
                        {
                            perms.Add(permission, IsAceAllowedExact(player.Handle, permission));
                        }
                    }
                }
            }

            // Send the permissions to the client.
            player.TriggerEvent("vMenu:SetPermissions", Newtonsoft.Json.JsonConvert.SerializeObject(perms));

            // Also tell the client to do the config setup. That makes the client request its
            // addon payload, which carries the teleport locations and blips with it.
            player.TriggerEvent("vMenu:SetConfigOptions");

            var lostPermission = sentPermissions.TryGetValue(player.Handle, out var earlier) && earlier.Any(p => !IsAllowed(p, player));
            sentPermissions[player.Handle] = perms.Where(p => p.Value).Select(p => p.Key).ToList();
            return lostPermission;
        }

        /// <summary>What each player was last told they may do, by server id.</summary>
        private static readonly Dictionary<string, List<Permission>> sentPermissions = new();

        public static void ForgetPlayer(string playerHandle) => sentPermissions.Remove(playerHandle);
#endif
#if CLIENT
        /// <summary>
        /// Sets the permission (client side event handler).
        /// </summary>
        /// <param name="permissions"></param>
        public static void SetPermissions(string permissions)
        {
            Permissions = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<Permission, bool>>(permissions);
            // Results cached under the previous permission set must not survive a permission refresh.
            allowedPerms.Clear();
            // Read once here instead of on every IsAllowed call; tick handlers call IsAllowed many times a frame.
            staffOnly = ConfigManager.GetSettingsBool(ConfigManager.Setting.vmenu_menu_staff_only);
            // if debug logging.
            if (GetResourceMetadata(GetCurrentResourceName(), "client_debug_mode", 0) == "true")
            {
                Debug.WriteLine("[vMenu] [Permissions] " + Newtonsoft.Json.JsonConvert.SerializeObject(Permissions, Newtonsoft.Json.Formatting.None));
            }
        }
#endif
#if SERVER
        /// <summary>
        /// Gets the full permission ace name for the specific <see cref="Permission"/> enum.
        /// </summary>
        /// <param name="permission"></param>
        /// <returns></returns>
        private static string GetAceName(Permission permission)
        {
            var name = permission.ToString();

            var prefix = "vMenu.";

            switch (name.Substring(0, 2))
            {
                case "OP":
                    prefix += "OnlinePlayers";
                    break;
                case "PO":
                    prefix += "PlayerOptions";
                    break;
                case "VO":
                    prefix += "VehicleOptions";
                    break;
                case "VS":
                    prefix += "VehicleSpawner";
                    break;
                case "SV":
                    prefix += "SavedVehicles";
                    break;
                case "PV":
                    prefix += "PersonalVehicle";
                    break;
                case "PA":
                    prefix += "PlayerAppearance";
                    break;
                case "TO":
                    prefix += "TimeOptions";
                    break;
                case "WO":
                    prefix += "WeatherOptions";
                    break;
                case "WP":
                    prefix += "WeaponOptions";
                    break;
                case "WL":
                    prefix += "WeaponLoadouts";
                    break;
                case "SM":
                    prefix += "StaffMenu";
                    break;
                case "PS":
                    prefix += "PropSets";
                    break;
                case "MS":
                    prefix += "MiscSettings";
                    break;
                default:
                    return prefix + name;
            }

            return prefix + "." + name.Substring(2);
        }
#endif
    }
}
