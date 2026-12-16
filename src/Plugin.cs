using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AtlasShahed
{
    [BepInPlugin(GUID, "NONZE_DRONE_pack", VERSION)]
    [BepInDependency("ddsd.atlas8x8", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "nonze.dronepack";
        public const string VERSION = "1.0.0";

        public static ManualLogSource Log;
        public static Pack pack;
        public static int VehicleLayer;

        public static ConfigEntry<float> LaunchSpeedKmh;
        public static ConfigEntry<float> ClimbSeconds;
        public static ConfigEntry<float> WarheadYield;
        public static ConfigEntry<float> RearmSeconds;

        static readonly HashSet<string> warned = new HashSet<string>();
        public static void Warn(string s) { Log?.LogWarning(s); }
        public static void WarnOnce(string s) { if (warned.Add(s)) Log?.LogWarning(s); }

        public static bool IsMenuOrMapOpen()
        {
            try
            {
                if (DynamicMap.mapMaximized || Time.timeScale < 0.01f || GameplayUI.GameIsPaused) return true;
            }
            catch { }
            return false;
        }

        public static Aircraft GetLocalAliveAircraft()
        {
            try
            {
                var hud = SceneSingleton<CombatHUD>.i;
                var ac = hud != null ? hud.aircraft : null;
                if (ac != null && !ac.disabled && ac.networked && GameManager.IsLocalAircraft(ac))
                    return ac;
            }
            catch { }
            return null;
        }

        void Awake()
        {
            Log = Logger;
            LaunchSpeedKmh = Config.Bind("Launch", "LaunchSpeedKmh", 80f, new ConfigDescription("Vehicle speed (km/h) required to launch the armed Shahed-238.", new AcceptableValueRange<float>(45f, 115f)));
            ClimbSeconds = Config.Bind("Launch", "ClimbSeconds", 3.0f, new ConfigDescription("Auto-climb seconds before camera switches to the Shahed-238.", new AcceptableValueRange<float>(1.5f, 6.0f)));
            WarheadYield = Config.Bind("Drone", "WarheadYield", 160f, new ConfigDescription("Warhead blast yield.", new AcceptableValueRange<float>(40f, 500f)));
            RearmSeconds = Config.Bind("Launch", "RearmSeconds", 20f, new ConfigDescription("Seconds to rearm each Shahed-238 at a friendly airbase/rearmer.", new AcceptableValueRange<float>(5f, 60f)));

            var h = new Harmony(GUID);
            var after = new HarmonyMethod(typeof(Plugin), nameof(EncPostfix))
            {
                priority = Priority.Last,
                after = new[] { "com.nikkorap.blueprinter", "ddsd.atlas8x8" }
            };
            Try(() => h.Patch(AccessTools.Method(typeof(Encyclopedia), "AfterLoad", Type.EmptyTypes), postfix: after), "encyclopedia");
            Try(() => h.Patch(AccessTools.Method(typeof(WeaponManager), "Fire", Type.EmptyTypes), prefix: new HarmonyMethod(typeof(Plugin), nameof(FirePrefix))), "fire");
            Try(() => h.Patch(AccessTools.Method(typeof(CameraStateManager), "LateUpdate", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(Plugin), nameof(CamLatePostfix))), "cam");
            Try(() => h.Patch(AccessTools.Method(typeof(Aircraft), "GetInputs", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(Plugin), nameof(GetInputsPostfix))), "inputs");
            Try(() => h.Patch(AccessTools.Method(typeof(Missile), "FixedUpdate", Type.EmptyTypes), prefix: new HarmonyMethod(typeof(Plugin), nameof(MissileFUPrefix))), "missile_fu");

            var guiGo = new GameObject("AtlasShahed_GUI");
            DontDestroyOnLoad(guiGo);
            guiGo.hideFlags = HideFlags.HideAndDontSave;
            guiGo.AddComponent<ShahedGui>();

            Log.LogInfo("NONZE_DRONE_pack " + VERSION + " loaded");
        }

        static void Try(Action a, string n)
        {
            try { a(); } catch (Exception e) { Log.LogWarning("patch " + n + " failed: " + e.Message); }
        }

        static bool built;
        static void EncPostfix(Encyclopedia __instance)
        {
            if (built) return;
            built = true;
            try { ShahedBuilder.Build(__instance); }
            catch (Exception e) { Log.LogError("AtlasShahed build failed: " + e); }
        }

        static bool FirePrefix(WeaponManager __instance)
        {
            try
            {
                if (ShahedDrone.Controlled != null) return false;
                if (__instance == null) return true;
                var ac = __instance.GetComponentInParent<Aircraft>();
                if (ac == null) return true;
                // Helicopters / aircraft use native WeaponManager.Fire() -> GearSafety + ShahedWeapon.Fire()
                if (ac.GetComponentInChildren<RotorShaft>(true) != null) return true;
                var launchers = ac.GetComponentsInChildren<ShahedLauncher>(false);
                if (launchers == null || launchers.Length == 0) return true;

                var st = __instance.currentWeaponStation;
                string stWeaponName = st != null && st.WeaponInfo != null ? (st.WeaponInfo.weaponName ?? "") : "";
                ShahedLauncher chosen = null;
                if (!string.IsNullOrEmpty(stWeaponName))
                {
                    foreach (var l in launchers)
                    {
                        if (l == null) continue;
                        if (ShahedSpec.Get(l.specId).Name == stWeaponName)
                        {
                            if (l.remaining > 0) { chosen = l; break; }
                            if (chosen == null) chosen = l;
                        }
                    }
                }
                if (chosen == null)
                {
                    // If helicopter/aircraft has normal weapons selected (guns/rockets/missiles), let game fire them!
                    if (ac.GetComponentInChildren<RotorShaft>(true) != null) return true;
                    chosen = launchers.FirstOrDefault(l => l != null && l.remaining > 0) ?? launchers[0];
                }
                if (chosen == null) return true;
                chosen.OnFireButton();
                return false;
            }
            catch (Exception e)
            {
                WarnOnce("fire prefix: " + e.Message);
                return true;
            }
        }

        static void GetInputsPostfix(Aircraft __instance, ControlInputs __result)
        {
            try
            {
                if (__result == null || ShahedDrone.Controlled == null) return;
                if (__instance == ShahedDrone.Controlled.Owner)
                {
                    if (__instance.GetComponentInChildren<RotorShaft>(true) != null) return;
                    __result.throttle = 0f;
                    __result.pitch = 0f;
                    __result.yaw = 0f;
                    __result.roll = 0f;
                    __result.brake = 1f;
                }
            }
            catch { }
        }

        static bool MissileFUPrefix(Missile __instance)
        {
            return __instance == null || !ShahedDrone.ManagedMissiles.Contains(__instance);
        }

        static void CamLatePostfix(CameraStateManager __instance)
        {
            try
            {
                var d = ShahedDrone.Controlled;
                if (d != null && d.HasCamera)
                {
                    __instance.CheckOriginShift();
                    d.UpdateCamera(__instance);
                }
            }
            catch (Exception e)
            {
                WarnOnce("cam postfix: " + e.Message);
            }
        }

        static UnityEngine.Audio.AudioMixerGroup sfxGroup; static bool groupSearched;
        public static void Route(AudioSource a)
        {
            if (a == null) return;
            if (!groupSearched)
            {
                groupSearched = true;
                try
                {
                    var count = new Dictionary<UnityEngine.Audio.AudioMixerGroup, int>();
                    foreach (var s in Resources.FindObjectsOfTypeAll<AudioSource>())
                    {
                        var g = s != null ? s.outputAudioMixerGroup : null; if (g == null) continue;
                        var n = g.name.ToLowerInvariant();
                        if (n.Contains("music") || n.Contains("ui") || n.Contains("voice") || n.Contains("radio")) continue;
                        count[g] = (count.TryGetValue(g, out var c) ? c : 0) + 1;
                    }
                    sfxGroup = count.Keys.FirstOrDefault(g => g.name.ToLowerInvariant().Contains("sfx") || g.name.ToLowerInvariant().Contains("effect"))
                               ?? count.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
                }
                catch { }
                if (sfxGroup == null) groupSearched = false;
            }
            if (sfxGroup != null) a.outputAudioMixerGroup = sfxGroup;
        }

        static Dictionary<string, AudioClip> clipMap;
        public static AudioClip Clip(params string[] names)
        {
            if (clipMap == null)
            {
                clipMap = new Dictionary<string, AudioClip>();
                foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>())
                    if (c != null && !clipMap.ContainsKey(c.name)) clipMap[c.name] = c;
            }
            foreach (var n in names)
            {
                if (clipMap.TryGetValue(n, out var c) && c != null) return c;
            }
            clipMap = null;
            return null;
        }
    }
}
