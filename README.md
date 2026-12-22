# vMenu-ox

A fork of [vMenu](https://github.com/TomGrobbe/vMenu), the FiveM server menu by Tom Grobbe (Vespura), built to work with [ox_lib](https://github.com/overextended/ox_lib). It keeps vMenu's features and permissions and adds ox_lib dialogs and notifications, Lua configuration, per-item addon permissions, share codes and hooks for your own resources.

It is kept in sync by hand with vMenu Legacy (currently v3.9.2) and runs on FiveM Legacy.

[Download](https://github.com/DukeOfCheese/vMenu-ox/releases/latest) · [Upgrade guide](MIGRATION.md) · [Support Discord](https://discord.atlasdevops.com)

![ox_lib colour picker in vMenu-ox](https://github.com/user-attachments/assets/a83d965e-05f0-4125-9e9c-65d7f03c0fd0)

## Contents

- [Requirements](#requirements)
- [Install](#install)
- [Upgrade](#upgrade)
- [Features](#features)
- [Configuration](#configuration)
- [Permissions](#permissions)
- [Share codes](#share-codes)
- [Keys and commands](#keys-and-commands)
- [Developer integrations](#developer-integrations)
- [Building](#building)
- [Support](#support)
- [Credits and license](#credits-and-license)

## Requirements

| Resource | Needed for |
| --- | --- |
| [ox_lib](https://github.com/overextended/ox_lib/releases/latest) | Everything. vMenu-ox won't start without it. |
| [oxmysql](https://github.com/overextended/oxmysql/releases) | [Share codes](#share-codes) only. |

Use an up-to-date FXServer artifact, because the menus are drawn as an NUI page.

## Install

1. Download `vMenu-ox.<version>.zip` from the [latest release](https://github.com/DukeOfCheese/vMenu-ox/releases/latest). Don't use GitHub's "Source code" downloads: they don't contain the compiled DLLs.
2. Extract the `vMenu` folder into your server's `resources` folder. **The folder must be named exactly `vMenu`.**
3. Edit `config/permissions.cfg`: set the options you want and give your staff group its permissions.
4. Add this to your `server.cfg`, in this order:

   ```cfg
   ensure ox_lib
   ensure oxmysql   # only if you use share codes
   exec @vMenu/config/permissions.cfg
   ensure vMenu
   ```

5. Restart the server, join, and press **F1**.

`permissions.cfg` has to run before vMenu starts, or its settings won't apply.

The [`dev-latest`](https://github.com/DukeOfCheese/vMenu-ox/releases/tag/dev-latest) prerelease is a beta build of the `dev` branch. Don't use it on a live server.

## Upgrade

Coming from 3.0.x, follow [MIGRATION.md](MIGRATION.md). In short: back up, **replace the whole folder** instead of copying over it, and copy your settings into the new config files. Don't restore an old `server/integrations.lua`.

Players' saved vehicles, peds, characters and loadouts carry over, and so do bans.

Coming from 3.0.0, also move the contents of `addons.json`, `extras.json` and `locations.json` into the Lua config files. The JSON files are no longer read.

## Features

These are the additions on top of vMenu.

**Interface**
- ox_lib input dialogs, sliders and colour pickers instead of the game's text prompt, so you can paste spawn names and pick colours visually.
- Confirmation dialogs for important actions, such as weather and time changes.
- ox_lib notifications that you can restyle in `config/config_client.lua`.
- Search in the long lists: vehicles, weapons, peds, saved vehicles, loadouts, scenarios and timecycles.
- Optional dark theme.

**Vehicles**
- Live handling editor and engine sound swapping.
- Hex colour picker for paint, paint finish, and custom RGB headlights, tyre smoke and underglow.
- Bulletproof tyres, named vehicle extras, default radio station.
- Spawn cooldown, and a cooldown on opening and closing all doors that stops the flying car exploit.

**Weapons**
- Attachments shown as checkboxes, so you can see what's fitted. Clashing attachments untick each other.
- Live weapon stat editing (limited options).
- Addon weapons with their own attachment menus.

**Characters**
- Tattoos and badges up to 2026, hair tattoos, and your own tattoo packs.
- Extra parent faces, with a separate skin choice for each parent.
- Left Ctrl + Enter on a clothing item to type its ID.

**Players and moderation**
- Overhead names built in Lua, with an optional crew tag for ranks or departments.
- A rate limit on actions aimed at other players (kick, kill, summon, spectate, private messages and so on).
- Permissions checked on the server as well as in the menu.

**World and development tools**
- Blackouts that leave vehicle lights on, smooth time changes, and one setting to turn off NPCs.
- Night and thermal vision with keybinds.
- Copy coordinates as `vector4`, copy a vehicle's model hash, and entities that freeze when you spawn them.

## Configuration

| File | What's in it |
| --- | --- |
| `config/permissions.cfg` | Settings (convars) and permissions |
| `config/config_server.lua` | Addon vehicles, weapons, peds, engine sounds, tattoos and faces; the model whitelist; vehicle extras names |
| `config/locations.lua` | Teleport locations and map blips |
| `config/config_client.lua` | Notification style and share-code commands |

### Common settings

Every setting is explained in `permissions.cfg`. These are the ones people change most:

| Setting | Default | What it does |
| --- | --- | --- |
| `vmenu_menu_toggle_key` | `F1` | Default key to open the menu |
| `vmenu_noclip_toggle_key` | `F2` | Default noclip key |
| `vmenu_theme` | `default` | `custom` turns on the dark theme |
| `vmenu_menu_staff_only` | `false` | Limits the menu to players with `vMenu.Staff` |
| `vmenu_enable_menu_search` | `true` | Search in long lists |
| `vmenu_using_custom_notify` | `true` | Use ox_lib notifications |
| `vmenu_vehicle_spawner_cooldown` | `1000` | Time between vehicle spawns, in milliseconds |
| `vmenu_online_players_action_limit` | `8` | Actions against other players allowed per time window (`0` = no limit) |
| `vmenu_blackout_affect_vehicles` | `false` | Whether blackouts also turn off vehicle lights |
| `vmenu_disable_ai` | `false` | Turns off NPCs |

The two keys are only defaults. FiveM saves each player's binding, so changing the setting doesn't affect players who already have one. They can change it in GTA's settings under Key Bindings → FiveM.

### Addons

List your addon content in `config/config_server.lua`:

```lua
Addons = {
    vehicles = {
        { spawn = 'redeye', label = 'Red Eye' },
    },
    weapons = {
        {
            spawn = 'weapon_mk18md1',
            label = 'MK18MD1',
            components = {
                { spawn = 'COMPONENT_AT_SCOPE_MK18MD', label = 'Scope' },
            },
        },
    },
    peds = {
        { spawn = 'wick2', label = 'Wick', category = 'male' },
    },
}
```

Addons appear in the normal menus next to the base-game content: a vehicle under its class, a weapon under its type, a ped under its category.

Players can also save teleport locations in game. The server stores those separately and never changes `locations.lua`.

## Permissions

vMenu-ox uses vMenu's ACE permissions, listed in `config/permissions.cfg`. The [vMenu documentation](https://docs.vespura.com/vmenu/) explains the basics.

### Addon permissions

Every addon vehicle, weapon, ped and engine sound has its own permission. The server checks it before sending the item, so players who aren't allowed an addon never see it.

| Addon | Permission |
| --- | --- |
| Vehicle | `vMenu.VehicleSpawner.<spawn>` |
| Weapon and its attachments | `vMenu.WeaponOptions.<spawn>` |
| Ped | `vMenu.PlayerAppearance.<spawn>` |
| Engine sound | `vMenu.VehicleOptions.<spawn>` |

```cfg
add_ace group.police "vMenu.VehicleSpawner.redeye" allow   # one addon
add_ace group.admin "vMenu.WeaponOptions" allow            # every weapon, addons included
```

- The `.All` permissions (such as `vMenu.VehicleSpawner.All`) **don't** include addons. The default file gives those to everyone.
- To use a different permission for an addon, set `permission = '...'` on its entry.
- Addon tattoos and faces have no permission of their own. Anyone who can use MP Ped Customization sees them.
- The `eup` option, meant to limit addon clothing to `vMenu.PlayerAppearance.EUP`, has no effect in the release builds yet. It needs your server's base clothing counts filled in in `vMenu/data/EupBaseCounts.cs` and a rebuild.

### Locking base-game models

Add a model to `Config.ModelWhitelist` in `config/config_server.lua` to lock it behind its own permission:

| Kind | Permission |
| --- | --- |
| Vehicle | `vMenu.VehicleSpawner.WhitelistedModels.<model>` |
| Ped | `vMenu.PlayerAppearance.WhitelistedModels.<model>` |
| Weapon | `vMenu.WeaponOptions.WhitelistedModels.<name without weapon_>` |

This applies inside vMenu only. Other resources can still spawn these models.

## Share codes

Players can turn a saved outfit, vehicle or weapon loadout into a short code that others can load. With outfits, the person loading the code keeps their own face, hair and tattoos and only gets the clothes and props.

To set it up:

1. Install and start oxmysql.
2. Run `database.sql` on your database. If you're upgrading, also run the `ALTER TABLE` lines at the top of that file once.
3. Turn on the types you want in `permissions.cfg`:

   ```cfg
   setr vmenu_outfit_codes true
   setr vmenu_vehicle_codes true
   setr vmenu_loadout_codes true
   ```

Codes are checked when loaded, so a loadout code can't give a player a weapon they aren't allowed. Each Discord account can create 25 codes of each type per day. Codes are numbered in order and anyone can load them, so don't treat them as private.

## Keys and commands

| Key or command | What it does |
| --- | --- |
| **F1** | Opens or closes the menu |
| **F2** | Toggles noclip |
| `vMenu:DV` | Deletes the vehicle you're driving, or the empty one in front of you |
| `/loadoutfitfromcode <code>` | Wears an outfit from a share code. Off by default. |
| `/loadloadoutfromcode <code>` | Equips a loadout from a share code. Off by default. |

Turn on or rename the two share-code commands in `config/config_client.lua`. Night and thermal vision have no default key; players can set one in GTA's key binding settings.

## Developer integrations

Put your own code in `client/integrations.lua` and `server/integrations.lua`.

### Block an action

vMenu calls `canDoInteraction` before certain actions. Return `false` to stop one:

```lua
VMenuBridge.export("canDoInteraction", function(action)
    if action == "spawnvehicle" and LocalPlayer.state.isDead then
        return false
    end
    return true
end)
```

Actions: `spawnvehicle`, `spawnweapon`, `spawnloadout`, `refillammo`, `loadoutfit`, `noclip`, `nightvision`, `thermalvision`, `playernames`, `playerblips`.

### React to an action

This client event fires when a player uses certain options:

```lua
AddEventHandler("vMenu:Integrations:Action", function(action, data)
    if action == "noclip" then
        print("Noclip: " .. tostring(data.enabled))
    end
end)
```

| Action | Data |
| --- | --- |
| `infinitefuel`, `noclip`, `playernames`, `playerblips` | `enabled` (boolean) |
| `licenseplate` | `handle` (integer), `plate` (string) |

### Vehicle exports (client)

Handy for radial menus. They follow the player's vMenu permissions, and the player is told if something isn't allowed.

| Export | Returns |
| --- | --- |
| `SetCurrentPersonalVehicle()` | The vehicle's name, or `nil` if nothing happened |
| `LockPersonal()` | `"locked"`, `"unlocked"` or `nil` |
| `TogglePersonalEngine()` | `"on"`, `"off"` or `nil` |
| `HasPersonalVehicle()` | `true` or `false` |
| `GetPersonalVehicle()` | The vehicle's network ID, or `0` |
| `RollVehicleWindows(which, up)` | `true` or `false`. `which` is `"front"` or `"rear"`; `up` is `true` to roll them up. |

```lua
local state = exports.vMenu:LockPersonal()
```

### Ban exports (server)

```lua
exports.vMenu:TempBanPlayer(adminId, targetId, hours, reason)
exports.vMenu:PermBanPlayer(adminId, targetId, reason)
```

vMenu checks the admin's own ban permission. If you call these from a network event, always pass the real `source` as `adminId`, never an ID sent by the client.

### Overhead names

`buildOverheadName` in `server/integrations.lua` decides what appears above players when Misc Settings → Show Player Names is on. Changes reach everyone within about 5 seconds.

```lua
local function buildOverheadName(id)
    return {
        name = string.format("%s [%d]", GetPlayerName(id) or "Unknown", tonumber(id)),
        colour = 18, -- https://docs.fivem.net/docs/game-references/hud-colors/
        crewTag = IsPlayerAceAllowed(id, "group.admin") and "ADMN" or "", -- "" for no tag
    }
end
```

## Building

You need Windows and Visual Studio 2022. From a Developer Command Prompt in the repository folder:

```
msbuild vMenu.sln -restore -p:Configuration=Release
```

The finished resource is `build/vMenu`. The Lua, SQL and NUI files in there are part of the source, and only the DLLs are left out of the repository.

- Change settings in `vMenuServer/config/permissions.cfg`. The build copies it over `build/vMenu/config/permissions.cfg`.
- Don't use `Regex` or C# `dynamic` in the client project. FiveM's client can't run them, and the CI build fails if it finds either.

GitHub Actions builds every push. A push to `dev` updates the beta build, and pushing a tag that matches the version in `fxmanifest.lua` publishes a release.

## Support

Ask on the [Atlas Development Discord](https://discord.atlasdevops.com). Please don't take problems with this fork to the original vMenu's author.

Include your vMenu-ox version, your game build, and any errors from the F8 and server consoles.

## Credits and license

- **Tom Grobbe (Vespura)** created [vMenu](https://github.com/TomGrobbe/vMenu).
- **Gravxd** started this fork.
- **DukeOfCheese** maintains it.

Copyright © 2017-2025 Tom Grobbe, [vespura.com](https://www.vespura.com/). You can use and edit this code as long as you give proper credit and never claim it as your own. You may **not** sell vMenu or any code taken from it. If you release your own version, link the original repository or release it as a fork. See [LICENSE.md](LICENSE.md).
