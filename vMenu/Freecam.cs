using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using CitizenFX.Core;

using Newtonsoft.Json;

using vMenuClient.data;

using static CitizenFX.Core.Native.API;
using static vMenuClient.CommonFunctions;
using static vMenuShared.ConfigManager;
using static vMenuShared.PermissionsManager;

namespace vMenuClient
{
    /// <summary>
    /// A free camera for photos and videos. The player stays where they are; only the camera moves.
    /// The settings are changed by menus/FreecamMenu.cs.
    /// </summary>
    public class Freecam : BaseScript
    {
        private const string PointsKvpKey = "vmenu_freecam_points";
        internal const int MaxPoints = 50;
        private const float DefaultMaxDistance = 100f;

        private static readonly Control[] BlockedControls =
        {
            Control.MoveLeftRight, Control.MoveUpDown, Control.MoveUpOnly, Control.MoveDownOnly, Control.MoveLeftOnly, Control.MoveRightOnly,
            Control.LookLeftRight, Control.LookUpDown, Control.LookBehind, Control.NextCamera, Control.Sprint, Control.Duck, Control.Jump,
            Control.Cover, Control.MultiplayerInfo, Control.Enter, Control.Reload, Control.Context, Control.SelectWeapon,
            Control.Attack, Control.Attack2, Control.Aim, Control.MeleeAttack1, Control.MeleeAttack2, Control.MeleeAttackAlternate,
            Control.MeleeAttackHeavy, Control.MeleeAttackLight,
            Control.VehicleExit, Control.VehicleAccelerate, Control.VehicleBrake, Control.VehicleHandbrake, Control.VehicleMoveLeftRight,
            Control.VehicleHorn, Control.VehicleAttack, Control.VehicleAttack2, Control.VehicleAim, Control.VehicleLookBehind,
            Control.VehicleHeadlight, Control.VehicleDuck, Control.VehicleRadioWheel,
        };

        private static Freecam instance;

        internal static bool IsActive { get; private set; } = false;
        internal static bool IsPlaying { get; private set; } = false;

        // Settings, changed from the menu.
        internal static float Speed { get; set; } = 5f;
        internal static float Fov { get; set; } = 50f;
        internal static float Roll { get; set; } = 0f;
        internal static bool HideHud { get; set; } = true;
        internal static bool DepthOfField { get; set; } = false;
        internal static float FocusDistance { get; set; } = 5f;
        internal static float BlurStrength { get; set; } = 1f;
        internal static float SecondsPerSection { get; set; } = 4f;
        internal static bool Loop { get; set; } = false;
        private static string filter = null;
        private static float filterStrength = 1f;
        private static bool filterApplied = false;

        internal static List<CameraPoint> Points { get; private set; } = new List<CameraPoint>();

        private static int cam = 0;
        private static int frozenEntity = 0;
        private static Vector3 position;
        private static float pitch, yaw;
        private static float pathPosition = 0f;
        private static int buttons = 0;

        public Freecam()
        {
            instance = this;
            try
            {
                Points = JsonConvert.DeserializeObject<List<CameraPoint>>(GetResourceKvpString(PointsKvpKey) ?? "") ?? new List<CameraPoint>();
            }
            catch (Exception e)
            {
                Debug.WriteLine($"[vMenu] Could not read the saved freecam points: {e.Message}");
            }
        }

        /// <summary>
        /// Whether names above players should be hidden for the shot.
        /// </summary>
        internal static bool HidesNames => IsActive && HideHud;

        #region Start and stop
        internal static void Toggle()
        {
            if (IsActive)
            {
                Stop();
            }
            else
            {
                Start();
            }
        }

        internal static bool Start()
        {
            if (IsActive)
            {
                return true;
            }
            if (!IsAllowed(Permission.Freecam) || Game.PlayerPed.IsDead || !CanDoInteraction("freecam"))
            {
                return false;
            }
            if (menus.StaffFreeze.IsFrozen)
            {
                Notify.Error("You can't use the freecam while a staff member has you frozen.");
                return false;
            }
            if (FunctionsController.IsMpCharEditorOpen())
            {
                Notify.Error("Close the character editor first.");
                return false;
            }
            if (NoClip.IsNoclipActive())
            {
                NoClip.SetNoclipActive(false);
                if (NoClip.IsNoclipActive())
                {
                    return false; // The server's canDoInteraction hook kept noclip on.
                }
            }

            position = GetGameplayCamCoord();
            var rotation = GetGameplayCamRot(2);
            pitch = rotation.X;
            yaw = rotation.Z;
            cam = CreateCamWithParams("DEFAULT_SCRIPTED_CAMERA", position.X, position.Y, position.Z, pitch, Roll, yaw, Fov, true, 2);
            RenderScriptCams(true, false, 0, true, false);
            IsActive = true;
            ApplyFilter();
            instance.Tick += instance.Update;
            TriggerEvent("vMenu:Integrations:Action", "freecam", new Dictionary<string, object> { ["enabled"] = true });
            return true;
        }

        internal static void Stop()
        {
            if (!IsActive)
            {
                return;
            }
            IsActive = false;
            IsPlaying = false;
            instance.Tick -= instance.Update;

            RenderScriptCams(false, false, 0, true, false);
            DestroyCam(cam, false);
            cam = 0;
            ClearFocus();
            ReleaseEntity();
            if (filterApplied)
            {
                RestoreMiscTimecycle();
            }
            if (buttons != 0)
            {
                SetScaleformMovieAsNoLongerNeeded(ref buttons);
                buttons = 0;
            }
            TriggerEvent("vMenu:Integrations:Action", "freecam", new Dictionary<string, object> { ["enabled"] = false });
        }

        [EventHandler("onClientResourceStop")]
        internal void OnStop(string resource)
        {
            if (resource == GetCurrentResourceName())
            {
                Stop();
            }
        }
        #endregion

        #region Filter
        internal static void SetFilter(string name, float strength)
        {
            filter = name;
            filterStrength = strength;
            if (IsActive)
            {
                ApplyFilter();
            }
        }

        private static void ApplyFilter()
        {
            if (filter == null)
            {
                // Leave a modifier from another resource alone unless a filter has replaced it.
                if (filterApplied)
                {
                    RestoreMiscTimecycle();
                }
                return;
            }
            filterApplied = true;
            SetTimecycleModifier(filter);
            SetTimecycleModifierStrength(filterStrength);
        }

        /// <summary>
        /// Puts back the timecycle the player picked in the developer tools, if any.
        /// </summary>
        private static void RestoreMiscTimecycle()
        {
            filterApplied = false;
            ClearTimecycleModifier();
            var misc = MainMenu.MiscSettingsMenu;
            if (misc != null && misc.TimecycleEnabled)
            {
                SetTimecycleModifier(TimeCycles.Timecycles[MathUtil.Clamp(misc.LastTimeCycleModifierIndex, 0, TimeCycles.Timecycles.Count - 1)]);
                SetTimecycleModifierStrength(misc.LastTimeCycleModifierStrength / 20f);
            }
        }
        #endregion

        #region Camera points
        internal static void AddPoint()
        {
            Points.Add(new CameraPoint { X = position.X, Y = position.Y, Z = position.Z, Pitch = pitch, Roll = Roll, Yaw = yaw, Fov = Fov });
            SavePoints();
        }

        internal static void RemoveLastPoint()
        {
            if (Points.Count > 0)
            {
                Points.RemoveAt(Points.Count - 1);
                SavePoints();
            }
        }

        internal static void ClearPoints()
        {
            Points.Clear();
            SavePoints();
        }

        private static void SavePoints()
        {
            IsPlaying = false;
            SetResourceKvp(PointsKvpKey, JsonConvert.SerializeObject(Points));
        }

        /// <summary>
        /// Starts the fly-through. Returns an empty string, or what to tell the player.
        /// </summary>
        internal static string Play()
        {
            if (Points.Count < 2)
            {
                return "Add at least two camera points first.";
            }
            var center = Game.PlayerPed.Position;
            var limit = MaxDistance();
            if (limit > 0f && Points.Exists(p => center.DistanceToSquared(new Vector3(p.X, p.Y, p.Z)) > (limit + 5f) * (limit + 5f)))
            {
                return $"Some camera points are more than {limit:0} meters away from you. Move closer or clear the points.";
            }
            if (!Start())
            {
                return "The freecam can't be used right now.";
            }
            pathPosition = 0f;
            IsPlaying = true;
            return "";
        }

        internal static void StopPlaying() => IsPlaying = false;
        #endregion

        /// <summary>
        /// How far the camera may go from the player, 0 for no limit.
        /// </summary>
        private static float MaxDistance()
        {
            var value = GetSettingsFloat(Setting.vmenu_freecam_max_distance);
            return value < 0f ? DefaultMaxDistance : value;
        }

        private async Task Update()
        {
            if (Game.PlayerPed.IsDead)
            {
                Stop();
                return;
            }

            HoldPlayer();
            foreach (var control in BlockedControls)
            {
                Game.DisableControlThisFrame(0, control);
            }
            DisablePlayerFiring(Game.Player.Handle, true);

            CameraPoint view;
            if (IsPlaying)
            {
                view = CameraPath.At(Points, pathPosition, Loop);
                pathPosition += GetFrameTime() / Math.Max(0.1f, SecondsPerSection);
                var sections = CameraPath.Sections(Points.Count, Loop);
                if (pathPosition > sections)
                {
                    // A finished fly-through goes back to where the camera was before.
                    IsPlaying = Loop;
                    pathPosition -= sections;
                }
            }
            else
            {
                Move();
                view = new CameraPoint { X = position.X, Y = position.Y, Z = position.Z, Pitch = pitch, Roll = Roll, Yaw = yaw, Fov = Fov };
            }

            SetCamCoord(cam, view.X, view.Y, view.Z);
            SetCamRot(cam, view.Pitch, view.Roll, view.Yaw, 2);
            SetCamFov(cam, view.Fov);
            // Loads the world around the camera instead of around the player.
            SetFocusPosAndVel(view.X, view.Y, view.Z, 0f, 0f, 0f);

            SetCamUseShallowDofMode(cam, DepthOfField);
            if (DepthOfField)
            {
                SetCamNearDof(cam, FocusDistance * 0.7f);
                SetCamFarDof(cam, FocusDistance * 1.3f);
                SetCamDofStrength(cam, BlurStrength);
                SetUseHiDof();
            }

            if (HideHud)
            {
                HideHudAndRadarThisFrame();
            }
            else
            {
                DrawButtons();
            }
            await Task.FromResult(0);
        }

        private static void Move()
        {
            if (Game.IsPaused || IsNuiFocused() || UpdateOnscreenKeyboard() == 0)
            {
                return;
            }

            // Zoomed in, the same mouse movement should turn the camera less.
            var sensitivity = 8f * Fov / 50f;
            yaw = (yaw - (GetDisabledControlNormal(0, (int)Control.LookLeftRight) * sensitivity)) % 360f;
            pitch = MathUtil.Clamp(pitch - (GetDisabledControlNormal(0, (int)Control.LookUpDown) * sensitivity), -89f, 89f);

            var sideways = GetDisabledControlNormal(0, (int)Control.MoveLeftRight);
            var forward = -GetDisabledControlNormal(0, (int)Control.MoveUpDown);
            var up = 0f;
            if (Game.CurrentInputMode == InputMode.MouseAndKeyboard)
            {
                up += Game.IsDisabledControlPressed(0, Control.Cover) ? 1f : 0f;
                up -= Game.IsDisabledControlPressed(0, Control.MultiplayerInfo) ? 1f : 0f;
            }

            var step = Speed * GetFrameTime();
            if (Game.IsDisabledControlPressed(0, Control.Sprint))
            {
                step *= 3f;
            }
            else if (Game.IsDisabledControlPressed(0, Control.Duck))
            {
                step *= 0.25f;
            }

            var yawRadians = yaw * Math.PI / 180d;
            var pitchRadians = pitch * Math.PI / 180d;
            position += new Vector3(
                (float)((-Math.Sin(yawRadians) * Math.Cos(pitchRadians) * forward) + (Math.Cos(yawRadians) * sideways)) * step,
                (float)((Math.Cos(yawRadians) * Math.Cos(pitchRadians) * forward) + (Math.Sin(yawRadians) * sideways)) * step,
                (float)((Math.Sin(pitchRadians) * forward) + up) * step);

            var limit = MaxDistance();
            var center = Game.PlayerPed.Position;
            var distance = center.DistanceToSquared(position);
            if (limit > 0f && distance > limit * limit)
            {
                position = center + ((position - center) * (limit / (float)Math.Sqrt(distance)));
            }
        }

        #region Player
        /// <summary>
        /// Keeps the player, or the vehicle they drive, in place. A passenger doesn't stop someone else's vehicle.
        /// </summary>
        private static void HoldPlayer()
        {
            var ped = Game.PlayerPed.Handle;
            var entity = ped;
            if (IsPedInAnyVehicle(ped, false))
            {
                var vehicle = GetVehiclePedIsIn(ped, false);
                entity = GetPedInVehicleSeat(vehicle, -1) == ped ? vehicle : 0;
            }
            if (entity != frozenEntity)
            {
                ReleaseEntity();
                frozenEntity = entity;
            }
            if (entity != 0)
            {
                FreezeEntityPosition(entity, true);
            }
        }

        private static void ReleaseEntity()
        {
            // The player's own Freeze Player option is only applied once, so it has to survive this.
            var keepFrozen = frozenEntity == Game.PlayerPed.Handle && MainMenu.PlayerOptionsMenu != null && MainMenu.PlayerOptionsMenu.PlayerFrozen;
            if (frozenEntity != 0 && !keepFrozen && DoesEntityExist(frozenEntity))
            {
                FreezeEntityPosition(frozenEntity, false);
            }
            frozenEntity = 0;
        }
        #endregion

        private static void DrawButtons()
        {
            if (buttons == 0)
            {
                buttons = RequestScaleformMovie("INSTRUCTIONAL_BUTTONS");
            }
            if (!HasScaleformMovieLoaded(buttons) || IsHudHidden())
            {
                return;
            }

            BeginScaleformMovieMethod(buttons, "CLEAR_ALL");
            EndScaleformMovieMethod();
            AddButton(0, "Slow", "~INPUT_DUCK~");
            AddButton(1, "Fast", "~INPUT_SPRINT~");
            AddButton(2, "Down", "~INPUT_MULTIPLAYER_INFO~");
            AddButton(3, "Up", "~INPUT_COVER~");
            AddButton(4, "Move", "~INPUT_MOVE_LR~", "~INPUT_MOVE_UD~");
            BeginScaleformMovieMethod(buttons, "DRAW_INSTRUCTIONAL_BUTTONS");
            ScaleformMovieMethodAddParamInt(0);
            EndScaleformMovieMethod();
            DrawScaleformMovieFullscreen(buttons, 255, 255, 255, 255, 0);
        }

        private static void AddButton(int slot, string label, params string[] inputs)
        {
            BeginScaleformMovieMethod(buttons, "SET_DATA_SLOT");
            ScaleformMovieMethodAddParamInt(slot);
            foreach (var input in inputs)
            {
                PushScaleformMovieMethodParameterString(input);
            }
            PushScaleformMovieMethodParameterString(label);
            EndScaleformMovieMethod();
        }
    }
}
