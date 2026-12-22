-- Checks Config.WeatherSchedules (config/weather_schedules.lua) before addons.lua hands it to the C# script, so a
-- typo costs that one schedule and not the whole config.

WeatherSchedules = {}

local TYPES = {}
for name in ('EXTRASUNNY CLEAR NEUTRAL SMOG FOGGY CLOUDS OVERCAST CLEARING RAIN THUNDER BLIZZARD SNOW SNOWLIGHT XMAS HALLOWEEN'):gmatch('%S+') do
    TYPES[name] = true
end

local function parseSteps(steps)
    if type(steps) ~= 'table' or #steps == 0 then return nil, 'has no steps' end
    local out = {}
    for index, step in ipairs(steps) do
        local weather = type(step) == 'table' and tostring(step.weather):upper() or ''
        local minutes = type(step) == 'table' and math.tointeger(step.minutes) or nil
        if not TYPES[weather] then
            return nil, ('step %d has an unknown weather type'):format(index)
        end
        if not minutes or minutes < 1 or minutes > 1440 then
            return nil, ('step %d needs minutes as a whole number from 1 to 1440'):format(index)
        end
        out[index] = { weather = weather, minutes = minutes }
    end
    return out
end

---Returns the usable schedules and a list of problems.
function WeatherSchedules.parse(entries)
    local usable, problems, seen = {}, {}, {}
    for index, entry in ipairs(type(entries) == 'table' and entries or {}) do
        local name = type(entry) == 'table' and type(entry.name) == 'string' and entry.name:match('^%s*(.-)%s*$') or ''
        local steps, problem
        if name == '' or #name > 40 then
            problem = 'needs a name of at most 40 characters'
        elseif seen[name:lower()] then
            problem = 'has the same name as another schedule'
        else
            steps, problem = parseSteps(entry.steps)
        end
        if steps then
            seen[name:lower()] = true
            usable[#usable + 1] = { name = name, steps = steps }
        else
            problems[#problems + 1] = ('Skipping weather schedule #%d (%s): it %s.'):format(index, name, problem)
        end
    end
    return usable, problems
end
