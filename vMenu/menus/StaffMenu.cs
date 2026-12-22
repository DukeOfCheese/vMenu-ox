using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CitizenFX.Core;

using MenuAPI;

using Newtonsoft.Json;

using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;
using static vMenuShared.PermissionsManager;

namespace vMenuClient.menus
{
    public class StaffMenu
    {
        private Menu menu;
        private readonly Menu freezeMenu = new(Game.Player.Name, "Freeze Players");
        private HashSet<int> frozenPlayers = new();

        private void CreateMenu()
        {
            menu = new Menu(Game.Player.Name, "Staff Menu");

            var announce = new MenuItem("Send Announcement", "Show a message to everyone on the server.");
            var freeze = new MenuItem("Freeze Players", "Stop a player from moving, or let them move again.") { Label = "→→→" };
            var clearVehicles = new MenuItem("Clear Empty Vehicles", "Delete every spawned vehicle on the server that has nobody in it. Traffic and trailers are left alone.");
            var refreshPermissions = new MenuItem("Refresh Permissions", "Give everyone online their current permissions, after you changed them on the server. Menus that were hidden before only appear once a player rejoins.");

            if (IsAllowed(Permission.SMAnnounce))
            {
                menu.AddMenuItem(announce);
            }
            if (IsAllowed(Permission.SMFreeze))
            {
                menu.AddMenuItem(freeze);
                MenuController.AddSubmenu(menu, freezeMenu);
                MenuController.BindMenuItem(menu, freezeMenu, freeze);
            }
            if (IsAllowed(Permission.SMClearVehicles))
            {
                menu.AddMenuItem(clearVehicles);
            }
            if (IsAllowed(Permission.SMRefreshPermissions))
            {
                menu.AddMenuItem(refreshPermissions);
            }

            menu.OnItemSelect += async (sender, item, index) =>
            {
                // The menu stays after a permission is taken away, and the server flags events sent without it.
                var needed = item == announce ? Permission.SMAnnounce
                    : item == freeze ? Permission.SMFreeze
                    : item == clearVehicles ? Permission.SMClearVehicles
                    : Permission.SMRefreshPermissions;
                if (!IsAllowed(needed))
                {
                    Notify.Error("You no longer have permission to do this.");
                    return;
                }

                if (item == announce)
                {
                    var text = await GetUserInput("Announcement", 500);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        BaseScript.TriggerServerEvent("vMenu:Staff:Announce", text);
                    }
                }
                else if (item == freeze)
                {
                    await RefreshPlayers();
                }
                else if (item == clearVehicles)
                {
                    if (await GetUserConfirmation("Clear Empty Vehicles", "This deletes every empty spawned vehicle on the server, including personal vehicles players have parked. Continue?"))
                    {
                        BaseScript.TriggerServerEvent("vMenu:Staff:ClearVehicles");
                    }
                }
                else if (item == refreshPermissions)
                {
                    BaseScript.TriggerServerEvent("vMenu:Staff:RefreshPermissions");
                }
            };

            freezeMenu.OnCheckboxChange += (sender, item, index, isChecked) =>
            {
                if (!IsAllowed(Permission.SMFreeze))
                {
                    item.Checked = !isChecked;
                    Notify.Error("You no longer have permission to do this.");
                }
                else if (item.ItemData is int serverId)
                {
                    BaseScript.TriggerServerEvent("vMenu:Staff:Freeze", serverId, isChecked);
                }
            };
        }

        private async Task RefreshPlayers()
        {
            BaseScript.TriggerServerEvent("vMenu:Staff:RequestFrozen");
            MainMenu.PlayersList.RequestPlayerList();
            await MainMenu.PlayersList.WaitRequested();

            freezeMenu.ClearMenuItems();
            foreach (var player in MainMenu.PlayersList.OrderBy(p => p.Name))
            {
                freezeMenu.AddMenuItem(new MenuCheckboxItem(GetSafePlayerName(player.Name), $"Freeze or unfreeze this player. Server ID: {player.ServerId}.", frozenPlayers.Contains(player.ServerId))
                {
                    ItemData = player.ServerId
                });
            }
            freezeMenu.RefreshIndex();
        }

        /// <summary>
        /// The server's list of frozen players, sent when the list is opened and after every change.
        /// </summary>
        internal void SetFrozenPlayers(string json)
        {
            frozenPlayers = new HashSet<int>(JsonConvert.DeserializeObject<List<int>>(json) ?? new List<int>());
            foreach (var item in freezeMenu.GetMenuItems())
            {
                if (item is MenuCheckboxItem checkbox && item.ItemData is int serverId)
                {
                    checkbox.Checked = frozenPlayers.Contains(serverId);
                }
            }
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

    /// <summary>
    /// Keeps this player in place while a staff member has them frozen.
    /// </summary>
    public class StaffFreeze : BaseScript
    {
        internal static bool IsFrozen { get; private set; } = false;

        private int frozenEntity = 0;

        [EventHandler("vMenu:Staff:FrozenList")]
        internal void FrozenList(string json) => MainMenu.StaffMenu?.SetFrozenPlayers(json);

        [EventHandler("vMenu:Staff:SetFrozen")]
        internal void SetFrozen(bool frozen)
        {
            if (frozen == IsFrozen)
            {
                return;
            }
            if (frozen && NoClip.IsNoclipActive())
            {
                NoClip.SetNoclipActive(false);
            }
            if (frozen)
            {
                Freecam.Stop();
            }
            IsFrozen = frozen;
            if (frozen)
            {
                Tick += HoldInPlace;
                Notify.Alert("A staff member has frozen you in place.");
            }
            else
            {
                Tick -= HoldInPlace;
                Release();
                Notify.Success("You can move again.");
            }
        }

        private async Task HoldInPlace()
        {
            var ped = Game.PlayerPed.Handle;
            var entity = IsPedInAnyVehicle(ped, false) ? GetVehiclePedIsIn(ped, false) : ped;
            if (entity != frozenEntity)
            {
                Release();
                frozenEntity = entity;
            }
            // Every frame, because other options (vehicle freeze, respawning) can let go of the entity again.
            FreezeEntityPosition(entity, true);
            DisablePlayerFiring(Game.Player.Handle, true);
            await Task.FromResult(0);
        }

        private void Release()
        {
            // The player's own Freeze Player option is only applied once, so it has to survive this.
            var keepFrozen = frozenEntity == Game.PlayerPed.Handle && MainMenu.PlayerOptionsMenu != null && MainMenu.PlayerOptionsMenu.PlayerFrozen;
            if (frozenEntity != 0 && !keepFrozen && DoesEntityExist(frozenEntity))
            {
                FreezeEntityPosition(frozenEntity, false);
            }
            frozenEntity = 0;
        }

        [EventHandler("onClientResourceStop")]
        internal void OnStop(string resource)
        {
            if (resource == GetCurrentResourceName())
            {
                Release();
            }
        }
    }
}
