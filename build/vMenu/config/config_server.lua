Config = {
    EnableServerList = GetConvarBool("vmenu_disable_server_info_convars", false) == false, -- If you want to show the framework version in your server list info convars.
    DisableAI = GetConvarBool("vmenu_disable_ai", false), -- This will disable NPC spawning in bucket 0 (if you don't touch buckets, you don't need to worry about this). This is useful for people who want a quick and easy way to disable AI.

    -- Addon content. Every entry (except `tattoos` and `extraBlendableFaces`, see below) is gated
    -- by a FiveM ACE permission that is evaluated server-side
    -- before the item is ever sent to a client, so a player who is not permitted never learns the
    -- item exists. Permitted items are merged into the normal menus: an allowed weapon shows under
    -- Weapons > Rifles, an allowed vehicle under its vehicle class, an allowed ped under its category.
    --
    -- The ACE is auto-derived into the same namespace vMenu already uses for base-game items, so an
    -- addon is permissioned exactly like anything else in that menu. Set `permission` on an entry to
    -- override it. ACEs are hierarchical, so you can grant in bulk instead of listing every item:
    --   add_ace group.admin "vMenu.WeaponOptions"               allow  -- every weapon, addon or not
    --   add_ace group.cops  "vMenu.WeaponOptions.weapon_mk18md1" allow  -- just that one
    --   add_ace group.cops  "vMenu.VehicleSpawner.redeye"        allow
    --   add_ace group.cops  "vMenu.PlayerAppearance.wick2"       allow
    --
    -- NOTE: addon items are gated ONLY by their own derived ACE. The blanket "...All" permissions
    -- (vMenu.WeaponOptions.All, vMenu.VehicleSpawner.All) cover base-game content only -- otherwise
    -- the default permissions.cfg, which grants those to everyone, would hand every addon to every
    -- player and per-item control would be meaningless.
    --
    -- Spawn names are matched case-insensitively; write them however you like.
    Addons = {
        -- ACE: vMenu.VehicleSpawner.<spawn>
        vehicles = {
            { spawn = 'redeye', label = 'Red Eye' },
        },

        -- ACE: vMenu.WeaponOptions.<spawn>
        -- Components are part of the weapon they belong to and inherit its permission: if you can
        -- spawn the weapon you can fit its attachments. vMenu still asks the game whether the
        -- weapon actually accepts each component before showing it.
        weapons = {
            {
                spawn = 'weapon_mk18md1',
                label = 'MK18MD1',
                components = {
                    { spawn = 'COMPONENT_AT_SCOPE_MK18MD',  label = 'Scope' },
                    { spawn = 'COMPONENT_MK18MD_CLIP_01',   label = 'Clip' },
                    { spawn = 'COMPONENT_AT_MK18MD_SUPP',   label = 'Suppressor' },
                    { spawn = 'COMPONENT_AT_MK18MD_FLSH',   label = 'Flashlight' },
                },
            },
        },

        -- ACE: vMenu.PlayerAppearance.<spawn>
        -- category is one of: main, animal, male, female, other (defaults to other).
        peds = {
            { spawn = 'wick2', label = 'Wick', category = 'male' },
        },

        -- ACE: vMenu.VehicleOptions.<spawn>
        -- Applied from Vehicle Options > Engine Sound. The spawn name is the vehicle model whose
        -- engine sound you want to borrow.
        engineSounds = {
            { spawn = 'adder',             label = 'Adder' },
            { spawn = 'baller',            label = 'Baller' },
            { spawn = 'dodgehemihellcat',  label = 'Dodge Hemi Hellcat' },
        },

        -- NOT ACE gated (everyone with access to MP Ped Customization sees them).
        -- Custom tattoos from a streamed overlay pack, listed under MP Ped Customization > Tattoos >
        -- Addon Tattoos. `collection` is the overlay collection (the .xml name without extension) and
        -- `name` is the tattoo's name inside it; both are what the game's tattoo natives take.
        -- gender is one of: male, female, both (defaults to both).
        tattoos = {
            -- { collection = 'mytattoos_overlays', name = 'MY_Tattoo_000_M', gender = 'male' },
            -- { collection = 'mytattoos_overlays', name = 'MY_Tattoo_000_F', gender = 'female' },
        },

        -- NOT ACE gated. Extra parent faces from an addon head-blend pack, appended after the
        -- base-game faces in MP Ped Customization > Character Inheritance > Parent #1 / Parent #2.
        -- List one label per extra face, in the order the pack adds them: the first entry is the
        -- face right after the last base-game one (head blend index 46 on current game builds), the
        -- second the one after that, and so on. Order matters: saved characters store the index.
        extraBlendableFaces = {
            -- 'Addon Face 1',
            -- 'Addon Face 2',
        },

        eup = {
            -- Hides EUP clothing (not props such as hats and glasses) from players without the permission below. vMenu has to know which
            -- clothing is EUP, so set up one of these (or both). Until then nothing is hidden.
            --
            --   1. Counting (for EUP that adds to or replaces the base-game clothing):
            --      stop every EUP / clothing resource, restart the server, join, and run
            --      "vmenuserver eupcapture <your server id>" in the server console. Then start your EUP
            --      again. Repeat this when you change the server's game build.
            --   2. By name (for addon clothing packs): list the packs in `collections`. The names are
            --      the ones shown in Player Appearance > Collections.
            enabled     = true,                 -- false => never hide EUP clothing
            permission  = 'vMenu.PlayerAppearance.EUP', -- single ACE for all EUP clothing
            collections = {
                -- 'my_police_pack',
            },
        },
    },

    -- Base-game models that need their own permission, on top of the normal menu permissions
    -- (port of upstream's model-whitelists.json). A listed model is locked for everyone except players
    -- with its ACE, the namespace's ".All", or vMenu.Everything:
    --   vehicles: vMenu.VehicleSpawner.WhitelistedModels.<model>     e.g. ...WhitelistedModels.rhino
    --   peds:     vMenu.PlayerAppearance.WhitelistedModels.<model>   e.g. ...WhitelistedModels.s_m_y_swat_01
    --   weapons:  vMenu.WeaponOptions.WhitelistedModels.<name>       without weapon_, e.g. ...WhitelistedModels.railgun
    -- This is enforced in the menus (spawning, changing ped, weapon lists and loadouts); other resources
    -- that spawn these models for the player are not affected.
    ModelWhitelist = {
        vehicles = {
            -- 'rhino',
        },
        peds = {
            -- 's_m_y_swat_01',
        },
        weapons = {
            -- 'weapon_railgun',
        },
    },

    -- Named vehicle extras, shown in Vehicle Options > Vehicle Extras.
    -- Keyed by vehicle model, then by extra index. Not ACE gated: these are only labels for
    -- extras the player can already toggle, and the menu itself is permission gated.
    Extras = {
        policecharger = {
            [1] = '1: Push Bar',
            [2] = '2: Push Bar Wrap',
            [3] = '3: Light Bar',
            [4] = '4: Visor Lights',
            [5] = '5: Antennas',
            [9] = '9: Rear Deck Lights',
        },
        policecvpi = {
            [1]  = 'Push Bar',
            [2]  = 'Push Bar Wrap',
            [3]  = 'Light Bar',
            [4]  = 'Visor Lights',
            [5]  = 'Antennas',
            [7]  = 'Rear Deck Lights',
            [11] = 'Cage',
            [12] = 'Trunk Modem/Antennas',
        },
    },
}
