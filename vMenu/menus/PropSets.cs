using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using CitizenFX.Core;

using MenuAPI;

using Newtonsoft.Json;

using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;
using static vMenuShared.ConfigManager;
using static vMenuShared.PermissionsManager;

namespace vMenuClient.menus
{
    /// <summary>
    /// World Options > Prop Sets: place props, and save them as a set to put down again later. Sets are saved on the
    /// player's own computer.
    /// </summary>
    public class PropSets
    {
        private const string KvpKey = "vmenu_prop_sets";
        /// <summary>Read by vMenuServer/PropSets.cs to clean up when the player leaves.</summary>
        private const string OwnerStateKey = "vMenu:propOwner";
        private const int DefaultLimit = 50;
        private const int MaxSets = 50;
        private const int MaxNameLength = 30;
        // Further away than this, OneSync would remove the props again right after they are made.
        private const float MaxSpawnDistance = 200f;

        public class PropInfo
        {
            public uint Model { get; set; }
            public float X { get; set; }
            public float Y { get; set; }
            public float Z { get; set; }
            public float Pitch { get; set; }
            public float Roll { get; set; }
            public float Yaw { get; set; }
        }

        public class PropSet
        {
            public string Name { get; set; }
            /// <summary>Where the player stood and looked when saving, so the set can be put around them elsewhere.</summary>
            public float X { get; set; }
            public float Y { get; set; }
            public float Z { get; set; }
            public float Heading { get; set; }
            public List<PropInfo> Props { get; set; }
        }

        private sealed class PlacedProp
        {
            /// <summary>Stays the same when the prop streams out and back in, unlike its handle.</summary>
            public int NetId;
            public PropInfo Info;
        }

        private Menu menu;
        private readonly Menu setsMenu = new("Prop Sets", "Saved Sets");
        private readonly Menu setMenu = new("Prop Sets", "Prop Set");
        private readonly MenuItem deleteAll = new("Delete All My Props", "Delete every prop you placed from this menu.");
        private readonly List<PlacedProp> placed = new();
        private List<PropSet> sets = new();
        private bool setsReadable = true;
        private PropSet selected = null;
        private bool busy = false;

        private static int Limit
        {
            get
            {
                var value = GetSettingsInt(Setting.vmenu_prop_set_limit);
                return value < 0 ? DefaultLimit : value;
            }
        }

        private void CreateMenu()
        {
            menu = new Menu("Prop Sets", "Place And Save Props");
            LoadSets();

            var place = new MenuItem("Place Prop", "Enter the model name of a prop, then aim where it should go. Turn it with the buttons shown at the bottom of the screen.");
            var confirm = new MenuItem("Confirm Position", "Leave the prop where it is now.");
            var confirmAndRepeat = new MenuItem("Confirm And Place Another", "Leave the prop where it is now, and place another one of the same model.");
            var cancel = new MenuItem("Cancel Placement", "Delete the prop you are placing now.");
            var undo = new MenuItem("Delete Last Prop", "Delete the prop you placed last.");
            var save = new MenuItem("Save As Set", "Save every prop you have out now as a set. Using an existing name replaces that set.");
            var savedSets = new MenuItem("Saved Sets", "Put down or delete a set you saved.") { Label = "→→→" };

            if (IsAllowed(Permission.PSPlace))
            {
                menu.AddMenuItem(place);
                menu.AddMenuItem(confirm);
                menu.AddMenuItem(confirmAndRepeat);
                menu.AddMenuItem(cancel);
            }
            menu.AddMenuItem(undo);
            menu.AddMenuItem(deleteAll);
            menu.AddMenuItem(save);
            if (IsAllowed(Permission.PSSpawnSets))
            {
                menu.AddMenuItem(savedSets);
                MenuController.AddSubmenu(menu, setsMenu);
                MenuController.AddSubmenu(setsMenu, setMenu);
                MenuController.BindMenuItem(menu, setsMenu, savedSets);
            }

            menu.OnMenuOpen += (_) => UpdateCount();
            menu.OnItemSelect += async (sender, item, index) =>
            {
                if (item == place)
                {
                    await PlaceProp();
                }
                else if (item == confirm || item == confirmAndRepeat)
                {
                    await ConfirmProp(item == confirmAndRepeat);
                }
                else if (item == cancel)
                {
                    if (IsPlacingProp())
                    {
                        EntitySpawner.CurrentEntity.Delete();
                    }
                    else
                    {
                        Notify.Error("You are not placing a prop.");
                    }
                }
                else if (item == undo)
                {
                    if (placed.Count == 0)
                    {
                        Notify.Error("You have no props out.");
                        return;
                    }
                    Delete(placed[placed.Count - 1]);
                    placed.RemoveAt(placed.Count - 1);
                    UpdateCount();
                }
                else if (item == deleteAll)
                {
                    if (await GetUserConfirmation("Delete All My Props", "Delete every prop you placed?"))
                    {
                        DeleteAll();
                    }
                }
                else if (item == save)
                {
                    await SaveSet();
                }
                else if (item == savedSets)
                {
                    FillSets();
                }
            };

            CreateSetMenus();
        }

        private void CreateSetMenus()
        {
            var original = new MenuItem("Put Down At Original Spot", "Put the props back exactly where they were when you saved them.");
            var here = new MenuItem("Put Down Around Me", "Put the props around you, the same way they stood around you when you saved them.");
            var delete = new MenuItem("Delete Set", "Delete this saved set. Props that are already out stay.");
            setMenu.AddMenuItem(original);
            setMenu.AddMenuItem(here);
            setMenu.AddMenuItem(delete);

            setsMenu.OnItemSelect += (sender, item, index) =>
            {
                if (item.ItemData is PropSet set)
                {
                    selected = set;
                    setMenu.MenuSubtitle = set.Name;
                    setMenu.RefreshIndex();
                }
            };

            setMenu.OnItemSelect += async (sender, item, index) =>
            {
                if (selected == null)
                {
                    return;
                }
                if (item == original)
                {
                    var spot = new Vector3(selected.X, selected.Y, selected.Z);
                    if (Game.PlayerPed.Position.DistanceToSquared(spot) > MaxSpawnDistance * MaxSpawnDistance)
                    {
                        SetNewWaypoint(spot.X, spot.Y);
                        Notify.Error("You are too far away from where this set was saved. A waypoint has been set.");
                        return;
                    }
                    await SpawnProps(selected.Props);
                }
                else if (item == here)
                {
                    var position = Game.PlayerPed.Position;
                    await SpawnProps(selected.Props.Select(p => MoveTo(selected, p, position.X, position.Y, position.Z, Game.PlayerPed.Heading)).ToList());
                }
                else if (item == delete)
                {
                    var set = selected;
                    if (await GetUserConfirmation("Delete Prop Set", $"Delete **{set.Name}**?"))
                    {
                        sets.Remove(set);
                        StoreSets();
                        FillSets();
                        setMenu.GoBack();
                    }
                }
            };
        }

        #region Placing
        /// <summary>
        /// The entity spawner is shared with the developer tools, which can also place peds and vehicles.
        /// </summary>
        private static bool IsPlacingProp()
        {
            var entity = EntitySpawner.CurrentEntity;
            return entity != null && entity.Exists() && IsEntityAnObject(entity.Handle);
        }

        private async Task PlaceProp()
        {
            if (EntitySpawner.CurrentEntity != null || EntitySpawner.Active)
            {
                Notify.Error("You are already placing something. Confirm or cancel that first.");
                return;
            }
            if (!HasRoomFor(1))
            {
                return;
            }
            var name = (await GetUserInput("Prop model name (for example prop_barrier_work05)", 60))?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                return;
            }
            var model = Game.GenerateHashASCII(name);
            if (!IsProp(model))
            {
                Notify.Error($"There is no prop called {name}.");
                return;
            }
            await EntitySpawner.SpawnEntity(model, Game.PlayerPed.Position);
        }

        private static bool IsProp(uint model) => IsModelInCdimage(model) && IsModelValid(model) && !IsModelAPed(model) && !IsModelAVehicle(model);

        private async Task ConfirmProp(bool another)
        {
            if (busy)
            {
                return;
            }
            if (!IsPlacingProp())
            {
                Notify.Error("You are not placing a prop.");
                return;
            }
            busy = true;
            try
            {
                var handle = EntitySpawner.CurrentEntity.Handle;
                var position = GetEntityCoords(handle, false);
                var rotation = GetEntityRotation(handle, 2);
                var info = new PropInfo
                {
                    Model = (uint)GetEntityModel(handle),
                    X = position.X, Y = position.Y, Z = position.Z,
                    Pitch = rotation.X, Roll = rotation.Y, Yaw = rotation.Z
                };
                Track(handle, info);
                EntitySpawner.FinishPlacement(another && HasRoomFor(1));

                // The spawner lets go of the prop on its next frame, only then can it be fixed in place.
                await BaseScript.Delay(50);
                if (DoesEntityExist(handle))
                {
                    Fix(handle, info);
                }
            }
            finally
            {
                busy = false;
            }
        }

        private bool HasRoomFor(int count)
        {
            if (placed.Count + count <= Limit)
            {
                return true;
            }
            Notify.Error($"You can have at most {Limit} props out, and you have {placed.Count}.");
            return false;
        }

        private void Track(int handle, PropInfo info)
        {
            Entity.FromHandle(handle)?.State.Set(OwnerStateKey, Game.Player.ServerId, true);
            placed.Add(new PlacedProp { NetId = NetworkGetNetworkIdFromEntity(handle), Info = info });
            UpdateCount();
        }

        private static void Fix(int handle, PropInfo info)
        {
            SetEntityCoordsNoOffset(handle, info.X, info.Y, info.Z, false, false, false);
            SetEntityRotation(handle, info.Pitch, info.Roll, info.Yaw, 2, true);
            FreezeEntityPosition(handle, true);
        }

        private void UpdateCount() => deleteAll.Label = $"{placed.Count}/{Limit}";
        #endregion

        #region Deleting
        private static void Delete(PlacedProp prop)
        {
            var handle = NetworkDoesEntityExistWithNetworkId(prop.NetId) ? NetworkGetEntityFromNetworkId(prop.NetId) : 0;
            if (handle != 0 && DoesEntityExist(handle) && IsEntityAnObject(handle) && (uint)GetEntityModel(handle) == prop.Info.Model)
            {
                SetEntityAsMissionEntity(handle, true, true);
                DeleteObject(ref handle);
            }
            else
            {
                // Too far away to exist on this client, so the server deletes it.
                BaseScript.TriggerServerEvent("vMenu:PropSets:Delete", prop.NetId);
            }
        }

        internal void DeleteAll()
        {
            placed.Clear();
            UpdateCount();
            // The server also reaches the ones that are too far away to exist on this client.
            BaseScript.TriggerServerEvent("vMenu:PropSets:DeleteMine");
        }
        #endregion

        #region Sets
        private void LoadSets()
        {
            try
            {
                var json = GetResourceKvpString(KvpKey);
                sets = string.IsNullOrEmpty(json) ? new List<PropSet>() : JsonConvert.DeserializeObject<List<PropSet>>(json) ?? new List<PropSet>();
                sets.RemoveAll(s => s == null || string.IsNullOrEmpty(s.Name) || s.Props == null);
            }
            catch (Exception e)
            {
                // Saving now would overwrite sets that might still be recoverable.
                setsReadable = false;
                Debug.WriteLine($"[vMenu] Could not read the saved prop sets: {e.Message}");
            }
        }

        private void StoreSets() => SetResourceKvp(KvpKey, JsonConvert.SerializeObject(sets));

        private async Task SaveSet()
        {
            if (!setsReadable)
            {
                Notify.Error("Your saved prop sets could not be read, so nothing can be saved. See the F8 console.");
                return;
            }
            if (placed.Count == 0)
            {
                Notify.Error("Place some props first.");
                return;
            }
            var name = (await GetUserInput("Name of this prop set", MaxNameLength))?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                return;
            }
            var existing = sets.Find(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing == null && sets.Count >= MaxSets)
            {
                Notify.Error($"You can save at most {MaxSets} prop sets.");
                return;
            }
            if (existing != null && !await GetUserConfirmation("Replace Prop Set", $"You already have a set called **{existing.Name}**. Replace it?"))
            {
                return;
            }

            var position = Game.PlayerPed.Position;
            sets.Remove(existing);
            sets.Add(new PropSet
            {
                Name = name,
                X = position.X, Y = position.Y, Z = position.Z,
                Heading = Game.PlayerPed.Heading,
                Props = placed.Select(p => p.Info).ToList()
            });
            StoreSets();
            Notify.Success($"Saved {placed.Count} props as {name}.");
        }

        private void FillSets()
        {
            setsMenu.ClearMenuItems();
            foreach (var set in sets.OrderBy(s => s.Name))
            {
                var item = new MenuItem(set.Name, "Put down or delete this set.") { Label = $"{set.Props.Count} props →→→", ItemData = set };
                setsMenu.AddMenuItem(item);
                MenuController.BindMenuItem(setsMenu, setMenu, item);
            }
            if (setsMenu.Size == 0)
            {
                setsMenu.AddMenuItem(new MenuItem("No Saved Sets", "Place some props and use Save As Set.") { Enabled = false });
            }
            setsMenu.RefreshIndex();
        }

        /// <summary>
        /// Turns and moves a prop so it stands to the player as it did when the set was saved.
        /// </summary>
        private static PropInfo MoveTo(PropSet set, PropInfo prop, float x, float y, float z, float heading)
        {
            var turn = heading - set.Heading;
            var radians = turn * Math.PI / 180d;
            var offsetX = prop.X - set.X;
            var offsetY = prop.Y - set.Y;
            return new PropInfo
            {
                Model = prop.Model,
                X = x + (float)((offsetX * Math.Cos(radians)) - (offsetY * Math.Sin(radians))),
                Y = y + (float)((offsetX * Math.Sin(radians)) + (offsetY * Math.Cos(radians))),
                Z = z + (prop.Z - set.Z),
                Pitch = prop.Pitch,
                Roll = prop.Roll,
                Yaw = (prop.Yaw + turn) % 360f
            };
        }

        private async Task SpawnProps(List<PropInfo> props)
        {
            if (busy || !HasRoomFor(props.Count))
            {
                return;
            }
            busy = true;
            try
            {
                var failed = 0;
                foreach (var prop in props)
                {
                    if (!IsProp(prop.Model) || !await LoadModel(prop.Model))
                    {
                        failed++;
                        continue;
                    }
                    var handle = CreateObjectNoOffset(prop.Model, prop.X, prop.Y, prop.Z, true, true, false);
                    SetModelAsNoLongerNeeded(prop.Model);
                    if (handle == 0 || !DoesEntityExist(handle))
                    {
                        failed++;
                        continue;
                    }
                    SetEntityAsMissionEntity(handle, true, true);
                    Fix(handle, prop);
                    Track(handle, prop);
                }

                if (failed == 0)
                {
                    Notify.Success($"Put down {props.Count} props.");
                }
                else
                {
                    Notify.Error($"{failed} of {props.Count} props could not be made. The model may not exist on this server.");
                }
            }
            finally
            {
                busy = false;
            }
        }

        private static async Task<bool> LoadModel(uint model)
        {
            RequestModel(model);
            var started = GetGameTimer();
            while (!HasModelLoaded(model))
            {
                if (GetGameTimer() - started > 5000)
                {
                    SetModelAsNoLongerNeeded(model);
                    return false;
                }
                await BaseScript.Delay(0);
            }
            return true;
        }
        #endregion

        public Menu GetMenu()
        {
            if (menu == null)
            {
                CreateMenu();
            }
            return menu;
        }
    }

    public class PropSetEvents : BaseScript
    {
        [EventHandler("onClientResourceStop")]
        internal void OnStop(string resource)
        {
            if (resource == GetCurrentResourceName())
            {
                MainMenu.PropSetsMenu?.DeleteAll();
            }
        }
    }
}
