-- Sends the announcements from config/announcements.lua, and the ones staff type in the Staff Menu.

Announcements = {}

local MAX_LENGTH = 500

---Trims the text and returns nil when there is nothing to send.
function Announcements.clean(text)
    if type(text) ~= 'string' then return nil end
    text = text:gsub('~[%w_]+~', ''):gsub('%^%d', ''):gsub('^%s+', ''):gsub('%s+$', '')
    if text == '' then return nil end
    if (utf8.len(text) or MAX_LENGTH + 1) > MAX_LENGTH then return nil end
    return text
end

function Announcements.send(text)
    text = Announcements.clean(text)
    if not text then return false end
    local seconds = math.max(3, math.min(GetConvarInt('vmenu_announcement_duration', 15), 120))
    TriggerClientEvent('vMenu:Announcement', -1, text, seconds)
    return true
end

---Checks the configured entries once. Returns the usable ones and a list of problems.
function Announcements.parse(entries)
    local usable, problems = {}, {}
    for index, entry in ipairs(type(entries) == 'table' and entries or {}) do
        local problem
        local text = type(entry) == 'table' and Announcements.clean(entry.text) or nil
        local hour, minute
        if not text then
            problem = ('needs a text of at most %d characters'):format(MAX_LENGTH)
        elseif (entry.everyMinutes == nil) == (entry.at == nil) then
            problem = 'needs either everyMinutes or at (not both)'
        elseif entry.everyMinutes ~= nil then
            local every = math.tointeger(entry.everyMinutes)
            if not every or every < 1 or every > 1440 then
                problem = 'everyMinutes must be a whole number from 1 to 1440'
            end
        else
            hour, minute = tostring(entry.at):match('^(%d%d?):(%d%d)$')
            hour, minute = tonumber(hour), tonumber(minute)
            if not hour or hour > 23 or minute > 59 then
                problem = "at must be a time like '05:50'"
            end
        end

        if problem then
            problems[#problems + 1] = ('Skipping announcement #%d: %s.'):format(index, problem)
        else
            usable[#usable + 1] = {
                text = text,
                every = math.tointeger(entry.everyMinutes),
                at = hour and hour * 60 + minute or nil,
            }
        end
    end
    return usable, problems
end

---Whether an announcement is due, given the minutes since start and the minute of the day.
function Announcements.isDue(entry, minutesUp, minuteOfDay)
    if entry.every then
        return minutesUp > 0 and minutesUp % entry.every == 0
    end
    return entry.at == minuteOfDay
end

-- Sent by the C# Staff Menu handler after its permission check. Local event only, clients can't reach it.
AddEventHandler('vMenu:Internal:Announce', function(text)
    Announcements.send(text)
end)

CreateThread(function()
    local entries, problems = Announcements.parse(Config and Config.Announcements)
    for _, problem in ipairs(problems) do lib.print.warn(problem) end
    if #entries == 0 then return end
    lib.print.info(('%d scheduled announcement(s) loaded.'):format(#entries))

    local started = GetGameTimer()
    local function clock()
        local now = os.date('*t')
        return (GetGameTimer() - started) // 60000, now.hour * 60 + now.min
    end

    local lastUp, lastOfDay = clock()
    while true do
        Wait(1000)
        local up, ofDay = clock()
        for _, entry in ipairs(entries) do
            -- The two clocks tick over at different moments, so each entry only looks at its own.
            local ticked = entry.every and up ~= lastUp or entry.at and ofDay ~= lastOfDay
            if ticked and Announcements.isDue(entry, up, ofDay) then
                Announcements.send(entry.text)
            end
        end
        lastUp, lastOfDay = up, ofDay
    end
end)
