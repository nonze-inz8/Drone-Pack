using System.Collections.Generic;
using UnityEngine;

namespace AtlasShahed
{
    public class ShahedLauncher : MonoBehaviour
    {
        public string specId = "shahed238";
        public Transform[] ptDrones;
        public GameObject[] seatedDrones;
        public ShahedWeapon linkedWeapon;

        public enum State { Safe, Armed, Expended }
        public State state = State.Safe;

        public int capacity { get; private set; }
        public int remaining { get; private set; }
        public int salvoCount = 1;

        Aircraft aircraft;
        Rigidbody rb;
        WheelCollider[] wheels;
        ControlInputs inputs;
        float currentKmh;
        string toast;
        float toastUntil;

        int lastFireFrame = -999;
        float lastToggleTime = -99f;

        int salvoPending;
        float nextSalvoTime;
        List<Unit> salvoTargets;
        int salvoShotIdx;

        bool postLaunchBrake;
        float postLaunchTimer;

        bool rearming;
        float rearmRemaining;
        float nextRearmCheck;

        bool altUnlockActive;
        float nextAiScanTime;
        bool wasEverLocal;
        bool isAirborneHeli;

        static GUIStyle pillStyle, btnStyle;
        static Texture2D whiteTex;

        void Start()
        {
            aircraft = GetComponentInParent<Aircraft>();
            rb = GetComponentInParent<Rigidbody>();
            if (aircraft != null)
            {
                wheels = aircraft.GetComponentsInChildren<WheelCollider>(true);
                isAirborneHeli = aircraft.GetComponentInChildren<RotorShaft>(true) != null;
                if (GameManager.IsLocalAircraft(aircraft))
                    wasEverLocal = true;
            }
            capacity = ptDrones != null ? ptDrones.Length : 1;
            remaining = capacity;
            if (linkedWeapon != null) linkedWeapon.ammo = remaining;
            Sanitize();
        }

        void Sanitize()
        {
            var root = aircraft != null ? aircraft.gameObject : null;
            foreach (var j in GetComponentsInChildren<Joint>(true)) Destroy(j);
            foreach (var b in GetComponentsInChildren<Rigidbody>(true))
            {
                if (root == null || b.gameObject != root)
                {
                    b.isKinematic = true;
                    b.detectCollisions = false;
                    Destroy(b);
                }
            }
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (root != null && c.gameObject.layer != root.layer)
                    c.gameObject.layer = root.layer;
                if (c is MeshCollider mc && !mc.convex)
                    Destroy(c);
            }
        }

        void EnsureRefs()
        {
            if (aircraft == null) aircraft = GetComponentInParent<Aircraft>();
            if (rb == null) rb = GetComponentInParent<Rigidbody>();
            if (wheels == null && aircraft != null) wheels = aircraft.GetComponentsInChildren<WheelCollider>(true);
        }

        bool IsLocal()
        {
            EnsureRefs();
            try
            {
                if (aircraft != null && GameManager.IsLocalAircraft(aircraft))
                    wasEverLocal = true;
                return aircraft != null && !aircraft.disabled && aircraft.networked && Plugin.GetLocalAliveAircraft() == aircraft;
            }
            catch { return false; }
        }

        public void LaunchSingleFromWeapon(Unit target, WeaponStation ws)
        {
            EnsureRefs();
            if (remaining <= 0)
            {
                state = State.Expended;
                return;
            }
            if (Time.time - lastToggleTime < 0.25f) return;
            lastToggleTime = Time.time;

            salvoTargets = new List<Unit>();
            if (target != null && !target.disabled) salvoTargets.Add(target);
            salvoShotIdx = 0;

            LaunchOne(false, true);
            if (ws != null)
                try { ws.AccountAmmo(); } catch { }
        }

        public void OnFireButton()
        {
            if (ShahedDrone.Controlled != null) return;

            int frame = Time.frameCount;
            bool isFreshPress = frame > lastFireFrame + 2;
            lastFireFrame = frame;

            if (!isFreshPress || Time.time - lastToggleTime < 0.28f)
                return;

            lastToggleTime = Time.time;

            if (remaining <= 0)
            {
                state = State.Expended;
                ShowToast(rearming ? $"REARMING ({rearmRemaining:F0}s)" : "NO DRONES LEFT — PARK AT BASE TO REARM");
                return;
            }

            var spec = ShahedSpec.Get(specId);
            if (spec.LaunchSpeedKmh <= 0f)
            {
                // Instant launch (Shahed-136 RATO, Strike FPV): fires immediately on the spot!
                LaunchNext();
                return;
            }

            if (state == State.Safe)
            {
                state = State.Armed;
                ShowToast($"{spec.ShortName} [{remaining}/{capacity}] ARMED — REACH {spec.LaunchSpeedKmh:F0} KM/H");
                PlaySfx("SwitchClick|ui_click", 0.7f);
            }
            else if (state == State.Armed)
            {
                state = State.Safe;
                ShowToast($"{spec.ShortName} [{remaining}/{capacity}] SAFE");
                PlaySfx("SwitchClick|ui_click", 0.5f);
            }
        }

        void ShowToast(string msg, float dur = 2.8f)
        {
            toast = msg;
            toastUntil = Time.time + dur;
        }

        void PlaySfx(string names, float vol)
        {
            var c = Plugin.Clip(names.Split('|'));
            if (c == null) return;
            var src = gameObject.AddComponent<AudioSource>();
            Plugin.Route(src);
            src.spatialBlend = 0f;
            src.volume = vol;
            src.PlayOneShot(c);
            Destroy(src, c.length + 0.2f);
        }

        void Update()
        {
            EnsureRefs();
            if (aircraft == null || aircraft.disabled) return;
            if (!IsLocal())
            {
                if (!wasEverLocal && aircraft.networked && !GameManager.IsLocalAircraft(aircraft))
                    TickAiLauncher();
                return;
            }
            if (Plugin.IsMenuOrMapOpen()) return;

            // Process staggered salvo launches (1.5s apart)
            if (salvoPending > 0 && remaining > 0 && Time.time >= nextSalvoTime)
            {
                salvoPending--;
                nextSalvoTime = Time.time + 1.5f;
                LaunchOne(false);
                if (salvoPending == 0)
                {
                    postLaunchBrake = true;
                    postLaunchTimer = 3.5f;
                }
            }
        }

        void FixedUpdate()
        {
            if (aircraft == null || rb == null || !aircraft.networked || aircraft.disabled) return;
            if (inputs == null) inputs = aircraft.GetInputs();

            currentKmh = Mathf.Max(0f, Vector3.Dot(rb.velocity, aircraft.transform.forward) * 3.6f);

            bool droneControlled = ShahedDrone.Controlled != null && ShahedDrone.Controlled.Owner == aircraft;
            if (!isAirborneHeli && (postLaunchBrake || droneControlled))
            {
                if (postLaunchTimer > 0f) postLaunchTimer -= Time.fixedDeltaTime;
                float driveIn = (!droneControlled && inputs != null) ? Mathf.Abs(inputs.throttle + inputs.pitch) : 0f;
                if (!droneControlled && postLaunchTimer <= 0f && driveIn > 0.15f)
                {
                    postLaunchBrake = false;
                }
                else
                {
                    if (wheels != null)
                    {
                        foreach (var w in wheels)
                        {
                            if (w == null) continue;
                            w.motorTorque = 0f;
                            w.brakeTorque = 85000f;
                        }
                    }
                    if (rb.velocity.magnitude > 0.15f)
                        rb.velocity = Vector3.MoveTowards(rb.velocity, Vector3.zero, 28f * Time.fixedDeltaTime);
                    else
                        rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.MoveTowards(rb.angularVelocity, Vector3.zero, 8f * Time.fixedDeltaTime);
                }
            }

            // Base rearming whenever remaining < capacity and parked near friendly Airbase/Rearmer
            if (remaining < capacity)
            {
                if (Time.time >= nextRearmCheck)
                {
                    nextRearmCheck = Time.time + 0.5f;
                    bool stopped = rb.velocity.magnitude < 1.2f;
                    bool nearBase = stopped && IsNearFriendlyRearm();
                    if (!nearBase)
                    {
                        rearming = false;
                        rearmRemaining = Plugin.RearmSeconds.Value;
                    }
                    else if (!rearming)
                    {
                        rearming = true;
                        rearmRemaining = Plugin.RearmSeconds.Value;
                    }
                }
                if (rearming)
                {
                    rearmRemaining -= Time.fixedDeltaTime;
                    if (rearmRemaining <= 0f)
                    {
                        RearmOne();
                    }
                }
            }
            else
            {
                rearming = false;
            }

            var spec = ShahedSpec.Get(specId);
            if (state != State.Armed || remaining <= 0 || droneControlled || spec.LaunchSpeedKmh <= 0f) return;

            float req = spec.LaunchSpeedKmh;
            float drive = inputs != null ? Mathf.Clamp(inputs.throttle + inputs.pitch, -1f, 1f) : 0f;
            if (drive > 0.2f && currentKmh > 25f && currentKmh < req + 15f)
            {
                rb.AddForce(aircraft.transform.forward * (2.8f * drive), ForceMode.Acceleration);
            }

            if (currentKmh >= req)
            {
                LaunchNext();
            }
        }

        bool IsNearFriendlyRearm()
        {
            try
            {
                Vector3 p = aircraft.transform.position;
                foreach (var r in FindObjectsOfType<Rearmer>())
                {
                    if (r == null || r.Unit == null || r.Unit.disabled) continue;
                    if (aircraft.NetworkHQ != null && r.Unit.NetworkHQ != null && r.Unit.NetworkHQ != aircraft.NetworkHQ) continue;
                    float rng = Mathf.Max(180f, r.Range);
                    if (Vector3.Distance(p, r.transform.position) <= rng) return true;
                }
                foreach (var ab in FindObjectsOfType<Airbase>())
                {
                    if (ab == null) continue;
                    if (aircraft.NetworkHQ != null && ab.CurrentHQ != null && ab.CurrentHQ != aircraft.NetworkHQ) continue;
                    if (Vector3.Distance(p, ab.transform.position) <= 350f) return true;
                }
            }
            catch { }
            return false;
        }

        void RearmOne()
        {
            if (remaining >= capacity) { rearming = false; return; }
            int idx = remaining;
            remaining++;
            if (linkedWeapon != null) linkedWeapon.ammo = remaining;
            if (seatedDrones != null && idx >= 0 && idx < seatedDrones.Length && seatedDrones[idx] != null)
                seatedDrones[idx].SetActive(true);
            if (state == State.Expended) state = State.Safe;
            rearmRemaining = Plugin.RearmSeconds.Value;
            PlaySfx("SwitchClick|ui_click", 0.85f);
            ShowToast($"{ShahedSpec.Get(specId).ShortName} REARMED [{remaining}/{capacity}]", 2.5f);
            if (remaining >= capacity) rearming = false;
        }

        public static void ZeroTruckThrottle(Aircraft ac)
        {
            if (ac == null) return;
            try
            {
                var inp = ac.GetInputs();
                if (inp != null)
                {
                    inp.throttle = 0f;
                    inp.brake = 1f;
                }
                if (ac.pilots != null)
                {
                    float zeroThr = PlayerSettings.throttleUseNegative ? -1f : 0f;
                    foreach (var p in ac.pilots)
                    {
                        if (p == null) continue;
                        var ps = R.Get<object>(p, "playerState") ?? R.Get<object>(p, "currentState");
                        if (ps != null && ps.GetType().Name.Contains("PilotPlayerState"))
                            R.Set(ps, "simulatedThrottle", zeroThr);
                    }
                }
            }
            catch { }
        }

        void LaunchNext()
        {
            ZeroTruckThrottle(aircraft);
            // Collect & sort pre-selected map/HUD targets by distance (closest first)
            salvoTargets = new List<Unit>();
            salvoShotIdx = 0;
            try
            {
                if (aircraft != null && aircraft.weaponManager != null)
                {
                    var raw = R.Get<List<Unit>>(aircraft.weaponManager, "targetList");
                    if (raw != null)
                    {
                        foreach (var u in raw)
                            if (u != null && !u.disabled && !salvoTargets.Contains(u)) salvoTargets.Add(u);
                        Vector3 p = aircraft.transform.position;
                        salvoTargets.Sort((a, b) => Vector3.SqrMagnitude(a.transform.position - p).CompareTo(Vector3.SqrMagnitude(b.transform.position - p)));
                    }
                }
            }
            catch { }

            int toLaunch = Mathf.Clamp(salvoCount, 1, remaining);
            LaunchOne(!isAirborneHeli);
            if (toLaunch > 1 && remaining > 0)
            {
                salvoPending = Mathf.Min(toLaunch - 1, remaining);
                nextSalvoTime = Time.time + 1.5f;
                postLaunchBrake = false;
            }
            else
            {
                salvoPending = 0;
                postLaunchBrake = true;
                postLaunchTimer = 3.5f;
            }
        }

        void TickAiLauncher()
        {
            if (remaining <= 0 || !aircraft.networked || Time.time < nextAiScanTime) return;
            nextAiScanTime = Time.time + 5.5f;
            if (aircraft.NetworkHQ == null || UnitRegistry.allUnits == null) return;

            Unit best = null;
            float bestD2 = 16000f * 16000f;
            Vector3 myPos = aircraft.transform.position;
            foreach (var u in UnitRegistry.allUnits)
            {
                if (u == null || u.disabled || u.NetworkHQ == null || u.NetworkHQ == aircraft.NetworkHQ) continue;
                if (u is Missile) continue;
                float d2 = (u.transform.position - myPos).sqrMagnitude;
                if (d2 < 450f * 450f || d2 >= bestD2) continue;
                bestD2 = d2;
                best = u;
            }
            if (best != null)
            {
                salvoTargets = new List<Unit> { best };
                salvoShotIdx = 0;
                LaunchOne(false, false);
            }
        }

        void LaunchOne(bool takeCamera, bool playerOwned = true)
        {
            var spec = ShahedSpec.Get(specId);
            int idx = remaining - 1;
            remaining--;
            if (linkedWeapon != null) linkedWeapon.ammo = remaining;
            state = remaining > 0 ? State.Safe : State.Expended;

            if (seatedDrones != null && idx >= 0 && idx < seatedDrones.Length && seatedDrones[idx] != null)
                seatedDrones[idx].SetActive(false);

            Transform pt = (ptDrones != null && idx >= 0 && idx < ptDrones.Length) ? ptDrones[idx] : null;
            Vector3 pos = pt != null ? pt.position : transform.position + Vector3.up * 2.2f;
            Quaternion rot = (spec.IsQuad || isAirborneHeli)
                ? Quaternion.LookRotation(aircraft.transform.forward, Vector3.up)
                : (pt != null ? pt.rotation : transform.rotation * Quaternion.Euler(-26f, 0f, 0f));
            Vector3 initVel = rb != null ? rb.velocity : Vector3.zero;
            if (isAirborneHeli)
            {
                if (spec.IsQuad)
                {
                    pos += Vector3.down * 0.65f;
                    initVel += Vector3.down * 5.0f;
                }
                else
                {
                    pos += (rot * Vector3.forward) * 1.0f + Vector3.down * 0.5f;
                    initVel += (rot * Vector3.forward) * 24f + Vector3.down * 1.5f;
                }
            }
            else if (spec.IsQuad)
                initVel += Vector3.up * 5.0f;
            else if (spec.LaunchSpeedKmh <= 0f)
                initVel += (rot * Vector3.forward) * 32f;

            Unit assigned = (salvoTargets != null && salvoShotIdx < salvoTargets.Count) ? salvoTargets[salvoShotIdx] : null;
            salvoShotIdx++;

            Missile host = null;
            GameObject go = null;
            try
            {
                if (ShahedBuilder.MissilePrefabs.TryGetValue(spec.Id, out var prefab) && prefab != null && NetworkSceneSingleton<Spawner>.i != null)
                {
                    host = NetworkSceneSingleton<Spawner>.i.SpawnMissile(prefab, pos, rot, initVel, assigned, aircraft);
                    if (host != null) go = host.gameObject;
                }
            }
            catch (System.Exception e)
            {
                Plugin.WarnOnce("SpawnMissile fallback: " + e.Message);
            }

            if (go == null)
            {
                go = new GameObject("Drone_Live_" + spec.Id) { layer = Plugin.VehicleLayer };
                if (Datum.origin != null) go.transform.SetParent(Datum.origin, true);
                go.transform.SetPositionAndRotation(pos, rot);
                Plugin.pack.Build(spec.PackGroup, go.transform, Plugin.VehicleLayer);
            }

            var drone = go.AddComponent<ShahedDrone>();
            drone.Init(aircraft, host, spec, initVel, Plugin.ClimbSeconds.Value, takeCamera, playerOwned, isAirborneHeli);
            if (assigned != null)
            {
                drone.LockUnitTarget(assigned);
                drone.autoMode = true;
            }

            if (playerOwned)
            {
                if (spec.Audio == DroneAudioKind.Jet || spec.HasRato)
                {
                    PlaySfx("MissileLaunch_MedFast|MissileLaunch_SmallFast|rocketlaunch", 1.0f);
                }
                else if (!spec.IsQuad)
                {
                    var cat = ShahedAudio.CatapultLaunch();
                    if (cat != null)
                    {
                        var src = gameObject.AddComponent<AudioSource>();
                        Plugin.Route(src);
                        src.spatialBlend = 0f;
                        src.volume = 0.85f;
                        src.PlayOneShot(cat);
                        Destroy(src, cat.length + 0.2f);
                    }
                }
                ShowToast($"{spec.ShortName} #{drone.DroneIndex} LAUNCHED — CLIMBING", 2.5f);
            }
        }

        bool IsSelectedStation()
        {
            if (!isAirborneHeli) return true;
            try
            {
                var wm = aircraft != null ? aircraft.weaponManager : null;
                var st = wm != null ? wm.currentWeaponStation : null;
                if (st == null || st.WeaponInfo == null) return false;
                if (st.WeaponInfo.weaponName != ShahedSpec.Get(specId).Name) return false;
                // Only the first matching launcher with ammo (or first overall) draws the HUD bar
                var all = aircraft.GetComponentsInChildren<ShahedLauncher>(false);
                ShahedLauncher primary = null;
                foreach (var l in all)
                {
                    if (l != null && l.specId == specId)
                    {
                        if (l.remaining > 0) { primary = l; break; }
                        if (primary == null) primary = l;
                    }
                }
                return primary == this;
            }
            catch { return true; }
        }

        void OnGUI()
        {
            if (!IsLocal() || aircraft.disabled) return;
            if (Plugin.IsMenuOrMapOpen()) return;
            if (ShahedDrone.Controlled != null) return;
            if (!IsSelectedStation()) return;

            if (whiteTex == null) { whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply(); }
            if (pillStyle == null)
            {
                pillStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                pillStyle.normal.textColor = Color.white;
                btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold };
            }

            float W = Screen.width, H = Screen.height;
            if (!string.IsNullOrEmpty(toast) && Time.time < toastUntil)
            {
                var tr = new Rect(W * 0.5f - 230f, H * 0.16f, 460f, 28f);
                DrawRect(tr, new Color(0.03f, 0.05f, 0.07f, 0.84f));
                GUI.Label(tr, toast, pillStyle);
            }

            if (capacity > 1 && remaining > 0)
            {
                float btnW = capacity > 10 ? 22f : (capacity > 6 ? 24f : 30f);
                float step = capacity > 10 ? 24f : (capacity > 6 ? 27f : 34f);
                float sw = 104f + capacity * step, sh = 26f;
                var sr = new Rect(W * 0.5f - sw * 0.5f, H - 104f, sw, sh);
                DrawRect(sr, new Color(0.02f, 0.04f, 0.05f, 0.82f));
                DrawFrame(sr, new Color(0.25f, 0.85f, 0.95f, 0.55f), 1f);
                pillStyle.normal.textColor = new Color(0.85f, 0.95f, 1f, 1f);
                GUI.Label(new Rect(sr.x + 6f, sr.y, 92f, sh), "SALVO [ALT]:", pillStyle);
                var oldBg = GUI.backgroundColor;
                for (int c = 1; c <= capacity; c++)
                {
                    GUI.backgroundColor = salvoCount == c ? new Color(0.22f, 0.94f, 0.34f, 1f) : Color.white;
                    if (GUI.Button(new Rect(sr.x + 100f + (c - 1) * step, sr.y + 3f, btnW, 20f), c.ToString(), btnStyle))
                        salvoCount = c;
                }
                GUI.backgroundColor = oldBg;
            }

            var spec = ShahedSpec.Get(specId);
            if (state == State.Safe || state == State.Armed || rearming)
            {
                float bw = 320f, bh = (state == State.Armed || rearming) ? 42f : 26f;
                var r = new Rect(W * 0.5f - bw * 0.5f, H - 72f, bw, bh);
                DrawRect(r, new Color(0.02f, 0.04f, 0.05f, 0.84f));
                Color border = state == State.Armed
                    ? new Color(1f, 0.65f, 0.15f, 0.95f)
                    : (rearming ? new Color(0.25f, 0.92f, 0.45f, 0.95f) : new Color(0.25f, 0.85f, 0.95f, 0.7f));
                DrawFrame(r, border, 1.5f);

                if (state == State.Armed)
                {
                    float req = Mathf.Max(1f, spec.LaunchSpeedKmh);
                    float frac = Mathf.Clamp01(currentKmh / req);
                    pillStyle.normal.textColor = new Color(1f, 0.82f, 0.25f, 1f);
                    GUI.Label(new Rect(r.x, r.y + 2f, r.width, 20f), $"{spec.ShortName} [{remaining}/{capacity}] ARMED — {currentKmh:F0} / {req:F0} KM/H", pillStyle);
                    var barBg = new Rect(r.x + 12f, r.y + 25f, r.width - 24f, 8f);
                    DrawRect(barBg, new Color(1f, 1f, 1f, 0.15f));
                    DrawRect(new Rect(barBg.x, barBg.y, barBg.width * frac, barBg.height), border);
                }
                else if (rearming)
                {
                    float total = Mathf.Max(1f, Plugin.RearmSeconds.Value);
                    float frac = Mathf.Clamp01(1f - rearmRemaining / total);
                    pillStyle.normal.textColor = new Color(0.35f, 1f, 0.55f, 1f);
                    GUI.Label(new Rect(r.x, r.y + 2f, r.width, 20f), $"REARMING {spec.ShortName} [{remaining}/{capacity}]: {rearmRemaining:F0}s", pillStyle);
                    var barBg = new Rect(r.x + 12f, r.y + 25f, r.width - 24f, 8f);
                    DrawRect(barBg, new Color(1f, 1f, 1f, 0.15f));
                    DrawRect(new Rect(barBg.x, barBg.y, barBg.width * frac, barBg.height), border);
                }
                else
                {
                    pillStyle.normal.textColor = new Color(0.85f, 0.95f, 1f, 1f);
                    string actionTxt = spec.LaunchSpeedKmh <= 0f ? "READY  [FIRE TO LAUNCH]" : "SAFE  [FIRE TO ARM]";
                    GUI.Label(r, $"{spec.ShortName} [{remaining}/{capacity}]: {actionTxt}", pillStyle);
                }
                pillStyle.normal.textColor = Color.white;
            }
        }

        static void DrawRect(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = o; }
        static void DrawFrame(Rect r, Color c, float w)
        {
            DrawRect(new Rect(r.x, r.y, r.width, w), c);
            DrawRect(new Rect(r.x, r.yMax - w, r.width, w), c);
            DrawRect(new Rect(r.x, r.y, w, r.height), c);
            DrawRect(new Rect(r.xMax - w, r.y, w, r.height), c);
        }
    }
}
