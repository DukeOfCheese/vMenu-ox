using System;
using System.Collections.Generic;
using System.Linq;

using CitizenFX.Core;

using MenuAPI;

using Newtonsoft.Json;

using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;
using static vMenuShared.PermissionsManager;

namespace vMenuClient.menus
{
    /// <summary>
    /// "Server Outfits": uniforms that staff publish for everyone (see vMenuServer/OutfitPresets.cs).
    /// </summary>
    public class OutfitPresets
    {
#pragma warning disable CS0649 // Set by the JSON deserializer.
        private sealed class Preset
        {
            public string id;
            public string category;
            public string name;
            public bool male;
        }
#pragma warning restore CS0649

        private Menu menu;
        private readonly Menu categoryMenu = new("Server Outfits", "Outfits");
        private readonly MenuItem saveOutfit = new("Save Current Outfit", "Publish the clothes you are wearing now as a server outfit. Using an existing category and name replaces that outfit.");
        private readonly MenuCheckboxItem deleteMode = new("Delete Mode", "While this is on, selecting an outfit deletes it for everyone instead of putting it on.", false);
        private List<Preset> presets = new();
        private string openCategory = null;

        private void CreateMenu()
        {
            menu = new Menu("Server Outfits", "Categories");
            MenuController.AddSubmenu(menu, categoryMenu);
            Rebuild();

            menu.OnMenuOpen += (_) => BaseScript.TriggerServerEvent("vMenu:OutfitPresets:Request");

            menu.OnItemSelect += async (sender, item, index) =>
            {
                if (item == saveOutfit)
                {
                    if (!IsAllowed(Permission.SMManagePresets))
                    {
                        Notify.Error("You no longer have permission to do this.");
                        return;
                    }
                    if (!TryGetGender(out var male))
                    {
                        Notify.Error("You need to be a multiplayer (freemode) character to save a server outfit.");
                        return;
                    }
                    var category = await GetUserInput("Category (for example Police)", openCategory, 40);
                    if (string.IsNullOrWhiteSpace(category))
                    {
                        return;
                    }
                    var name = await GetUserInput("Outfit name", 40);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        return;
                    }
                    BaseScript.TriggerServerEvent("vMenu:OutfitPresets:Save", category, name, male, MpPedCustomization.GetCurrentOutfitJson());
                }
                else if (item.ItemData is string category)
                {
                    openCategory = category;
                    FillCategory();
                }
            };

            categoryMenu.OnItemSelect += async (sender, item, index) =>
            {
                if (item.ItemData is not Preset preset)
                {
                    return;
                }
                if (deleteMode.Checked && IsAllowed(Permission.SMManagePresets))
                {
                    if (await GetUserConfirmation("Delete Server Outfit", $"Delete **{preset.name}** for everyone?"))
                    {
                        BaseScript.TriggerServerEvent("vMenu:OutfitPresets:Delete", preset.id);
                    }
                    return;
                }
                BaseScript.TriggerServerEvent("vMenu:OutfitPresets:Wear", preset.id);
            };
        }

        /// <summary>
        /// Whether the player is a freemode ped, and which one.
        /// </summary>
        private static bool TryGetGender(out bool male)
        {
            var model = (uint)GetEntityModel(Game.PlayerPed.Handle);
            male = model == Game.GenerateHashASCII("mp_m_freemode_01");
            return male || model == Game.GenerateHashASCII("mp_f_freemode_01");
        }

        /// <summary>
        /// Clothing numbers mean something else on the other freemode ped, so only outfits for the current one are shown.
        /// </summary>
        private IEnumerable<Preset> Wearable() => TryGetGender(out var male) ? presets.Where(p => p.male == male) : Enumerable.Empty<Preset>();

        internal void SetPresets(string json)
        {
            presets = JsonConvert.DeserializeObject<List<Preset>>(json) ?? new List<Preset>();
            Rebuild();
            if (openCategory != null)
            {
                FillCategory();
            }
        }

        private void Rebuild()
        {
            var index = menu.CurrentIndex;
            menu.ClearMenuItems();
            if (IsAllowed(Permission.SMManagePresets))
            {
                menu.AddMenuItem(saveOutfit);
                menu.AddMenuItem(deleteMode);
            }

            foreach (var category in Wearable().GroupBy(p => p.category).OrderBy(g => g.Key))
            {
                var item = new MenuItem(category.Key) { ItemData = category.Key, Label = $"({category.Count()}) →→→" };
                menu.AddMenuItem(item);
                MenuController.BindMenuItem(menu, categoryMenu, item);
            }

            if (menu.Size == 0)
            {
                menu.AddMenuItem(new MenuItem("No Outfits", TryGetGender(out _)
                    ? "There are no server outfits for your character that you can use."
                    : "Server outfits only fit multiplayer (freemode) characters. Spawn one in MP Ped Customization first.")
                { Enabled = false });
            }
            menu.RefreshIndex(Math.Max(0, Math.Min(index, menu.Size - 1)));
        }

        private void FillCategory()
        {
            var index = categoryMenu.CurrentIndex;
            var changed = categoryMenu.MenuSubtitle != openCategory;
            categoryMenu.MenuSubtitle = openCategory;
            categoryMenu.ClearMenuItems();
            foreach (var preset in Wearable().Where(p => p.category == openCategory).OrderBy(p => p.name))
            {
                categoryMenu.AddMenuItem(new MenuItem(preset.name, "Put this outfit on. It isn't saved to your character.") { ItemData = preset });
            }
            if (categoryMenu.Size == 0)
            {
                categoryMenu.AddMenuItem(new MenuItem("No Outfits", "There is nothing left in this category.") { Enabled = false });
            }
            categoryMenu.RefreshIndex(changed ? 0 : Math.Max(0, Math.Min(index, categoryMenu.Size - 1)));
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

    public class OutfitPresetEvents : BaseScript
    {
        [EventHandler("vMenu:OutfitPresets:List")]
        internal void List(string json) => MainMenu.OutfitPresetsMenu?.SetPresets(json);

        /// <summary>
        /// Staff chose who may wear this outfit, so its EUP clothing doesn't also need the EUP permission.
        /// </summary>
        [EventHandler("vMenu:OutfitPresets:Apply")]
        internal void Apply(string name, string outfit)
        {
            var error = MpPedCustomization.ApplySharedOutfit(outfit, ignoreEupLimit: true);
            if (string.IsNullOrEmpty(error))
            {
                Notify.Success($"You are now wearing {name}.");
            }
            else
            {
                Notify.Error(error);
            }
        }
    }
}
