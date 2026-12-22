using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using CitizenFX.Core;

using Newtonsoft.Json;

using vMenuShared;

using static CitizenFX.Core.Native.API;

namespace vMenuServer
{
    /// <summary>
    /// The server side of the Staff Menu: freezing players, clearing empty vehicles and sending announcements.
    /// Refreshing permissions is in MainServer, next to the rest of the permission setup.
    /// </summary>
    public class StaffMenu : BaseScript
    {
        private const int MaxAnnouncementLength = 500;

        private static readonly HashSet<string> frozen = new HashSet<string>();

        /// <summary>
        /// Checks the permission like every other vMenu action: without it, the event can only have been faked.
        /// </summary>
        internal static bool IsStaffAllowed(Player source, PermissionsManager.Permission permission)
        {
            if (PermissionsManager.IsAllowed(permission, source))
            {
                return true;
            }
            BanManager.BanCheater(source, permission.ToString());
            return false;
        }

        [EventHandler("vMenu:Staff:RequestFrozen")]
        internal void RequestFrozen([FromSource] Player source)
        {
            // Only a list, so someone who just lost the permission is ignored instead of flagged.
            if (PermissionsManager.IsAllowed(PermissionsManager.Permission.SMFreeze, source))
            {
                source.TriggerEvent("vMenu:Staff:FrozenList", JsonConvert.SerializeObject(frozen.Select(int.Parse)));
            }
        }

        [EventHandler("vMenu:Staff:Freeze")]
        internal void Freeze([FromSource] Player source, int target, bool freeze)
        {
            if (!IsStaffAllowed(source, PermissionsManager.Permission.SMFreeze))
            {
                return;
            }
            // Every refusal sends the list again, because the checkbox on the client has already changed.
            if (MainServer.RateLimiter.IsOnlinePlayerActionLimited(source))
            {
                RequestFrozen(source);
                return;
            }

            var handle = target.ToString();
            var player = target > 0 && DoesPlayerExist(handle) ? Players[target] : null;
            if (player == null)
            {
                source.TriggerEvent("vMenu:Notify", "That player could not be found. Did they already leave?");
                RequestFrozen(source);
                return;
            }
            if (freeze && player.Handle != source.Handle && PermissionsManager.IsAllowed(PermissionsManager.Permission.DontKickMe, player))
            {
                source.TriggerEvent("vMenu:Notify", "Sorry, this player can ~r~not ~w~be frozen.");
                RequestFrozen(source);
                return;
            }

            if (freeze ? frozen.Add(handle) : frozen.Remove(handle))
            {
                player.TriggerEvent("vMenu:Staff:SetFrozen", freeze);
                ServerLog.Staff(freeze ? "Froze a player" : "Unfroze a player", source, player);
            }
            source.TriggerEvent("vMenu:Notify", $"<C>{player.Name}</C>~s~ is now {(freeze ? "frozen" : "free to move")}.");
            RequestFrozen(source);
        }

        [EventHandler("playerDropped")]
        internal void OnPlayerDropped([FromSource] Player source, string reason)
        {
            if (source != null)
            {
                frozen.Remove(source.Handle);
            }
        }

        /// <summary>
        /// Deletes every vehicle a script or player spawned that has nobody in it and isn't being towed or carried.
        /// </summary>
        [EventHandler("vMenu:Staff:ClearVehicles")]
        internal void ClearVehicles([FromSource] Player source)
        {
            if (!IsStaffAllowed(source, PermissionsManager.Permission.SMClearVehicles) || MainServer.RateLimiter.IsLimited(source, "ClearVehicles", 5000))
            {
                return;
            }

            // Boxed as object so the call doesn't go through the dynamic binder.
            object handles = GetAllVehicles();
            var deleted = 0;
            foreach (var entry in (handles as IEnumerable ?? new object[0]).Cast<object>().ToList())
            {
                var vehicle = Convert.ToInt32(entry);
                // 7 is a vehicle made by a script; traffic and parked cars are left to the game. Trailers are kept,
                // because the server can't tell whether someone is pulling them.
                if (!DoesEntityExist(vehicle) || GetEntityPopulationType(vehicle) != 7 || GetVehicleType(vehicle) == "trailer" || GetEntityAttachedTo(vehicle) != 0 || IsOccupied(vehicle))
                {
                    continue;
                }
                DeleteEntity(vehicle);
                deleted++;
            }

            source.TriggerEvent("vMenu:Notify", $"Removed {deleted} empty vehicle(s).");
            ServerLog.Staff("Cleared empty vehicles", source, details: $"{deleted} removed");
        }

        private static bool IsOccupied(int vehicle)
        {
            for (var seat = -1; seat < 15; seat++)
            {
                if (GetPedInVehicleSeat(vehicle, seat) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        [EventHandler("vMenu:Staff:Announce")]
        internal void Announce([FromSource] Player source, string text)
        {
            if (!IsStaffAllowed(source, PermissionsManager.Permission.SMAnnounce) || MainServer.RateLimiter.IsLimited(source, "Announce", 3000))
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(text) || text.Length > MaxAnnouncementLength)
            {
                source.TriggerEvent("vMenu:Notify", $"~r~An announcement needs between 1 and {MaxAnnouncementLength} characters.");
                return;
            }

            TriggerEvent("vMenu:Internal:Announce", text);
            ServerLog.Staff("Sent an announcement", source, details: text);
        }
    }
}
