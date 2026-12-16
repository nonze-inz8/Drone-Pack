using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AtlasShahed
{
    public class ShahedDrone : MonoBehaviour
    {
        public static readonly List<ShahedDrone> All = new List<ShahedDrone>();
        public static readonly HashSet<Missile> ManagedMissiles = new HashSet<Missile>();
        public static ShahedDrone Controlled { get; private set; }
        static int nextDroneIndex = 1;
        static readonly System.Reflection.MethodInfo M_UpdateGridNow = HarmonyLib.AccessTools.Method(typeof(Unit), "UpdateGridNow");

        public static GameObject TerrainFx, ArmorFx, WaterFx, AirFx;

        public enum Phase { AutoClimb, PlayerControl, ImpactHold }
        public enum CamMode { NoseFPV, Chase }
        public enum SensorMode { CCD = 0, WHOT = 1, BHOT = 2 }

        public int DroneIndex { get; private set; }
        public DroneSpec Spec { get; private set; }
        public Aircraft Owner => owner;
        public bool IsPlayerOwned { get; private set; } = true;
        public bool WasShotDown { get; private set; }
        public float JamLevel { get; private set; }
        public bool IsJammedLost { get; private set; }
        bool insDriftApplied;
        Vector3 insDriftOffset;
        float lastNativeJamTime = -99f;
        float nextGridTime;
        float nextJamScanTime;
        float nextTargetSyncTime;
        bool armedHost;

        public Phase phase = Phase.AutoClimb;
        public CamMode camMode = CamMode.NoseFPV;
        public SensorMode sensorMode = SensorMode.CCD;
        public bool autoMode = false;
        public float autoAltM = 15f;
        public bool isGoAround { get; private set; }
        public bool HasCamera { get; private set; }
        bool autoTakeCamera = true;
        float goAroundHdg;

        public float currentSpeedMs { get; private set; }
        public float fuel01 { get; private set; } = 1f;
        public float flightTime { get; private set; }

        public bool hasWaypoint;
        public Unit waypointUnit;
        Transform waypointAnchor;
        Transform impactAnchor;

        public bool hasHeadingCmd;
        public float cmdHeadingDeg;
        public float cmdPitchDeg;
        bool isAirLaunched;

        public float headingDeg { get; private set; }
        public float pitchDeg { get; private set; }
        public float rollDeg { get; private set; }
        float rollRate;
        float pitchRate;

        float targetFov = 62f;
        float zoomFov = 62f;
        float chaseDist = 5.5f;
        public float ZoomFactor => 62f / Mathf.Max(5f, zoomFov);
        float gimbalYaw, gimbalPitch;

        public RenderTexture targetMonRT;
        Camera targetMonCam;

        const int ThermalLayer = 0;
        GameObject thermalVolGo;
        Volume thermalVol;
        ColorAdjustments thermalCA;
        bool thermalHooked, fogOverride, fogWas;
        int savedVolMask;
        bool volMaskSaved;

        Aircraft owner;
        Missile hostMissile;
        Collider[] hostColliders;
        bool hostCollidersEnabled;
        float climbDuration = 3.0f;
        float impactTimer;
        Transform ptExhaust, ptCamFpv, propSpin;
        readonly List<Transform> quadRotors = new List<Transform>();
        readonly List<(Transform tr, Vector3 foldedPos, Vector3 deployedPos, Quaternion foldedRot, Quaternion deployedRot, Vector3 foldedScale, Vector3 deployedScale)> wingFolds
            = new List<(Transform, Vector3, Vector3, Quaternion, Quaternion, Vector3, Vector3)>();
        ParticleSystem flamePs, smokePs;
        Light jetGlow;
        AudioSource jetAudio;

        Vector3 camSmoothPos;
        Quaternion camSmoothRot;
        bool camInit;
        float savedFov = 65f;
        bool fovSaved;

        // Tactical map purple icon
        GameObject mapIconGo;
        RectTransform mapIconRt;
        static Sprite mapSprite;

        public float MaxFuelSeconds = 420f;

        public void Init(Aircraft ownerAc, Missile host, DroneSpec spec, Vector3 initVel, float climbSec, bool takeCamera = true, bool playerOwned = true, bool airLaunched = false)
        {
            All.Add(this);
            DroneIndex = nextDroneIndex++;
            owner = ownerAc;
            hostMissile = host;
            Spec = spec ?? ShahedSpec.All[0];
            IsPlayerOwned = playerOwned;
            isAirLaunched = airLaunched;
            autoAltM = Mathf.Clamp(Spec.AutoAltM, Spec.MinAutoAltM, Spec.MaxAutoAltM);
            if (isAirLaunched)
            {
                float agl = Mathf.Clamp(transform.position.y - SampleGroundY(transform.position), 60f, 250f);
                autoAltM = Mathf.Max(autoAltM, agl);
                autoMode = true;
            }
            MaxFuelSeconds = Spec.FuelSec;
            climbDuration = isAirLaunched ? (Spec.IsQuad ? 0.55f : 0.65f) : ((Spec != null && Spec.IsQuad) ? 2.2f : Mathf.Max(1.0f, climbSec));
            autoTakeCamera = takeCamera && playerOwned;
            currentSpeedMs = (Spec != null && Spec.IsQuad) ? Mathf.Max(8f, initVel.magnitude) : Mathf.Max(36f, initVel.magnitude + 10f);

            if (hostMissile != null)
            {
                ManagedMissiles.Add(hostMissile);
                foreach (var sk in hostMissile.GetComponentsInChildren<MissileSeeker>(true))
                    sk.enabled = false;
                foreach (var a in hostMissile.GetComponentsInChildren<AudioSource>(true))
                    if (a != jetAudio) Destroy(a);
                foreach (var nt in hostMissile.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (nt != null && nt.GetType().Name.Contains("NetworkTransform"))
                        nt.enabled = false;
                }
                if (hostMissile.rb != null)
                {
                    hostMissile.rb.useGravity = false;
                    hostMissile.rb.isKinematic = false;
                    hostMissile.rb.drag = 0f;
                    hostMissile.rb.angularDrag = 0f;
                    hostMissile.rb.constraints = RigidbodyConstraints.FreezeRotation;
                    hostMissile.rb.interpolation = RigidbodyInterpolation.Interpolate;
                    hostMissile.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    hostMissile.rb.velocity = initVel;
                }
                hostColliders = hostMissile.GetComponentsInChildren<Collider>(true);
                if (owner != null)
                {
                    var ownerCols = owner.GetComponentsInChildren<Collider>(true);
                    foreach (var c1 in hostColliders)
                    {
                        if (c1 == null) continue;
                        c1.enabled = false; // re-enabled after 1.0s clear of launcher
                        foreach (var c2 in ownerCols)
                            if (c2 != null) Physics.IgnoreCollision(c1, c2, true);
                    }
                }
                hostMissile.RCS = Spec.Rcs;
                R.Set(hostMissile, "visibility", Spec.VisibleRange);
                hostMissile.onDisableUnit += OnHostShotDown;
                hostMissile.onJam += OnHostJammed;
            }

            var wa = new GameObject("SHD_WaypointAnchor");
            if (Datum.origin != null) wa.transform.SetParent(Datum.origin, true);
            waypointAnchor = wa.transform;

            var ia = new GameObject("SHD_ImpactAnchor");
            if (Datum.origin != null) ia.transform.SetParent(Datum.origin, true);
            impactAnchor = ia.transform;

            Vector3 fwd = transform.forward;
            headingDeg = Mathf.Repeat(Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 360f);
            pitchDeg = Mathf.Asin(Mathf.Clamp(fwd.y, -0.99f, 0.99f)) * Mathf.Rad2Deg;
            rollDeg = 0f;

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "pt_exhaust") ptExhaust = t;
                else if (t.name == "pt_cam_fpv") ptCamFpv = t;
                else if (t.name == "prop_spin") propSpin = t;
                else if (t.name.StartsWith("quad_rotor_")) quadRotors.Add(t);
                else if (Spec != null && Spec.HasFoldingWings && (t.name.StartsWith("wing_f_") || t.name.StartsWith("wing_r_")))
                {
                    Vector3 depPos = t.localPosition;
                    Vector3 foldPos = new Vector3(0f, 0f, depPos.z);
                    Quaternion depRot = t.localRotation;
                    Vector3 rDir = new Vector3(depPos.x, depPos.y, 0f).normalized;
                    Quaternion foldRot = rDir.sqrMagnitude > 0.01f
                        ? Quaternion.FromToRotation(rDir, Vector3.back) * depRot
                        : depRot;
                    Vector3 depScale = t.localScale;
                    Vector3 foldScale = depScale * 0.16f;
                    t.localPosition = foldPos;
                    t.localRotation = foldRot;
                    t.localScale = foldScale;
                    wingFolds.Add((t, foldPos, depPos, foldRot, depRot, foldScale, depScale));
                }
            }

            InitTargetMonitor();
            InitThermal();
            StartJetFx();
            StartJetAudio();
        }

        public static void SwitchToDrone(ShahedDrone d)
        {
            if (d == null || d.phase == Phase.ImpactHold) return;
            if (Controlled == d) return;
            if (Controlled != null) Controlled.ReleaseCamera(false);
            if (d.phase == Phase.AutoClimb) d.phase = Phase.PlayerControl;
            d.AcquireCamera();
        }

        public static void SwitchToTruck()
        {
            if (Controlled != null)
                Controlled.ReleaseCamera(true);
        }

        public static void SpectateDrone(ShahedDrone d)
        {
            if (d == null || d.phase == Phase.ImpactHold || d.hostMissile == null) return;
            if (Controlled != null) Controlled.ReleaseCamera(false);
            var csm = CameraStateManager.i;
            if (csm != null)
            {
                csm.SetFollowingUnit(d.hostMissile);
                if (csm.orbitState != null)
                    csm.SwitchState(csm.orbitState);
            }
        }

        public static void CheckMapIconClick()
        {
            if (!DynamicMap.mapMaximized || !Input.GetMouseButtonDown(0) || All.Count == 0) return;
            var map = SceneSingleton<DynamicMap>.i;
            if (map == null || map.iconLayer == null) return;

            var canvas = map.iconLayer.GetComponentInParent<Canvas>();
            Camera canvasCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
            Vector2 mpos = Input.mousePosition;

            ShahedDrone best = null;
            float bestDist = 24f;
            for (int i = 0; i < All.Count; i++)
            {
                var d = All[i];
                if (d == null || d.phase == Phase.ImpactHold || d.mapIconRt == null || d.mapIconGo == null || !d.mapIconGo.activeInHierarchy)
                    continue;
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(canvasCam, d.mapIconRt.position);
                float dist = Vector2.Distance(mpos, sp);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = d;
                }
            }

            if (best != null)
            {
                try { map.Minimize(); } catch { }
                if (best.IsPlayerOwned && Plugin.GetLocalAliveAircraft() != null)
                    SwitchToDrone(best);
                else
                    SpectateDrone(best);
            }
        }

        public Vector3 GetWaypointPos()
        {
            Vector3 p;
            if (waypointUnit != null && !waypointUnit.disabled)
                p = waypointUnit.transform.position;
            else
                p = waypointAnchor != null ? waypointAnchor.position : transform.position + transform.forward * 1000f;
            if (insDriftApplied) p += insDriftOffset;
            return p;
        }

        public string GetTargetName()
        {
            if (waypointUnit != null && !waypointUnit.disabled)
            {
                try
                {
                    if (waypointUnit.definition != null && !string.IsNullOrEmpty(waypointUnit.definition.unitName))
                        return waypointUnit.definition.unitName.ToUpperInvariant();
                }
                catch { }
                return waypointUnit.name.ToUpperInvariant();
            }
            return "SURFACE TGT";
        }

        public List<Unit> GetMapTargets()
        {
            var res = new List<Unit>();
            var srcAc = Plugin.GetLocalAliveAircraft() ?? owner;
            if (srcAc == null || srcAc.weaponManager == null) return res;
            try
            {
                var list = R.Get<List<Unit>>(srcAc.weaponManager, "targetList");
                if (list != null)
                {
                    foreach (var u in list)
                        if (u != null && !u.disabled) res.Add(u);
                }
            }
            catch { }
            return res;
        }

        public void LockUnitTarget(Unit u)
        {
            if (u == null || u.disabled) return;
            waypointUnit = u;
            if (waypointAnchor != null) waypointAnchor.position = u.transform.position;
            hasWaypoint = true;
            hasHeadingCmd = false;
            isGoAround = false;
            if (hostMissile != null)
                try { hostMissile.SetTarget(u); } catch { }
        }

        Unit FindNearestHostileUnit()
        {
            if (UnitRegistry.allUnits == null) return null;
            var myHq = owner != null ? owner.NetworkHQ : null;
            Unit best = null;
            float bestD2 = float.MaxValue;
            Vector3 p = transform.position;
            foreach (var u in UnitRegistry.allUnits)
            {
                if (u == null || u.disabled || u is Missile || u.NetworkHQ == null) continue;
                if (myHq != null && u.NetworkHQ == myHq) continue;
                float d2 = (u.transform.position - p).sqrMagnitude;
                if (d2 < bestD2) { bestD2 = d2; best = u; }
            }
            return best;
        }

        void OnHostShotDown(Unit u)
        {
            if (phase == Phase.ImpactHold) return;
            WasShotDown = true;
            Detonate(transform.position, Vector3.up, true, false, null);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (hostMissile != null)
            {
                ManagedMissiles.Remove(hostMissile);
                hostMissile.onDisableUnit -= OnHostShotDown;
                hostMissile.onJam -= OnHostJammed;
            }
            if (Controlled == this) ReleaseCamera(true);
            SetThermalHooks(false);
            if (mapIconGo != null) Destroy(mapIconGo);
            if (waypointAnchor != null) Destroy(waypointAnchor.gameObject);
            if (impactAnchor != null) Destroy(impactAnchor.gameObject);
            if (targetMonRT != null) { targetMonRT.Release(); Destroy(targetMonRT); }
            if (thermalVolGo != null) Destroy(thermalVolGo);
        }

        void LateUpdate()
        {
            UpdateMapIcon();
        }

        void UpdateMapIcon()
        {
            if (phase == Phase.ImpactHold)
            {
                if (mapIconGo != null) mapIconGo.SetActive(false);
                return;
            }
            try
            {
                var map = SceneSingleton<DynamicMap>.i;
                if (map == null || map.iconLayer == null) return;
                if (mapIconGo == null)
                {
                    if (mapSprite == null) mapSprite = BuildMapSprite();
                    mapIconGo = new GameObject("SHD_MapIcon_" + DroneIndex);
                    mapIconGo.transform.SetParent(map.iconLayer.transform, false);
                    var img = mapIconGo.AddComponent<UnityEngine.UI.Image>();
                    img.sprite = mapSprite;
                    img.color = GetMapIconColor();
                    img.raycastTarget = false;
                    mapIconRt = mapIconGo.GetComponent<RectTransform>();
                    mapIconRt.sizeDelta = new Vector2(24f, 24f);
                }
                if (IsPlayerOwned) mapIconGo.transform.SetAsLastSibling();
                Vector3 mpos = transform.position.ToGlobalPosition().AsVector3() * map.mapDisplayFactor;
                mapIconRt.localPosition = new Vector3(mpos.x, mpos.z, 0f);
                mapIconRt.localRotation = Quaternion.Euler(0f, 0f, -headingDeg);
                float ls = map.iconLayer.transform.lossyScale.x;
                float invScale = ls > 0.0001f ? 1f / ls : 1f;
                mapIconRt.localScale = Vector3.one * (invScale * 0.62f);
            }
            catch { }
        }

        Color GetMapIconColor()
        {
            if (IsPlayerOwned) return new Color(0.78f, 0.28f, 1.0f, 1.0f);
            try
            {
                if (owner != null && owner.NetworkHQ != null && owner.NetworkHQ.faction != null)
                    return owner.NetworkHQ.faction.color;
            }
            catch { }
            return new Color(0.95f, 0.35f, 0.25f, 1.0f);
        }

        void OnHostJammed(Unit.JamEventArgs args)
        {
            lastNativeJamTime = Time.time;
        }

        void UpdateJamming(float dt)
        {
            float targetJam = (Time.time - lastNativeJamTime < 1.4f) ? 1.0f : 0f;
            if (Time.time >= nextJamScanTime)
            {
                nextJamScanTime = Time.time + 0.45f;
                if (UnitRegistry.allUnits != null)
                {
                    float maxR = (Spec != null && Spec.HasThermal) ? 2500f : 3800f;
                    var myHq = owner != null ? owner.NetworkHQ : null;
                    Vector3 pos = transform.position;
                    foreach (var u in UnitRegistry.allUnits)
                    {
                        if (u == null || u.disabled || u.NetworkHQ == null) continue;
                        if (myHq != null && u.NetworkHQ == myHq) continue;
                        bool isEw = u.GetComponentInChildren<RadarJammer>(true) != null || u.GetComponentInChildren<JammingPod>(true) != null;
                        if (!isEw)
                        {
                            string n = (u.definition != null ? u.definition.unitName : u.name).ToLowerInvariant();
                            isEw = n.Contains("radome") || n.Contains("medusa") || n.Contains("ew") || n.Contains("jam");
                        }
                        if (!isEw) continue;
                        float d = Vector3.Distance(pos, u.transform.position);
                        if (d < maxR)
                        {
                            float strength = Mathf.Clamp01(1.35f - (d / maxR));
                            if (strength > targetJam) targetJam = strength;
                        }
                    }
                }
                if (targetJam >= 0.85f && !IsJammedLost)
                {
                    IsJammedLost = true;
                    if (Spec != null && Spec.HasThermal && !insDriftApplied)
                    {
                        insDriftApplied = true;
                        Vector2 r2 = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(28f, 68f);
                        insDriftOffset = new Vector3(r2.x, 0f, r2.y);
                        autoMode = true;
                    }
                }
            }
            if (IsJammedLost) targetJam = 1.0f;
            JamLevel = Mathf.MoveTowards(JamLevel, targetJam, 1.4f * dt);
        }

        static Sprite BuildMapSprite()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
            {
                float ny = y / (float)(S - 1); // 0 = bottom, 1 = tip
                float halfW = (1f - ny) * 0.44f;
                for (int x = 0; x < S; x++)
                {
                    float nx = Mathf.Abs(x / (float)(S - 1) - 0.5f);
                    bool inside = ny >= 0.08f && ny <= 0.94f && nx <= halfW && !(ny < 0.24f && nx < 0.14f);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        void Update()
        {
            if (Controlled == this && Plugin.GetLocalAliveAircraft() == null)
            {
                ReleaseCamera(false);
                if (!Plugin.IsMenuOrMapOpen())
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    try { CursorManager.Refresh(); } catch { }
                }
            }

            if (phase == Phase.ImpactHold)
            {
                impactTimer -= Time.deltaTime;
                if (impactTimer <= 0f)
                {
                    if (Controlled == this) ReleaseCamera(true);
                    Destroy(gameObject);
                }
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (!hostCollidersEnabled && flightTime >= 1.0f && hostColliders != null)
            {
                hostCollidersEnabled = true;
                foreach (var c in hostColliders) if (c != null) c.enabled = true;
            }

            if (propSpin != null && phase != Phase.ImpactHold)
                propSpin.Rotate(0f, 0f, 1800f * dt, Space.Self);
            if (quadRotors.Count > 0 && phase != Phase.ImpactHold)
                foreach (var qr in quadRotors)
                    if (qr != null) qr.Rotate(0f, 2200f * dt, 0f, Space.Self);

            if (wingFolds.Count > 0 && phase != Phase.ImpactHold)
            {
                float unfoldT = Mathf.Clamp01((flightTime - 0.20f) / 0.65f);
                float smoothT = unfoldT * unfoldT * (3f - 2f * unfoldT);
                foreach (var wf in wingFolds)
                {
                    if (wf.tr == null) continue;
                    wf.tr.localPosition = Vector3.Lerp(wf.foldedPos, wf.deployedPos, smoothT);
                    wf.tr.localRotation = Quaternion.Slerp(wf.foldedRot, wf.deployedRot, smoothT);
                    wf.tr.localScale = Vector3.Lerp(wf.foldedScale, wf.deployedScale, smoothT);
                }
            }

            if (Spec != null && Spec.IsProp && Spec.HasRato && flightTime >= 2.2f)
            {
                if (flamePs != null && flamePs.isPlaying) flamePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (smokePs != null && smokePs.isPlaying) smokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (jetGlow != null && jetGlow.enabled) jetGlow.enabled = false;
            }

            if (jetAudio != null)
            {
                jetAudio.spatialBlend = (Controlled == this) ? 0f : 0.7f;
                jetAudio.pitch = Mathf.Lerp(0.95f, 1.32f, Mathf.InverseLerp(300f, 700f, currentSpeedMs * 3.6f));
            }

            if (phase == Phase.PlayerControl)
            {
                if (Controlled == this && !IsJammedLost) HandleInput(dt);
                UpdateTargetMonitor();
                UpdateThermalState();
            }
        }

        void FixedUpdate()
        {
            if (phase == Phase.ImpactHold) return;
            float dt = Time.fixedDeltaTime;
            flightTime += dt;
            fuel01 = Mathf.Clamp01(1f - flightTime / MaxFuelSeconds);

            if (hostMissile != null)
            {
                if (!armedHost && flightTime >= 0.5f)
                {
                    armedHost = true;
                    try { hostMissile.Arm(); } catch { }
                }
                if (Time.time >= nextGridTime)
                {
                    nextGridTime = Time.time + 0.25f;
                    try { M_UpdateGridNow?.Invoke(hostMissile, null); } catch { }
                }
                if (Time.time >= nextTargetSyncTime)
                {
                    nextTargetSyncTime = Time.time + 0.75f;
                    Unit tgt = (waypointUnit != null && !waypointUnit.disabled) ? waypointUnit : FindNearestHostileUnit();
                    if (tgt != null && hostMissile.targetID != tgt.persistentID)
                        try { hostMissile.SetTarget(tgt); } catch { }
                }
            }

            UpdateJamming(dt);

            if (IsJammedLost && Spec != null && !Spec.HasThermal)
            {
                // Cheap drone lost link under EW: power cuts out & spirals down
                currentSpeedMs = Mathf.MoveTowards(currentSpeedMs, 15f, 16f * dt);
                pitchDeg = Mathf.MoveTowards(pitchDeg, -38f, 22f * dt);
                rollDeg = Mathf.Repeat(rollDeg + 65f * dt, 360f);
                Quaternion crashRot = Quaternion.Euler(-pitchDeg, headingDeg, rollDeg);
                Vector3 crashVel = (crashRot * Vector3.forward) * currentSpeedMs;
                Vector3 cPrev = transform.position;
                Vector3 cNext = cPrev + crashVel * dt;
                if (hostMissile != null && hostMissile.rb != null)
                {
                    hostMissile.rb.MoveRotation(crashRot);
                    hostMissile.rb.velocity = crashVel;
                    hostMissile.speed = currentSpeedMs;
                }
                else
                {
                    transform.rotation = crashRot;
                    transform.position = cNext;
                }
                CheckCollision(cPrev, cNext);
                return;
            }

            if (phase == Phase.AutoClimb)
            {
                float cruiseMs = (Spec != null ? Spec.CruiseKmh : 580f) / 3.6f;
                float accel = Spec != null ? Spec.AccelMs2 : 10.5f;
                currentSpeedMs = Mathf.MoveTowards(currentSpeedMs, cruiseMs, accel * dt);

                Vector3 prev = transform.position;
                Quaternion rot;
                Vector3 vel;
                if (Spec != null && Spec.IsQuad)
                {
                    if (isAirLaunched)
                    {
                        pitchDeg = Mathf.MoveTowards(pitchDeg, 0f, 30f * dt);
                        rollDeg = Mathf.MoveTowards(rollDeg, 0f, 40f * dt);
                        rot = Quaternion.Euler(-pitchDeg, headingDeg, rollDeg);
                        float dropSpeed = Mathf.Lerp(5.5f, 0.5f, Mathf.Clamp01(flightTime / Mathf.Max(0.1f, climbDuration)));
                        Vector3 fwdHoriz = new Vector3((rot * Vector3.forward).x, 0f, (rot * Vector3.forward).z).normalized;
                        vel = fwdHoriz * Mathf.Clamp(currentSpeedMs, 6f, 24f) + Vector3.down * dropSpeed;
                    }
                    else
                    {
                        pitchDeg = Mathf.MoveTowards(pitchDeg, 8f, 12f * dt);
                        rollDeg = Mathf.MoveTowards(rollDeg, 0f, 40f * dt);
                        rot = Quaternion.Euler(-pitchDeg, headingDeg, rollDeg);
                        float upSpeed = Mathf.Lerp(9.5f, 3.5f, Mathf.Clamp01(flightTime / Mathf.Max(0.1f, climbDuration)));
                        Vector3 fwdHoriz = new Vector3((rot * Vector3.forward).x, 0f, (rot * Vector3.forward).z).normalized;
                        vel = fwdHoriz * Mathf.Min(currentSpeedMs, 18f) + Vector3.up * upSpeed;
                    }
                }
                else
                {
                    float targetClimbPitch = isAirLaunched ? 0f : 22f;
                    pitchDeg = Mathf.MoveTowards(pitchDeg, targetClimbPitch, 26f * dt);
                    rollDeg = Mathf.MoveTowards(rollDeg, 0f, 40f * dt);
                    rot = Quaternion.Euler(-pitchDeg, headingDeg, rollDeg);
                    vel = (rot * Vector3.forward) * currentSpeedMs;
                }

                Vector3 next = prev + vel * dt;
                if (hostMissile != null && hostMissile.rb != null)
                {
                    hostMissile.rb.MoveRotation(rot);
                    hostMissile.rb.velocity = vel;
                    hostMissile.speed = vel.magnitude;
                    hostMissile.radarAlt = Mathf.Max(0f, next.y - SampleGroundY(next));
                }
                else
                {
                    transform.rotation = rot;
                    transform.position = next;
                }

                CheckCollision(prev, next);

                if (flightTime >= climbDuration)
                {
                    phase = Phase.PlayerControl;
                    if (autoTakeCamera && Controlled == null) AcquireCamera();
                }
                return;
            }

            SteerAndMove(dt);
        }

        public void AcquireCamera()
        {
            Controlled = this;
            HasCamera = true;
            camInit = false;
            var cam = CameraStateManager.i;
            if (cam != null && cam.mainCamera != null)
            {
                if (!fovSaved) { savedFov = cam.mainCamera.fieldOfView; fovSaved = true; }
                var uac = cam.mainCamera.GetComponent<UniversalAdditionalCameraData>();
                if (uac != null && !volMaskSaved)
                {
                    savedVolMask = uac.volumeLayerMask.value;
                    volMaskSaved = true;
                    uac.renderPostProcessing = true;
                    uac.volumeLayerMask = savedVolMask | (1 << ThermalLayer);
                }
            }
            SetThermalHooks(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ReleaseCamera(bool returnToTruck)
        {
            if (Controlled == this) Controlled = null;
            HasCamera = false;
            SetThermalHooks(false);
            if (thermalVol != null) thermalVol.enabled = false;
            if (targetMonCam != null) targetMonCam.enabled = false;

            var cam = CameraStateManager.i;
            if (cam != null && cam.mainCamera != null)
            {
                if (fovSaved) cam.mainCamera.fieldOfView = savedFov;
                var uac = cam.mainCamera.GetComponent<UniversalAdditionalCameraData>();
                if (uac != null && volMaskSaved)
                    uac.volumeLayerMask = savedVolMask;
            }

            if (returnToTruck)
            {
                if (cam != null && cam.mainCamera != null) cam.mainCamera.clearFlags = CameraClearFlags.Skybox;
                var liveAc = Plugin.GetLocalAliveAircraft() ?? owner;
                if (cam != null && liveAc != null && !liveAc.disabled)
                {
                    ShahedLauncher.ZeroTruckThrottle(liveAc);
                    cam.SetFollowingUnit(liveAc);
                }
                if (!Plugin.IsMenuOrMapOpen())
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    try { CursorManager.Refresh(); } catch { }
                }
            }
        }

        void HandleInput(float dt)
        {
            if (Plugin.IsMenuOrMapOpen()) return;

            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;

            float scroll = Input.mouseScrollDelta.y;
            if (camMode == CamMode.Chase)
            {
                if (Mathf.Abs(scroll) > 0.01f)
                    chaseDist = Mathf.Clamp(chaseDist - scroll * 3.0f, 3.0f, 28.0f);
                zoomFov = Mathf.Lerp(zoomFov, 62f, 12f * dt);
            }
            else
            {
                if (Mathf.Abs(scroll) > 0.01f)
                    targetFov = Mathf.Clamp(targetFov * (scroll > 0f ? 0.78f : 1.28f), 6f, 62f);
                zoomFov = Mathf.Lerp(zoomFov, targetFov, 12f * dt);
            }

            if (Input.GetMouseButton(1))
            {
                float sens = 2.6f * (zoomFov / 62f);
                if (camMode == CamMode.Chase)
                {
                    gimbalYaw = Mathf.Repeat(gimbalYaw + Input.GetAxis("Mouse X") * sens + 180f, 360f) - 180f;
                    gimbalPitch = Mathf.Clamp(gimbalPitch - Input.GetAxis("Mouse Y") * sens, -65f, 75f);
                }
                else
                {
                    gimbalYaw = Mathf.Clamp(gimbalYaw + Input.GetAxis("Mouse X") * sens, -80f, 80f);
                    gimbalPitch = Mathf.Clamp(gimbalPitch - Input.GetAxis("Mouse Y") * sens, -75f, 25f);
                }
            }
            else
            {
                gimbalYaw = Mathf.MoveTowards(gimbalYaw, 0f, 180f * dt);
                gimbalPitch = Mathf.MoveTowards(gimbalPitch, 0f, 180f * dt);
            }

            if (Input.GetMouseButtonDown(0))
            {
                Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                if (ShahedGui.IsPointerOverUi(guiMouse)) return;

                var cam = Camera.main;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                    int mask = ~((int)PhysicsLayers.IgnoreCollisionsMask | (int)PhysicsLayers.ExclusionZonesMask);
                        if (Physics.Raycast(ray, out RaycastHit hit, 25000f, mask, QueryTriggerInteraction.Ignore)
                            && !hit.collider.transform.IsChildOf(transform))
                        {
                            if (waypointAnchor != null) waypointAnchor.position = hit.point;
                            waypointUnit = hit.collider.GetComponentInParent<Unit>();
                            hasWaypoint = true;
                            hasHeadingCmd = false;
                            isGoAround = false;
                        }
                        else if (ray.direction.y < -0.01f)
                        {
                            float tSea = (Datum.LocalSeaY - ray.origin.y) / ray.direction.y;
                            if (tSea > 10f && tSea <= 25000f)
                            {
                                if (waypointAnchor != null) waypointAnchor.position = ray.origin + ray.direction * tSea;
                                waypointUnit = null;
                                hasWaypoint = true;
                                hasHeadingCmd = false;
                                isGoAround = false;
                            }
                        }
                        else
                        {
                            // Open sky click works in BOTH MANUAL and AUTO without placing a fake air TGT
                            hasWaypoint = false;
                            waypointUnit = null;
                            hasHeadingCmd = true;
                            isGoAround = false;
                            cmdHeadingDeg = Mathf.Repeat(Mathf.Atan2(ray.direction.x, ray.direction.z) * Mathf.Rad2Deg, 360f);
                            cmdPitchDeg = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(ray.direction.y, -0.95f, 0.95f)) * Mathf.Rad2Deg, -8f, 25f);
                        }
                }
            }
        }

        public void CycleSensor()
        {
            if (sensorMode == SensorMode.CCD) sensorMode = SensorMode.WHOT;
            else if (sensorMode == SensorMode.WHOT) sensorMode = SensorMode.BHOT;
            else sensorMode = SensorMode.CCD;
        }

        void SteerAndMove(float dt)
        {
            if (waypointUnit != null && !waypointUnit.disabled && waypointAnchor != null)
                waypointAnchor.position = waypointUnit.transform.position;

            float cruiseMs = (Spec != null ? Spec.CruiseKmh : 580f) / 3.6f;
            float accel = Spec != null ? Spec.AccelMs2 : 10.5f;
            float turnMul = Spec != null ? Spec.TurnMul : 1.0f;
            float pitchEnergy = -Mathf.Sin(pitchDeg * Mathf.Deg2Rad) * 24f;
            float targetMs = Mathf.Clamp(cruiseMs + pitchEnergy, cruiseMs * 0.65f, cruiseMs * 1.35f);
            currentSpeedMs = Mathf.MoveTowards(currentSpeedMs, targetMs, accel * dt);

            float keyYaw = 0f, keyPitch = 0f;
            if (Controlled == this)
            {
                keyYaw = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                keyPitch = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            }

            if (Mathf.Abs(keyYaw) > 0.1f || Mathf.Abs(keyPitch) > 0.1f)
            {
                hasWaypoint = false;
                hasHeadingCmd = false;
                float targetRoll = -keyYaw * 46f;
                rollRate = Mathf.MoveTowards(rollRate, Mathf.Clamp((targetRoll - rollDeg) * 3.2f, -65f, 65f), 140f * dt);
                rollDeg = Mathf.Clamp(rollDeg + rollRate * dt, -60f, 60f);

                float turnRate = -Mathf.Sin(rollDeg * Mathf.Deg2Rad) * 26f;
                headingDeg = Mathf.Repeat(headingDeg + turnRate * dt, 360f);

                pitchRate = Mathf.MoveTowards(pitchRate, keyPitch * 24f, 60f * dt);
                pitchDeg = Mathf.Clamp(pitchDeg + pitchRate * dt, -65f, 32f);
            }
            else if (hasWaypoint || hasHeadingCmd)
            {
                float desiredHdg = headingDeg;
                float desiredPitch = pitchDeg;
                float horizDist = 99999f;
                float groundY = SampleGroundY(transform.position);
                bool terminalDiveNow = false;

                if (hasWaypoint)
                {
                    Vector3 wp = GetLeadAimPoint();
                    Vector3 toTarget = wp - transform.position;
                    horizDist = new Vector2(toTarget.x, toTarget.z).magnitude;
                    desiredHdg = Mathf.Repeat(Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg, 360f);
                    float rawHdgErr = Mathf.DeltaAngle(headingDeg, desiredHdg);

                    // Automatic go-around ("второй круг") in BOTH AUTO and MANUAL if too close at a steep angle
                    if (!isGoAround && horizDist < 950f && Mathf.Abs(rawHdgErr) > 58f)
                    {
                        isGoAround = true;
                        goAroundHdg = headingDeg;
                    }

                    if (isGoAround)
                    {
                        desiredHdg = goAroundHdg;
                        float safeAltY = Mathf.Max(wp.y + 115f, groundY + 85f);
                        desiredPitch = Mathf.Clamp((safeAltY - transform.position.y) * 0.25f, -5f, 26f);
                        if (horizDist >= 1650f) isGoAround = false;
                    }
                    else if (autoMode)
                    {
                        if (autoAltM > 60f)
                        {
                            float diveDist = Mathf.Clamp(autoAltM * 2.5f, 1150f, 9500f);
                            if (horizDist > diveDist)
                            {
                                ComputeAutoTerrainGuidance(ref desiredHdg, out desiredPitch);
                            }
                            else
                            {
                                terminalDiveNow = Mathf.Abs(rawHdgErr) < 28f;
                                desiredPitch = Mathf.Clamp(Mathf.Atan2(toTarget.y, Mathf.Max(1f, horizDist)) * Mathf.Rad2Deg, -68f, 25f);
                            }
                        }
                        else if (horizDist > 900f)
                        {
                            ComputeAutoTerrainGuidance(ref desiredHdg, out desiredPitch);
                        }
                        else if (horizDist > 420f)
                        {
                            float popAltY = wp.y + 85f;
                            float altErr = Mathf.Clamp(popAltY - transform.position.y, -40f, 140f);
                            desiredPitch = Mathf.Clamp(altErr * 0.30f, -12f, 28f);
                        }
                        else
                        {
                            terminalDiveNow = Mathf.Abs(rawHdgErr) < 28f;
                            desiredPitch = Mathf.Clamp(Mathf.Atan2(toTarget.y, Mathf.Max(1f, horizDist)) * Mathf.Rad2Deg, -68f, 25f);
                        }
                    }
                    else
                    {
                        terminalDiveNow = horizDist <= 400f && Mathf.Abs(rawHdgErr) < 28f;
                        desiredPitch = Mathf.Clamp(Mathf.Atan2(toTarget.y, Mathf.Max(1f, horizDist)) * Mathf.Rad2Deg, -62f, 28f);
                    }
                }
                else
                {
                    isGoAround = false;
                    desiredHdg = cmdHeadingDeg;
                    desiredPitch = cmdPitchDeg;
                }

                float hdgErr = Mathf.DeltaAngle(headingDeg, desiredHdg);

                // Never dive into the ground while executing a sharp turn!
                if (Mathf.Abs(hdgErr) > 35f)
                    desiredPitch = Mathf.Max(desiredPitch, 4f);

                // Automatic ground-proximity pull-up unless in final aligned dive
                float agl = transform.position.y - groundY;
                if (!terminalDiveNow && agl < 22f)
                    desiredPitch = Mathf.Max(desiredPitch, Mathf.Lerp(20f, 4f, Mathf.Clamp01(agl / 22f)));

                float targetRoll = Mathf.Abs(hdgErr) < 0.8f ? 0f : Mathf.Clamp(-hdgErr * 1.4f, -55f, 55f);

                rollRate = Mathf.MoveTowards(rollRate, Mathf.Clamp((targetRoll - rollDeg) * 3.8f, -75f, 75f), 170f * dt);
                rollDeg = Mathf.Clamp(rollDeg + rollRate * dt, -58f, 58f);

                float bankTurn = -Mathf.Sin(rollDeg * Mathf.Deg2Rad) * (38f * turnMul);
                float trimTurn = Mathf.Abs(rollDeg) < 6f ? Mathf.Clamp(hdgErr * 0.2f, -3f, 3f) : 0f;
                headingDeg = Mathf.Repeat(headingDeg + (bankTurn + trimTurn) * dt, 360f);

                pitchRate = Mathf.MoveTowards(pitchRate, Mathf.Clamp((desiredPitch - pitchDeg) * 2.8f, -28f, 28f), 75f * dt);
                float bankSag = (!terminalDiveNow && agl < 28f) ? 0f : -Mathf.Abs(Mathf.Sin(rollDeg * Mathf.Deg2Rad)) * 1.6f;
                pitchDeg = Mathf.Clamp(pitchDeg + (pitchRate + bankSag) * dt, -68f, 34f);
            }
            else
            {
                rollRate = Mathf.MoveTowards(rollRate, Mathf.Clamp(-rollDeg * 3.0f, -50f, 50f), 110f * dt);
                rollDeg = Mathf.Clamp(rollDeg + rollRate * dt, -56f, 56f);

                float desiredPitch = 0f;
                if (autoMode)
                {
                    float dummyHdg = headingDeg;
                    ComputeAutoTerrainGuidance(ref dummyHdg, out desiredPitch);
                }
                pitchRate = Mathf.MoveTowards(pitchRate, Mathf.Clamp((desiredPitch - pitchDeg) * 2.2f, -20f, 20f), 55f * dt);
                pitchDeg = Mathf.Clamp(pitchDeg + pitchRate * dt, -65f, 34f);
            }

            Quaternion rot = Quaternion.Euler(-pitchDeg, headingDeg, rollDeg);
            Vector3 vel = (rot * Vector3.forward) * currentSpeedMs;
            Vector3 prevPos = transform.position;
            Vector3 nextPos = prevPos + vel * dt;

            if (hostMissile != null)
            {
                if (hostMissile.rb != null)
                {
                    hostMissile.rb.MoveRotation(rot);
                    hostMissile.rb.velocity = vel;
                }
                else
                {
                    transform.rotation = rot;
                    transform.position = nextPos;
                }
                hostMissile.speed = currentSpeedMs;
                hostMissile.radarAlt = Mathf.Max(0f, nextPos.y - SampleGroundY(nextPos));
            }
            else
            {
                transform.rotation = rot;
                transform.position = nextPos;
            }

            if (jetAudio != null)
            {
                jetAudio.pitch = Mathf.Lerp(0.95f, 1.32f, Mathf.InverseLerp(300f, 700f, currentSpeedMs * 3.6f));
            }

            if (fuel01 <= 0f)
            {
                Detonate(nextPos, Vector3.up, false, true, null);
                return;
            }

            CheckCollision(prevPos, nextPos);
        }

        float SampleGroundY(Vector3 pos)
        {
            float gy = Datum.LocalSeaY;
            int mask = ~((int)PhysicsLayers.IgnoreCollisionsMask | (int)PhysicsLayers.ExclusionZonesMask);
            Vector3 probe = new Vector3(pos.x, pos.y + 800f, pos.z);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit h, 2500f, mask, QueryTriggerInteraction.Ignore)
                && !h.collider.transform.IsChildOf(transform))
            {
                gy = Mathf.Max(gy, h.point.y);
            }
            return gy;
        }

        void ComputeAutoTerrainGuidance(ref float desiredHdg, out float desiredPitch)
        {
            int mask = ~((int)PhysicsLayers.IgnoreCollisionsMask | (int)PhysicsLayers.ExclusionZonesMask);
            Vector3 horizFwd = new Vector3(Mathf.Sin(desiredHdg * Mathf.Deg2Rad), 0f, Mathf.Cos(desiredHdg * Mathf.Deg2Rad));

            float maxSurfaceY = Datum.LocalSeaY;
            float[] probes = { 60f, 180f, 420f, 800f };
            for (int i = 0; i < probes.Length; i++)
            {
                Vector3 sample = transform.position + horizFwd * probes[i];
                sample.y = transform.position.y + 1500f;
                if (Physics.Raycast(sample, Vector3.down, out RaycastHit hit, 3500f, mask, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(transform))
                        maxSurfaceY = Mathf.Max(maxSurfaceY, hit.point.y);
                }
            }

            Vector3 eyePos = transform.position + Vector3.up * 2f;
            if (Physics.SphereCast(eyePos, 7f, horizFwd, out RaycastHit fwdHit, 340f, mask, QueryTriggerInteraction.Ignore)
                && !fwdHit.collider.transform.IsChildOf(transform))
            {
                maxSurfaceY = Mathf.Max(maxSurfaceY, fwdHit.point.y + 18f);
                bool leftClear = !Physics.SphereCast(eyePos, 6f, Quaternion.Euler(0f, -24f, 0f) * horizFwd, out _, 300f, mask, QueryTriggerInteraction.Ignore);
                bool rightClear = !Physics.SphereCast(eyePos, 6f, Quaternion.Euler(0f, 24f, 0f) * horizFwd, out _, 300f, mask, QueryTriggerInteraction.Ignore);
                if (leftClear && !rightClear) desiredHdg = Mathf.Repeat(desiredHdg - 28f, 360f);
                else if (rightClear && !leftClear) desiredHdg = Mathf.Repeat(desiredHdg + 28f, 360f);
            }

            float cruiseAgl = Mathf.Clamp(autoAltM, Spec != null ? Spec.MinAutoAltM : 15f, Spec != null ? Spec.MaxAutoAltM : 350f);
            float targetAltY = Mathf.Max(Datum.LocalSeaY + cruiseAgl - 0.5f, maxSurfaceY + cruiseAgl);
            float altErr = Mathf.Clamp(targetAltY - transform.position.y, -120f, 200f);
            desiredPitch = Mathf.Clamp(altErr * 0.24f, -24f, 30f);
        }

        Vector3 GetLeadAimPoint()
        {
            Vector3 wp = GetWaypointPos();
            if (waypointUnit != null && !waypointUnit.disabled && waypointUnit.rb != null)
            {
                Vector3 vel = waypointUnit.rb.velocity;
                if (vel.sqrMagnitude > 0.25f)
                {
                    float spd = Mathf.Max(25f, currentSpeedMs);
                    float t1 = Mathf.Clamp(Vector3.Distance(transform.position, wp) / spd, 0f, 12f);
                    float t2 = Mathf.Clamp(Vector3.Distance(transform.position, wp + vel * t1) / spd, 0f, 12f);
                    return wp + vel * t2;
                }
            }
            return wp;
        }

        void CheckCollision(Vector3 prevPos, Vector3 nextPos)
        {
            if (flightTime < 0.35f) return;

            if (waypointUnit != null && !waypointUnit.disabled)
            {
                float proxR = (Spec != null && Spec.IsProp) ? 2.4f : 3.2f;
                Vector3 uPos = waypointUnit.transform.position;
                if (Vector3.Distance(nextPos, uPos) <= proxR)
                {
                    Detonate(nextPos, (prevPos - uPos).normalized, true, false, waypointUnit.GetComponentInChildren<IDamageable>());
                    return;
                }
            }

            if (nextPos.y <= Datum.LocalSeaY + 0.5f)
            {
                Detonate(new Vector3(nextPos.x, Datum.LocalSeaY, nextPos.z), Vector3.up, false, true, null);
                return;
            }

            Vector3 delta = nextPos - prevPos;
            float dist = delta.magnitude;
            if (dist < 0.01f) return;

            int mask = ~((int)PhysicsLayers.IgnoreCollisionsMask | (int)PhysicsLayers.ExclusionZonesMask);
            if (Physics.SphereCast(prevPos, 0.6f, delta / dist, out RaycastHit hit, dist + 0.6f, mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                {
                    if (owner != null && hit.collider.transform.IsChildOf(owner.transform) && flightTime < 1.5f)
                        return;

                    var dmg = hit.collider.GetComponent<IDamageable>() ?? hit.collider.GetComponentInParent<IDamageable>();
                    bool hitArmor = dmg != null || hit.collider.GetComponentInParent<Unit>() != null;
                    Detonate(hit.point, hit.normal, hitArmor, !hitArmor, dmg);
                }
            }
        }

        public void Detonate(Vector3 pos, Vector3 normal, bool hitArmor, bool hitTerrain, IDamageable directHit = null)
        {
            if (phase == Phase.ImpactHold) return;
            phase = Phase.ImpactHold;
            impactTimer = 3.2f;
            if (impactAnchor != null) impactAnchor.position = pos;
            if (targetMonCam != null) targetMonCam.enabled = false;
            if (mapIconGo != null) mapIconGo.SetActive(false);
            if (thermalVol != null) thermalVol.enabled = false;
            if (HasCamera && CameraStateManager.i != null && CameraStateManager.i.mainCamera != null)
                CameraStateManager.i.mainCamera.clearFlags = CameraClearFlags.Skybox;

            try
            {
                bool water = pos.y <= Datum.LocalSeaY + 0.6f;
                GameObject fx = water ? (WaterFx ?? TerrainFx) : (hitArmor ? (ArmorFx ?? TerrainFx) : (TerrainFx ?? AirFx));
                if (fx != null)
                {
                    Quaternion rot = water ? Quaternion.identity : Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up);
                    var fxObj = Instantiate(fx, pos, rot, Datum.origin);
                    float fxScale = Spec != null ? Spec.FxScale : 0.4f;
                    fxObj.transform.localScale *= fxScale;
                    foreach (var ps in fxObj.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var pm = ps.main;
                        pm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        pm.startSizeMultiplier *= fxScale;
                        pm.startSpeedMultiplier *= Mathf.Lerp(0.45f, 1.0f, fxScale);
                    }
                    foreach (var lt in fxObj.GetComponentsInChildren<Light>(true))
                        lt.range *= fxScale;
                }

                var boom = Plugin.Clip("Explosion_Large", "Explosion_Med", "Explosion", "explosion_large");
                if (boom != null)
                {
                    var ago = new GameObject("SHD_Boom");
                    ago.transform.position = pos;
                    if (Datum.origin != null) ago.transform.SetParent(Datum.origin, true);
                    var src = ago.AddComponent<AudioSource>();
                    Plugin.Route(src);
                    src.spatialBlend = 0.5f;
                    src.minDistance = 40f;
                    src.maxDistance = 8000f;
                    src.volume = Spec != null ? Mathf.Clamp(Spec.FxScale * 1.15f, 0.45f, 1.0f) : 0.8f;
                    src.PlayOneShot(boom);
                    Destroy(ago, boom.length + 0.5f);
                }

                PersistentID dealer = owner != null ? owner.persistentID : PersistentID.None;
                float yield = Spec != null ? Spec.WarheadYield : 0.35f;
                float directDmg = Spec != null ? Spec.DirectDmg : 280f;
                if (directHit != null)
                {
                    directHit.TakeDamage(directDmg, 1f, yield, 0f, 0f, dealer);
                }
                DamageEffects.BlastFrag(yield, pos, dealer, PersistentID.None);

                if (HasCamera && CameraStateManager.i != null)
                    CameraStateManager.i.ShakeCamera(Mathf.Clamp((Spec != null ? Spec.FxScale : 0.4f) * 1.1f, 0.25f, 0.75f), 0.35f);
            }
            catch (Exception ex)
            {
                Plugin.WarnOnce("detonate: " + ex.Message);
            }

            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (flamePs != null) flamePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (smokePs != null) smokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (jetGlow != null) jetGlow.enabled = false;
            if (jetAudio != null) jetAudio.Stop();

            if (Controlled != this)
            {
                Destroy(gameObject, 0.5f);
            }
        }

        public void UpdateCamera(CameraStateManager cam)
        {
            if (cam == null) return;
            Transform t = cam.transform;

            if (phase == Phase.ImpactHold)
            {
                Vector3 ip = impactAnchor != null ? impactAnchor.position : transform.position;
                Vector3 backDir = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (backDir.sqrMagnitude < 0.01f) backDir = Vector3.forward;
                backDir.Normalize();
                t.position = ip - backDir * 75f + Vector3.up * 38f;
                t.LookAt(ip);
                if (cam.mainCamera != null) cam.mainCamera.fieldOfView = 58f;
                return;
            }

            Quaternion gimbalRot = transform.rotation * Quaternion.Euler(gimbalPitch, gimbalYaw, 0f);
            if (camMode == CamMode.NoseFPV)
            {
                Vector3 eye = ptCamFpv != null ? ptCamFpv.position : transform.position + transform.forward * 2.3f;
                t.position = eye;
                t.rotation = gimbalRot;
                if (cam.mainCamera != null) cam.mainCamera.fieldOfView = zoomFov;
            }
            else
            {
                Quaternion desiredRot = Quaternion.LookRotation(gimbalRot * Vector3.forward, Vector3.up);
                if (!camInit)
                {
                    camSmoothRot = desiredRot;
                    camInit = true;
                }
                else
                {
                    camSmoothRot = Quaternion.Slerp(camSmoothRot, desiredRot, 14f * Time.deltaTime);
                }
                Vector3 camFwd = camSmoothRot * Vector3.forward;
                Vector3 camPos = transform.position - camFwd * chaseDist + Vector3.up * (chaseDist * 0.22f);
                t.position = camPos;
                t.rotation = Quaternion.LookRotation((transform.position + camFwd * 12f - camPos).normalized, Vector3.up);
                if (cam.mainCamera != null) cam.mainCamera.fieldOfView = 62f;
            }
        }

        void InitTargetMonitor()
        {
            try
            {
                targetMonRT = new RenderTexture(256, 256, 16, RenderTextureFormat.Default);
                targetMonRT.Create();
                var go = new GameObject("SHD_TargetMonCam");
                go.transform.SetParent(transform, false);
                targetMonCam = go.AddComponent<Camera>();
                targetMonCam.fieldOfView = 9f;
                targetMonCam.nearClipPlane = 0.5f;
                targetMonCam.farClipPlane = 25000f;
                targetMonCam.targetTexture = targetMonRT;
                targetMonCam.enabled = false;
                var uac = go.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = sensorMode != SensorMode.CCD;
                uac.volumeLayerMask = 1 << ThermalLayer;
            }
            catch { }
        }

        void UpdateTargetMonitor()
        {
            if (targetMonCam == null) return;
            bool show = HasCamera && hasWaypoint && phase == Phase.PlayerControl;
            targetMonCam.enabled = show;
            if (!show) return;
            Vector3 eye = ptCamFpv != null ? ptCamFpv.position : transform.position + transform.forward * 2.3f;
            targetMonCam.transform.position = eye;
            targetMonCam.transform.LookAt(GetWaypointPos());
            var uac = targetMonCam.GetComponent<UniversalAdditionalCameraData>();
            if (uac != null) uac.renderPostProcessing = sensorMode != SensorMode.CCD;
        }

        void InitThermal()
        {
            try
            {
                thermalVolGo = new GameObject("SHD_ThermalVolume");
                thermalVolGo.layer = ThermalLayer;
                thermalVolGo.transform.SetParent(transform, false);
                thermalVol = thermalVolGo.AddComponent<Volume>();
                thermalVol.isGlobal = true;
                thermalVol.priority = 99999f;
                thermalVol.weight = 1f;

                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                thermalCA = profile.Add<ColorAdjustments>(true);
                thermalCA.saturation.overrideState = true; thermalCA.saturation.value = -100f;
                thermalCA.contrast.overrideState = true; thermalCA.contrast.value = 48f;
                thermalCA.postExposure.overrideState = true; thermalCA.postExposure.value = -0.35f;
                thermalCA.colorFilter.overrideState = true; thermalCA.colorFilter.value = new Color(0.90f, 0.96f, 0.92f, 1f);

                try
                {
                    var bl = profile.Add<Bloom>(true);
                    bl.intensity.overrideState = true; bl.intensity.value = 0.22f;
                    bl.threshold.overrideState = true; bl.threshold.value = 1.1f;
                }
                catch { }

                thermalVol.sharedProfile = profile;
                thermalVol.enabled = false;
            }
            catch { }
        }

        void UpdateThermalState()
        {
            bool thermal = HasCamera && phase != Phase.ImpactHold && Spec != null && Spec.HasThermal && sensorMode != SensorMode.CCD;
            if (thermalVol != null) thermalVol.enabled = thermal;
            if (thermal && thermalCA != null)
            {
                if (sensorMode == SensorMode.WHOT)
                {
                    thermalCA.saturation.value = -100f;
                    thermalCA.contrast.value = 48f;
                    thermalCA.postExposure.value = -0.35f;
                    thermalCA.colorFilter.value = new Color(0.90f, 0.96f, 0.92f, 1f);
                }
                else
                {
                    thermalCA.saturation.value = -100f;
                    thermalCA.contrast.value = 40f;
                    thermalCA.postExposure.value = 0.05f;
                    thermalCA.colorFilter.value = Color.white;
                }
            }
            var main = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            if (main != null)
            {
                if (thermal)
                {
                    var uac = main.GetComponent<UniversalAdditionalCameraData>();
                    if (uac != null) uac.renderPostProcessing = true;
                    main.clearFlags = CameraClearFlags.SolidColor;
                    main.backgroundColor = Color.black;
                }
                else
                {
                    main.clearFlags = CameraClearFlags.Skybox;
                }
            }
        }

        void SetThermalHooks(bool on)
        {
            if (on && !thermalHooked)
            {
                RenderPipelineManager.beginCameraRendering += OnBeginCam;
                RenderPipelineManager.endCameraRendering += OnEndCam;
                thermalHooked = true;
            }
            else if (!on && thermalHooked)
            {
                RenderPipelineManager.beginCameraRendering -= OnBeginCam;
                RenderPipelineManager.endCameraRendering -= OnEndCam;
                thermalHooked = false;
            }
        }

        void OnBeginCam(ScriptableRenderContext ctx, Camera c)
        {
            if (sensorMode == SensorMode.CCD || !HasCamera) return;
            var main = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            if (c != main && c != targetMonCam) return;
            fogWas = RenderSettings.fog;
            RenderSettings.fog = false;
            fogOverride = true;
        }

        void OnEndCam(ScriptableRenderContext ctx, Camera c)
        {
            if (fogOverride)
            {
                RenderSettings.fog = fogWas;
                fogOverride = false;
            }
        }

        static Material smokeMat, flameMat;
        static Material SmokeMat()
        {
            if (smokeMat != null) return smokeMat;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            smokeMat = new Material(sh) { name = "SHD_smoke" };
            smokeMat.SetTexture("_BaseMap", tex); smokeMat.SetTexture("_MainTex", tex);
            smokeMat.SetColor("_BaseColor", Color.white); smokeMat.SetColor("_Color", Color.white);
            smokeMat.SetFloat("_Surface", 1f); smokeMat.SetFloat("_Blend", 0f);
            smokeMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            smokeMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            smokeMat.SetInt("_ZWrite", 0);
            smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMat.renderQueue = 3100;
            return smokeMat;
        }

        static Material FlameMat()
        {
            if (flameMat != null) return flameMat;
            flameMat = new Material(SmokeMat()) { name = "SHD_flame" };
            flameMat.SetFloat("_Blend", 2f);
            flameMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            flameMat.SetInt("_DstBlend", (int)BlendMode.One);
            flameMat.renderQueue = 3110;
            return flameMat;
        }

        void StartJetFx()
        {
            try
            {
                if (Spec != null && Spec.IsProp && !Spec.HasRato) return;
                Vector3 exPos = ptExhaust != null ? ptExhaust.localPosition : new Vector3(0f, 0f, -2.1f);
                var fg = new GameObject("SHD_flame") { layer = gameObject.layer };
                fg.transform.SetParent(transform, false);
                fg.transform.localPosition = exPos;
                fg.transform.localRotation = Quaternion.LookRotation(Vector3.back);

                flamePs = fg.AddComponent<ParticleSystem>();
                var main = flamePs.main;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 30f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.55f, 0.95f), new Color(1f, 0.52f, 0.15f, 0.85f));
                var em = flamePs.emission; em.rateOverTime = 110f;
                var sh = flamePs.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.06f;
                var fr = fg.GetComponent<ParticleSystemRenderer>();
                fr.sharedMaterial = FlameMat();
                fr.renderMode = ParticleSystemRenderMode.Billboard;
                fr.shadowCastingMode = ShadowCastingMode.Off;
                fr.receiveShadows = false;

                var lg = new GameObject("SHD_glow");
                lg.transform.SetParent(fg.transform, false);
                jetGlow = lg.AddComponent<Light>();
                jetGlow.type = LightType.Point;
                jetGlow.color = new Color(1f, 0.55f, 0.2f);
                jetGlow.range = 12f;
                jetGlow.intensity = 2.4f;
                jetGlow.shadows = LightShadows.None;

                var sg = new GameObject("SHD_smoke") { layer = gameObject.layer };
                sg.transform.SetParent(transform, false);
                sg.transform.localPosition = exPos;
                sg.transform.localRotation = Quaternion.LookRotation(Vector3.back);
                smokePs = sg.AddComponent<ParticleSystem>();
                var sm = smokePs.main;
                sm.loop = true;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.0f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.30f, 0.85f);
                sm.startColor = new Color(0.84f, 0.86f, 0.90f, 0.24f);
                var sem = smokePs.emission; sem.rateOverTime = 36f;
                var sol = smokePs.sizeOverLifetime; sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 2.4f)));
                var sr = sg.GetComponent<ParticleSystemRenderer>();
                sr.sharedMaterial = SmokeMat();
                sr.renderMode = ParticleSystemRenderMode.Billboard;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
            }
            catch (Exception e) { Plugin.WarnOnce("jet fx: " + e.Message); }
        }

        void StartJetAudio()
        {
            try
            {
                var kind = Spec != null ? Spec.Audio : DroneAudioKind.Jet;
                AudioClip c = null;
                if (kind == DroneAudioKind.Prop) c = ShahedAudio.PropLoop();
                else if (kind == DroneAudioKind.Electric) c = ShahedAudio.ElectricLoop();
                else c = Plugin.Clip("CruiseMissileRunning", "rocket_med_loop", "rocket_fast_loop") ?? ShahedAudio.JetLoop();

                if (c == null) return;
                jetAudio = gameObject.AddComponent<AudioSource>();
                Plugin.Route(jetAudio);
                jetAudio.clip = c;
                jetAudio.loop = true;
                jetAudio.dopplerLevel = 0f;
                jetAudio.spatialBlend = (Controlled == this) ? 0f : 0.7f;
                jetAudio.minDistance = 20f;
                jetAudio.maxDistance = kind == DroneAudioKind.Jet ? 3000f : 1100f;
                jetAudio.volume = kind == DroneAudioKind.Jet ? 0.55f : (kind == DroneAudioKind.Prop ? 0.36f : 0.30f);
                jetAudio.Play();
            }
            catch { }
        }
    }
}
