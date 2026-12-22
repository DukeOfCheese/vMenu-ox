using System;
using System.Threading.Tasks;

using CitizenFX.Core;

using vMenuShared;

using static CitizenFX.Core.Native.API;
using static vMenuServer.DebugLog;
using static vMenuShared.ConfigManager;

namespace vMenuServer
{
    /// <summary>
    /// Plays the weather schedules from config/weather_schedules.lua. The name of the running one is kept in the
    /// replicated vmenu_weather_schedule convar, so it survives a vMenu restart and the menu can show it.
    /// </summary>
    public partial class MainServer
    {
        private AddonsConfig.WeatherSchedule activeSchedule = null;
        private int scheduleStep = 0;
        private DateTime scheduleStepEnds;
        private bool scheduleStartChecked = false;
        // A schedule turns dynamic weather off, and snowy weather turns the snow effects on. The settings from before
        // it are also kept in a convar, which lives exactly as long as the settings themselves: it survives a vMenu
        // restart and is gone after a server restart.
        private const string BeforeScheduleConvar = "vmenu_weather_before_schedule";
        private bool dynamicWeatherBeforeSchedule = false;
        private bool snowBeforeSchedule = false;

        private async Task WeatherScheduleLoop()
        {
            await Delay(1000);

            if (!scheduleStartChecked)
            {
                if (!AddonsConfig.IsConfigLoaded)
                {
                    return;
                }
                scheduleStartChecked = true;
                var name = GetSettingsString(Setting.vmenu_weather_schedule, "");
                if (!string.IsNullOrWhiteSpace(name) && !StartWeatherSchedule(name))
                {
                    Log($"There is no weather schedule called '{name}' in config/weather_schedules.lua.", LogLevel.warning);
                    SetConvarReplicated(Setting.vmenu_weather_schedule.ToString(), "");

                    // It was running before a vMenu restart and has since been removed from the file.
                    var before = GetConvar(BeforeScheduleConvar, "").Split(',');
                    if (before.Length == 2)
                    {
                        DynamicWeatherEnabled = before[0] == "true";
                        ManualSnowEnabled = before[1] == "true";
                        SetConvar(BeforeScheduleConvar, "");
                    }
                }
            }

            if (activeSchedule != null && DateTime.UtcNow >= scheduleStepEnds)
            {
                PlayScheduleStep((scheduleStep + 1) % activeSchedule.steps.Count);
            }
        }

        private bool StartWeatherSchedule(string name)
        {
            var schedule = AddonsConfig.WeatherSchedules.Find(s => string.Equals(s.name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (schedule == null)
            {
                return false;
            }
            if (activeSchedule == null)
            {
                var before = GetConvar(BeforeScheduleConvar, "").Split(',');
                if (before.Length == 2)
                {
                    RememberBeforeSchedule(before[0] == "true", before[1] == "true");
                }
                else
                {
                    RememberBeforeSchedule(DynamicWeatherEnabled, ManualSnowEnabled);
                }
            }
            activeSchedule = schedule;
            SetConvarReplicated(Setting.vmenu_weather_schedule.ToString(), schedule.name);
            PlayScheduleStep(0);
            return true;
        }

        private void PlayScheduleStep(int step)
        {
            scheduleStep = step;
            var current = activeSchedule.steps[step];
            scheduleStepEnds = DateTime.UtcNow.AddMinutes(current.minutes);

            // Turns the snow effects on by itself for snowy weather.
            SetWeather(current.weather, BlackoutEnabled, false, snowBeforeSchedule);
        }

        private void RememberBeforeSchedule(bool dynamicWeather, bool snow)
        {
            dynamicWeatherBeforeSchedule = dynamicWeather;
            snowBeforeSchedule = snow;
            SetConvar(BeforeScheduleConvar, $"{(dynamicWeather ? "true" : "false")},{(snow ? "true" : "false")}");
        }

        /// <summary>
        /// Stops the schedule. The weather type stays, the settings the schedule changed go back.
        /// </summary>
        private void StopWeatherSchedule()
        {
            if (activeSchedule == null)
            {
                return;
            }
            activeSchedule = null;
            SetConvarReplicated(Setting.vmenu_weather_schedule.ToString(), "");
            SetConvar(BeforeScheduleConvar, "");
            DynamicWeatherEnabled = dynamicWeatherBeforeSchedule;
            ManualSnowEnabled = snowBeforeSchedule;
            lastWeatherChange = GetGameTimer();
        }

        /// <summary>
        /// Weather Options: starts a schedule, or stops the running one when the name is empty.
        /// </summary>
        [EventHandler("vMenu:SetWeatherSchedule")]
        internal void SetWeatherSchedule([FromSource] Player source, string name)
        {
            if (!PermissionsManager.IsAllowed(PermissionsManager.Permission.WOSchedule, source))
            {
                BanManager.BanCheater(source);
                return;
            }
            if (RateLimiter.IsLimited(source, "WeatherSchedule", 1000))
            {
                return;
            }
            if (!GetSettingsBool(Setting.vmenu_enable_weather_sync))
            {
                source.TriggerEvent("vMenu:Notify", "~r~Weather sync is turned off on this server.");
                return;
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                StopWeatherSchedule();
                source.TriggerEvent("vMenu:Notify", "The weather schedule has been stopped.");
                ServerLog.Staff("Stopped the weather schedule", source);
            }
            else if (StartWeatherSchedule(name))
            {
                source.TriggerEvent("vMenu:Notify", $"Weather schedule started: ~y~{activeSchedule.name}");
                ServerLog.Staff("Started a weather schedule", source, details: activeSchedule.name);
            }
            else
            {
                source.TriggerEvent("vMenu:Notify", "~r~That weather schedule no longer exists.");
            }
        }
    }
}
