-- Weather schedules: lists of weather that play one after another and then start again.
-- Staff with vMenu.WeatherOptions.Schedule pick one in Weather Options. To run one from server start, put its
-- name in vmenu_weather_schedule (config/permissions.cfg). Changing the weather by hand stops the schedule.
--
--   name     What staff see in the menu (at most 40 characters).
--   steps    The weather, and how many real minutes it lasts (1 to 1440).
--
-- Weather types: EXTRASUNNY, CLEAR, NEUTRAL, SMOG, FOGGY, CLOUDS, OVERCAST, CLEARING, RAIN, THUNDER, BLIZZARD,
-- SNOW, SNOWLIGHT, XMAS, HALLOWEEN
--
-- Restart vMenu after changing this file.
Config.WeatherSchedules = {
    {
        name = 'Mostly Sunny',
        steps = {
            { weather = 'EXTRASUNNY', minutes = 40 },
            { weather = 'CLEAR',      minutes = 30 },
            { weather = 'CLOUDS',     minutes = 15 },
        },
    },
    {
        name = 'Passing Storm',
        steps = {
            { weather = 'CLOUDS',   minutes = 15 },
            { weather = 'OVERCAST', minutes = 10 },
            { weather = 'RAIN',     minutes = 10 },
            { weather = 'THUNDER',  minutes = 10 },
            { weather = 'CLEARING', minutes = 5 },
            { weather = 'CLEAR',    minutes = 40 },
        },
    },
}
