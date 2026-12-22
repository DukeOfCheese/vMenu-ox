-- Posts a record of staff actions, joins, private messages and suspicious events to Discord webhooks.
-- The webhook addresses are plain `set` convars (see config/permissions.cfg), so they never leave the server.
-- An empty address turns that log off.

WebhookLog = {}

local CONVARS = {
    staff    = 'vmenu_log_webhook_staff',
    players  = 'vmenu_log_webhook_players',
    security = 'vmenu_log_webhook_security',
    messages = 'vmenu_log_webhook_messages',
}
local COLOURS = { staff = 0x3498DB, players = 0x2ECC71, security = 0xE74C3C, messages = 0x9B59B6 }

local MAX_EMBEDS = 10        -- Discord's limit per message
local MAX_CHARACTERS = 5500  -- Discord allows 6000 characters across all embeds of a message
local MAX_QUEUED = 200
local MAX_ATTEMPTS = 3
local NO_MENTIONS = {}      -- encodes as [], so no log line can ping anyone

local queues = {} -- [url] = { items, busy, pausedUntil, dropped, rejected }

---Removes GTA/console colour codes and line breaks, escapes Discord formatting and shortens the text.
function WebhookLog.clean(text, maxLength)
    text = tostring(text or '')
    text = text:gsub('</?[Cc]>', ''):gsub('~[%w_]+~', ''):gsub('%^%d', ''):gsub('[\r\n]+', ' ')
    if utf8.len(text) == nil then
        text = text:gsub('[\128-\255]', '?')
    end
    if utf8.len(text) > maxLength then
        text = text:sub(1, utf8.offset(text, maxLength + 1) - 1) .. '...'
    end
    return (text:gsub('([\\%*_`~|>%[%]#])', '\\%1'))
end

local function identifier(player, kind)
    local value = GetPlayerIdentifierByType(player, kind)
    return value and value:gsub('^' .. kind .. ':', '') or nil
end

---Name, server id, Discord mention and license. Never the IP address.
local function describePlayer(player)
    local lines = { ('%s (ID %s)'):format(WebhookLog.clean(GetPlayerName(player) or 'Unknown', 64), player) }
    local discord = identifier(player, 'discord')
    local license = identifier(player, 'license')
    if discord then lines[#lines + 1] = ('<@%s>'):format(discord) end
    if license then lines[#lines + 1] = ('`%s`'):format(license) end
    return table.concat(lines, '\n')
end

local function webhookFor(category)
    local url = GetConvar(CONVARS[category] or '', '')
    if url == '' and category == 'security' then
        url = GetConvar(CONVARS.staff, '')
    end
    return url:match('^https://%S+$')
end

local function sizeOf(embed)
    local size = #embed.title + #(embed.description or '')
    for _, field in ipairs(embed.fields) do
        size = size + #field.name + #field.value
    end
    return size
end

---Queues one log line. `actor` and `target` are server ids, or nil/'' for none.
---@param category 'staff'|'players'|'security'|'messages'
function WebhookLog.add(category, action, actor, target, details, fallbackActor)
    local url = webhookFor(category)
    if not url then return end

    local fields = {}
    if actor and actor ~= '' then
        fields[#fields + 1] = { name = 'Player', value = describePlayer(actor), inline = true }
    elseif fallbackActor and fallbackActor ~= '' then
        fields[#fields + 1] = { name = 'Player', value = WebhookLog.clean(fallbackActor, 64), inline = true }
    end
    if target and target ~= '' then
        fields[#fields + 1] = { name = 'Target', value = describePlayer(target), inline = true }
    end

    local description = details and details ~= '' and WebhookLog.clean(details, 700) or nil
    local queue = queues[url]
    if not queue then
        queue = { items = {}, pausedUntil = 0, dropped = 0 }
        queues[url] = queue
    end
    if #queue.items >= MAX_QUEUED then
        queue.dropped = queue.dropped + 1
        return
    end
    queue.items[#queue.items + 1] = {
        attempts = 0,
        embed = {
            title = WebhookLog.clean(action, 120),
            description = description,
            color = COLOURS[category],
            fields = fields,
            timestamp = os.date('!%Y-%m-%dT%H:%M:%SZ'),
        },
    }
end

local function retry(queue, batch, countAttempt)
    for i = #batch, 1, -1 do
        local item = batch[i]
        if countAttempt then item.attempts = item.attempts + 1 end
        if item.attempts < MAX_ATTEMPTS then
            table.insert(queue.items, 1, item)
        end
    end
end

---Sends at most one message per webhook. Called every two seconds, well inside Discord's rate limit.
function WebhookLog.flush()
    local now = GetGameTimer()
    for url, queue in pairs(queues) do
        if not queue.busy and now >= queue.pausedUntil and #queue.items > 0 then
            local batch, embeds, characters = {}, {}, 0
            while #batch < MAX_EMBEDS and queue.items[1] do
                local size = sizeOf(queue.items[1].embed)
                if #batch > 0 and characters + size > MAX_CHARACTERS then break end
                local item = table.remove(queue.items, 1)
                batch[#batch + 1], embeds[#embeds + 1], characters = item, item.embed, characters + size
            end

            local content
            if queue.dropped > 0 then
                content = ('%d log line(s) were skipped because too much happened at once.'):format(queue.dropped)
                queue.dropped = 0
            end

            queue.busy = true
            PerformHttpRequest(url, function(status, body)
                queue.busy = false
                if status >= 200 and status < 300 then return end
                if status == 429 then
                    local ok, reply = pcall(json.decode, body or '')
                    local seconds = ok and type(reply) == 'table' and tonumber(reply.retry_after) or 10
                    queue.pausedUntil = GetGameTimer() + math.ceil(seconds * 1000)
                    retry(queue, batch, false)
                elseif status == 0 or status >= 500 then
                    queue.pausedUntil = GetGameTimer() + 10000
                    retry(queue, batch, true)
                elseif not queue.rejected then
                    queue.rejected = true
                    -- The address is a password, so it is never printed.
                    lib.print.error(('Discord refused a vMenu log message (HTTP %s). Check the vmenu_log_webhook_* addresses.'):format(status))
                end
            end, 'POST', json.encode({
                username = 'vMenu',
                content = content,
                embeds = embeds,
                allowed_mentions = { parse = NO_MENTIONS },
            }), { ['Content-Type'] = 'application/json' })
        end
    end
end

-- Sent by the C# script (vMenuServer/ServerLog.cs). AddEventHandler without RegisterNetEvent, so clients can't fake lines.
AddEventHandler('vMenu:Internal:Log', function(category, action, actor, target, details, fallbackActor)
    WebhookLog.add(category, action, actor, target, details, fallbackActor)
end)

AddEventHandler('playerJoining', function()
    WebhookLog.add('players', 'Joined the server', tostring(source))
end)

AddEventHandler('playerDropped', function(reason)
    WebhookLog.add('players', 'Left the server', tostring(source), nil, reason)
end)

CreateThread(function()
    while true do
        Wait(2000)
        WebhookLog.flush()
    end
end)
