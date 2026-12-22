using System;
using System.Collections.Generic;

using CitizenFX.Core;

using Newtonsoft.Json;

using static CitizenFX.Core.Native.API;

namespace vMenuClient
{
    /// <summary>
    /// Counts the clothing of both freemode peds when the server asks for it ("vmenuserver eupcapture", run while
    /// no EUP is installed). The server keeps the counts and uses them for the EUP limit.
    /// </summary>
    public class EupCapture : BaseScript
    {
        private static readonly string[] Models = { "mp_m_freemode_01", "mp_f_freemode_01" };

        [EventHandler("vMenu:EupCapture:Start")]
        internal async void Capture()
        {
            try
            {
                var counts = new Dictionary<string, Dictionary<int, int>>();
                foreach (var name in Models)
                {
                    var model = Game.GenerateHashASCII(name);
                    RequestModel(model);
                    var started = GetGameTimer();
                    while (!HasModelLoaded(model))
                    {
                        if (GetGameTimer() - started > 10000)
                        {
                            Notify.Error($"Could not load {name}, no clothing counts were saved.");
                            return;
                        }
                        await Delay(0);
                    }

                    // A local ped under the player, gone again before the next frame.
                    var position = Game.PlayerPed.Position;
                    var ped = CreatePed(4, model, position.X, position.Y, position.Z - 10f, 0f, false, false);
                    if (ped == 0)
                    {
                        Notify.Error($"Could not create {name}, no clothing counts were saved.");
                        return;
                    }
                    var components = new Dictionary<int, int>();
                    for (var component = 0; component < 12; component++)
                    {
                        components[component] = GetNumberOfPedDrawableVariations(ped, component);
                    }
                    counts[name] = components;
                    DeletePed(ref ped);
                    SetModelAsNoLongerNeeded(model);
                }

                TriggerServerEvent("vMenu:EupCapture:Result", JsonConvert.SerializeObject(counts), GetGameBuildNumber());
            }
            catch (Exception e)
            {
                Debug.WriteLine($"[vMenu] Capturing the clothing counts failed: {e.Message}");
            }
        }
    }
}
