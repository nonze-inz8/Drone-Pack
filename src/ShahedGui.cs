using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AtlasShahed
{
    public class ShahedGui : MonoBehaviour
    {
        public static Rect PanelRect { get; private set; }
        public static Rect AltSliderRect { get; private set; }
        public static Rect FleetPanelRect { get; private set; }
        public static Rect TargetListRect { get; private set; }

        public static bool IsPointerOverUi(Vector2 guiPos)
        {
            return PanelRect.Contains(guiPos) || AltSliderRect.Contains(guiPos) || FleetPanelRect.Contains(guiPos) || TargetListRect.Contains(guiPos);
        }

        static Texture2D white, scanTex, texNoise, texGlow;
        static Material invertMat;
        static bool invertFailed;
        static GUIStyle lbl, lblBold, lblSmall, lblCenter, btnStyle;
        static float nextGrain;
        static Vector2 grainOffset;
        static System.Reflection.FieldInfo irField;
        bool altCursorHeld;

        static readonly Color BgDark = new Color(0.02f, 0.04f, 0.03f, 0.86f);
        static readonly Color MfdWhite = new Color(0.92f, 0.96f, 0.92f, 0.92f);
        static readonly Color MfdGreen = new Color(0.22f, 0.94f, 0.34f, 0.95f);
        static readonly Color MfdAmber = new Color(1.0f, 0.72f, 0.22f, 0.90f);

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        void LateUpdate()
        {
            ShahedDrone.CheckMapIconClick();
            if (ShahedDrone.Controlled != null || Plugin.IsMenuOrMapOpen() || Plugin.GetLocalAliveAircraft() == null)
            {
                altCursorHeld = false;
                return;
            }
            bool anyOwn = false;
            for (int i = 0; i < ShahedDrone.All.Count; i++)
                if (ShahedDrone.All[i] != null && ShahedDrone.All[i].IsPlayerOwned) { anyOwn = true; break; }
            if (!anyOwn && FindObjectOfType<ShahedLauncher>() == null) return;

            if (Input.GetKey(KeyCode.LeftAlt))
            {
                altCursorHeld = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (altCursorHeld)
            {
                altCursorHeld = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                try { CursorManager.Refresh(); } catch { }
            }
        }

        static void EnsureResources()
        {
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            if (scanTex == null)
            {
                scanTex = new Texture2D(2, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 2; x++)
                        scanTex.SetPixel(x, y, y == 0 ? new Color(0f, 0f, 0f, 0.45f) : Color.clear);
                scanTex.Apply();
            }
            if (texNoise == null)
            {
                texNoise = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                var px = new Color[128 * 128];
                var rng = new System.Random(1337);
                for (int i = 0; i < px.Length; i++)
                {
                    float g = (float)rng.NextDouble();
                    px[i] = new Color(g, g, g, 1f);
                }
                texNoise.SetPixels(px);
                texNoise.Apply();
            }
            if (texGlow == null)
            {
                texGlow = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var gp = new Color[64 * 64];
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                        float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = Mathf.Pow(1f - r, 2f);
                        gp[y * 64 + x] = new Color(1f, 1f, 1f, a);
                    }
                texGlow.SetPixels(gp);
                texGlow.Apply();
                irField = typeof(Unit).GetField("irSources", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            }
            if (invertMat == null && !invertFailed)
            {
                var sh = Shader.Find("Hidden/Internal-Colored");
                if (sh == null) invertFailed = true;
                else
                {
                    invertMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    invertMat.SetInt("_SrcBlend", (int)BlendMode.OneMinusDstColor);
                    invertMat.SetInt("_DstBlend", (int)BlendMode.Zero);
                    invertMat.SetInt("_Cull", 0);
                    invertMat.SetInt("_ZWrite", 0);
                }
            }
            if (lbl == null)
            {
                lbl = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Normal };
                lbl.normal.textColor = MfdWhite;
                lblBold = new GUIStyle(lbl) { fontSize = 12, fontStyle = FontStyle.Bold };
                lblSmall = new GUIStyle(lbl) { fontSize = 10 };
                lblCenter = new GUIStyle(lblBold) { alignment = TextAnchor.MiddleCenter };
                btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold };
            }
        }

        void OnGUI()
        {
            if (Plugin.IsMenuOrMapOpen() || Plugin.GetLocalAliveAircraft() == null)
            {
                PanelRect = Rect.zero;
                AltSliderRect = Rect.zero;
                FleetPanelRect = Rect.zero;
                TargetListRect = Rect.zero;
                return;
            }
            EnsureResources();

            float W = Screen.width, H = Screen.height;
            var d = ShahedDrone.Controlled;

            if (d == null || !d.HasCamera)
            {
                PanelRect = Rect.zero;
                AltSliderRect = Rect.zero;
                TargetListRect = Rect.zero;
                DrawFleetSwitcher(null, W, H);
                return;
            }

            if (d.phase == ShahedDrone.Phase.ImpactHold)
            {
                PanelRect = Rect.zero;
                AltSliderRect = Rect.zero;
                FleetPanelRect = Rect.zero;
                TargetListRect = Rect.zero;
                lblCenter.normal.textColor = MfdAmber;
                GUI.Label(new Rect(W * 0.5f - 160f, 26f, 320f, 24f), d.WasShotDown ? "DRONE SHOT DOWN" : "IMPACT CONFIRMED", lblCenter);
                return;
            }

            bool hasThermal = d.Spec != null && d.Spec.HasThermal;

            // BHOT thermal invert pass before HUD drawing
            if (hasThermal && d.sensorMode == ShahedDrone.SensorMode.BHOT && Event.current.type == EventType.Repaint && !invertFailed && invertMat != null)
            {
                invertMat.SetPass(0);
                GL.PushMatrix();
                GL.LoadPixelMatrix();
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                GL.Vertex3(0f, H, 0f);
                GL.Vertex3(W, H, 0f);
                GL.Vertex3(W, 0f, 0f);
                GL.Vertex3(0f, 0f, 0f);
                GL.End();
                GL.PopMatrix();
            }

            if (hasThermal && d.sensorMode != ShahedDrone.SensorMode.CCD && Event.current.type == EventType.Repaint)
            {
                DrawSensorGrain(W, H);
                DrawHeatSignatures(d, W, H);
            }

            if (d.JamLevel > 0.04f || d.IsJammedLost)
            {
                DrawJammingOverlay(d, W, H);
                if (d.IsJammedLost)
                {
                    PanelRect = Rect.zero;
                    TargetListRect = Rect.zero;
                    DrawFleetSwitcher(d, W, H);
                    return;
                }
            }

            DrawOpticalFeed(d, W, H);
            DrawFleetSwitcher(d, W, H);
            DrawRightPanel(d, W, H);
            DrawBottomHud(d, W, H);
        }

        void DrawJammingOverlay(ShahedDrone d, float W, float H)
        {
            float lvl = d.IsJammedLost ? 1f : Mathf.Clamp01(d.JamLevel);
            if (Time.unscaledTime >= nextGrain)
            {
                grainOffset = new Vector2(Random.value, Random.value);
                nextGrain = Time.unscaledTime + 0.03f;
            }
            var oc = GUI.color;
            if (lvl >= 0.80f)
            {
                Box(new Rect(0, 0, W, H), Color.black);
            }
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp(lvl * 0.96f, 0.08f, 0.96f));
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), texNoise, new Rect(grainOffset.x, grainOffset.y, W / 96f, H / 96f), true);
            GUI.color = oc;

            if (lvl >= 0.80f || d.IsJammedLost)
            {
                float bw = 280f, bh = 68f;
                var br = new Rect(W * 0.5f - bw * 0.5f, H * 0.5f - bh * 0.5f, bw, bh);
                Box(br, new Color(0.02f, 0.02f, 0.02f, 0.96f));
                int oldSize = lblCenter.fontSize;
                lblCenter.fontSize = 28;
                lblCenter.normal.textColor = Color.white;
                GUI.Label(br, "NO SIGNAL", lblCenter);
                lblCenter.fontSize = oldSize;
            }
        }

        void DrawFleetSwitcher(ShahedDrone active, float W, float H)
        {
            var ownDrones = new List<ShahedDrone>();
            for (int i = 0; i < ShahedDrone.All.Count; i++)
            {
                var dr = ShahedDrone.All[i];
                if (dr != null && dr.IsPlayerOwned) ownDrones.Add(dr);
            }
            if (ownDrones.Count == 0)
            {
                FleetPanelRect = Rect.zero;
                return;
            }

            int rows = 1 + ownDrones.Count;
            float fw = 215f;
            float fh = 26f + rows * 28f + (active == null ? 18f : 4f);
            float fx = 16f;
            float fy = H * 0.5f - fh * 0.5f;
            FleetPanelRect = new Rect(fx, fy, fw, fh);

            Box(FleetPanelRect, BgDark);
            Frame(FleetPanelRect, MfdGreen, 1.2f);

            lblSmall.normal.textColor = MfdGreen;
            GUI.Label(new Rect(fx + 8f, fy + 4f, fw - 16f, 18f), "UNIT CONTROL", lblSmall);

            float y = fy + 24f;
            var oldBg = GUI.backgroundColor;

            GUI.backgroundColor = active == null ? MfdGreen : Color.white;
            if (GUI.Button(new Rect(fx + 8f, y, fw - 16f, 24f), "TRUCK (VEHICLE)", btnStyle))
            {
                if (active != null) ShahedDrone.SwitchToTruck();
            }
            y += 28f;

            for (int i = 0; i < ownDrones.Count; i++)
            {
                var dr = ownDrones[i];
                string tgtInfo;
                if (dr.hasWaypoint)
                {
                    float distKm = Vector3.Distance(dr.transform.position, dr.GetWaypointPos()) / 1000f;
                    tgtInfo = $"{dr.GetTargetName()} ({distKm:F1}km)";
                    if (tgtInfo.Length > 18) tgtInfo = tgtInfo.Substring(0, 18);
                }
                else
                {
                    tgtInfo = dr.autoMode ? "AUTO (NO TGT)" : "MANUAL";
                }

                string dName = dr.Spec != null ? dr.Spec.ShortName : "SHD";
                GUI.backgroundColor = (active == dr) ? MfdGreen : Color.white;
                if (GUI.Button(new Rect(fx + 8f, y, fw - 16f, 24f), $"{dName} #{dr.DroneIndex}: {tgtInfo}", btnStyle))
                {
                    ShahedDrone.SwitchToDrone(dr);
                }
                y += 28f;
            }
            GUI.backgroundColor = oldBg;

            if (active == null)
            {
                lblSmall.normal.textColor = MfdAmber;
                GUI.Label(new Rect(fx + 8f, y, fw - 16f, 16f), "HOLD [ALT] TO CLICK DRONE", lblSmall);
            }
        }

        void DrawOpticalFeed(ShahedDrone d, float W, float H)
        {
            Color brk = new Color(MfdWhite.r, MfdWhite.g, MfdWhite.b, 0.55f);
            float m = 22f, bl = 26f;
            Box(new Rect(m, m, bl, 1.5f), brk); Box(new Rect(m, m, 1.5f, bl), brk);
            Box(new Rect(W - m - bl, m, bl, 1.5f), brk); Box(new Rect(W - m - 1.5f, m, 1.5f, bl), brk);
            Box(new Rect(m, H - m - 1.5f, bl, 1.5f), brk); Box(new Rect(m, H - m - bl, 1.5f, bl), brk);
            Box(new Rect(W - m - bl, H - m - 1.5f, bl, 1.5f), brk); Box(new Rect(W - m - 1.5f, H - m - bl, 1.5f, bl), brk);

            float cx = W * 0.5f, cy = H * 0.5f;
            Color ret = new Color(MfdWhite.r, MfdWhite.g, MfdWhite.b, 0.80f);
            Box(new Rect(cx - 20f, cy - 0.75f, 11f, 1.5f), ret);
            Box(new Rect(cx + 9f, cy - 0.75f, 11f, 1.5f), ret);
            Box(new Rect(cx - 0.75f, cy - 20f, 1.5f, 11f), ret);
            Box(new Rect(cx - 0.75f, cy + 9f, 1.5f, 11f), ret);

            var prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-d.rollDeg, new Vector2(cx, cy));
            Color hCol = new Color(MfdGreen.r, MfdGreen.g, MfdGreen.b, 0.65f);
            Box(new Rect(cx - 52f, cy - 0.75f, 18f, 1.5f), hCol);
            Box(new Rect(cx + 34f, cy - 0.75f, 18f, 1.5f), hCol);
            GUI.matrix = prevMat;

            var cam = Camera.main;
            if (cam == null) return;

            if (d.hasWaypoint)
            {
                Vector3 wp = d.GetWaypointPos();
                Vector3 sp = cam.WorldToScreenPoint(wp);
                if (sp.z > 0.5f)
                {
                    float sx = sp.x, sy = H - sp.y;
                    Frame(new Rect(sx - 10f, sy - 10f, 20f, 20f), MfdGreen, 1.8f);
                    float distKm = Vector3.Distance(d.transform.position, wp) / 1000f;
                    float eta = (distKm * 1000f) / Mathf.Max(20f, d.currentSpeedMs);
                    lblBold.normal.textColor = MfdGreen;
                    GUI.Label(new Rect(sx + 14f, sy - 9f, 180f, 18f), $"TGT  {distKm:F1}km  {eta:F0}s", lblBold);
                }
            }

            try
            {
                if (UnitRegistry.allUnits != null)
                {
                    var list = new List<(Unit u, float dist)>();
                    foreach (var u in UnitRegistry.allUnits)
                    {
                        if (u == null || u.disabled || u == d.waypointUnit) continue;
                        float dist = Vector3.Distance(d.transform.position, u.transform.position);
                        if (dist < 7000f && dist > 40f) list.Add((u, dist));
                    }
                    list.Sort((a, b) => a.dist.CompareTo(b.dist));
                    int count = Mathf.Min(6, list.Count);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 sp = cam.WorldToScreenPoint(list[i].u.transform.position);
                        if (sp.z <= 1f) continue;
                        float sx = sp.x, sy = H - sp.y;
                        if (sx < 30f || sx > W - 30f || sy < 30f || sy > H - 90f) continue;
                        Frame(new Rect(sx - 5f, sy - 5f, 10f, 10f), MfdAmber, 1.2f);
                    }
                }
            }
            catch { }
        }

        void DrawRightPanel(ShahedDrone d, float W, float H)
        {
            float mw = 210f;
            float mx = W - mw - 18f;
            float curY = H * 0.5f - 150f;

            // 1) Zoomed Target Monitor
            if (d.hasWaypoint && d.targetMonRT != null)
            {
                float mh = 236f;
                var boxR = new Rect(mx, curY, mw, mh);
                Box(boxR, BgDark);
                Frame(boxR, MfdGreen, 1.5f);

                lblSmall.normal.textColor = MfdGreen;
                lblSmall.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(mx + 4f, curY + 2f, mw - 8f, 18f), d.GetTargetName(), lblSmall);
                lblSmall.alignment = TextAnchor.UpperLeft;

                var feedR = new Rect(mx + 5f, curY + 21f, mw - 10f, 190f);
                GUI.DrawTexture(feedR, d.targetMonRT, ScaleMode.StretchToFill, false);

                float fcx = feedR.x + feedR.width * 0.5f;
                float fcy = feedR.y + feedR.height * 0.5f;
                Box(new Rect(fcx - 10f, fcy - 0.5f, 7f, 1f), MfdGreen);
                Box(new Rect(fcx + 3f, fcy - 0.5f, 7f, 1f), MfdGreen);
                Box(new Rect(fcx - 0.5f, fcy - 10f, 1f, 7f), MfdGreen);
                Box(new Rect(fcx - 0.5f, fcy + 3f, 1f, 7f), MfdGreen);

                float distKm = Vector3.Distance(d.transform.position, d.GetWaypointPos()) / 1000f;
                float eta = (distKm * 1000f) / Mathf.Max(20f, d.currentSpeedMs);
                lblSmall.normal.textColor = MfdWhite;
                lblSmall.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(mx + 4f, curY + mh - 21f, mw - 8f, 18f), $"RNG {distKm:F1} km  |  ETA {eta:F0} s", lblSmall);
                lblSmall.alignment = TextAnchor.UpperLeft;

                curY += mh + 10f;
            }
            else
            {
                curY += 40f;
            }

            // 2) Clickable Map Targets Lists (Available vs Engaged by Drones)
            var mapTargets = d.GetMapTargets();
            if (mapTargets.Count > 0)
            {
                var available = new List<Unit>();
                var engaged = new List<(Unit u, int droneIdx)>();
                foreach (var u in mapTargets)
                {
                    int byDrone = 0;
                    foreach (var dr in ShahedDrone.All)
                    {
                        if (dr != null && dr.hasWaypoint && dr.waypointUnit == u)
                        {
                            byDrone = dr.DroneIndex;
                            break;
                        }
                    }
                    if (byDrone > 0) engaged.Add((u, byDrone));
                    else available.Add(u);
                }

                float listStartY = curY;
                float totalH = 0f;
                var oldBg = GUI.backgroundColor;

                if (available.Count > 0)
                {
                    int n = Mathf.Min(5, available.Count);
                    float lh = 24f + n * 26f;
                    var rAvail = new Rect(mx, curY, mw, lh);
                    Box(rAvail, BgDark);
                    Frame(rAvail, MfdAmber, 1.2f);
                    lblSmall.normal.textColor = MfdAmber;
                    GUI.Label(new Rect(mx + 8f, curY + 3f, mw - 16f, 18f), "MAP TARGETS", lblSmall);
                    float ty = curY + 22f;
                    for (int i = 0; i < n; i++)
                    {
                        var u = available[i];
                        float distKm = Vector3.Distance(d.transform.position, u.transform.position) / 1000f;
                        string uname = ShortUnitName(u, 14);
                        GUI.backgroundColor = Color.white;
                        if (GUI.Button(new Rect(mx + 6f, ty, mw - 12f, 23f), $"{uname} ({distKm:F1}km)", btnStyle))
                            d.LockUnitTarget(u);
                        ty += 26f;
                    }
                    curY += lh + 8f;
                    totalH += lh + 8f;
                }

                if (engaged.Count > 0)
                {
                    int n = Mathf.Min(4, engaged.Count);
                    float lh = 24f + n * 26f;
                    var rEng = new Rect(mx, curY, mw, lh);
                    Box(rEng, BgDark);
                    Frame(rEng, MfdGreen, 1.2f);
                    lblSmall.normal.textColor = MfdGreen;
                    GUI.Label(new Rect(mx + 8f, curY + 3f, mw - 16f, 18f), "ENGAGED BY DRONES", lblSmall);
                    float ty = curY + 22f;
                    for (int i = 0; i < n; i++)
                    {
                        var item = engaged[i];
                        string uname = ShortUnitName(item.u, 12);
                        GUI.backgroundColor = (d.waypointUnit == item.u) ? MfdGreen : new Color(0.75f, 0.95f, 0.8f, 1f);
                        if (GUI.Button(new Rect(mx + 6f, ty, mw - 12f, 23f), $"{uname} [SHD #{item.droneIdx}]", btnStyle))
                            d.LockUnitTarget(item.u);
                        ty += 26f;
                    }
                    totalH += lh;
                }

                GUI.backgroundColor = oldBg;
                TargetListRect = new Rect(mx, listStartY, mw, totalH);
            }
            else
            {
                TargetListRect = Rect.zero;
            }
        }

        static string ShortUnitName(Unit u, int maxLen)
        {
            string uname = u.name;
            try { if (u.definition != null && !string.IsNullOrEmpty(u.definition.unitName)) uname = u.definition.unitName; } catch { }
            if (uname.Length > maxLen) uname = uname.Substring(0, maxLen);
            return uname;
        }

        void DrawBottomHud(ShahedDrone d, float W, float H)
        {
            bool hasThermal = d.Spec != null && d.Spec.HasThermal;
            float pw = hasThermal ? 520f : 438f, ph = 52f;
            float px = (W - pw) * 0.5f;
            float py = H - ph - 12f;
            PanelRect = new Rect(px, py, pw, ph);

            Box(PanelRect, BgDark);
            Frame(PanelRect, MfdGreen, 1.5f);

            float spdKmh = d.currentSpeedMs * 3.6f;
            float alt = Mathf.Max(0f, d.transform.position.y - Datum.LocalSeaY);
            float hdg = Mathf.Repeat(d.headingDeg, 360f);

            lblBold.normal.textColor = MfdGreen;
            GUI.Label(new Rect(px + 12f, py + 6f, 235f, 18f), $"SPD {spdKmh:F0} KM/H   ALT {alt:F0} M   HDG {hdg:000}°", lblBold);
            lblSmall.normal.textColor = d.isGoAround ? MfdAmber : MfdWhite;
            string phaseTag = d.isGoAround ? "GO-AROUND" : $"ZOOM {d.ZoomFactor:F1}x";
            string dTag = d.Spec != null ? d.Spec.ShortName : "SHAHED";
            GUI.Label(new Rect(px + 12f, py + 26f, 235f, 18f), $"{dTag} #{d.DroneIndex}   {phaseTag}   FUEL {(d.fuel01 * 100f):F0}%", lblSmall);

            // Clean clickable buttons ONLY (no conflicting hotkeys)
            float bx = px + 252f, by = py + 11f;
            string camTxt = d.camMode == ShahedDrone.CamMode.NoseFPV ? "CAM: FPV" : "CAM: 3RD";
            if (GUI.Button(new Rect(bx, by, 84f, 30f), camTxt, btnStyle))
                d.camMode = d.camMode == ShahedDrone.CamMode.NoseFPV ? ShahedDrone.CamMode.Chase : ShahedDrone.CamMode.NoseFPV;

            string modeTxt = d.autoMode ? "AUTO" : "MANUAL";
            var oldBg = GUI.backgroundColor;
            if (d.autoMode) GUI.backgroundColor = MfdGreen;
            if (GUI.Button(new Rect(bx + 88f, by, 84f, 30f), modeTxt, btnStyle))
                d.autoMode = !d.autoMode;
            GUI.backgroundColor = oldBg;

            if (hasThermal)
            {
                string senTxt = d.sensorMode == ShahedDrone.SensorMode.CCD ? "CCD" : (d.sensorMode == ShahedDrone.SensorMode.WHOT ? "WHOT" : "BHOT");
                if (GUI.Button(new Rect(bx + 176f, by, 76f, 30f), senTxt, btnStyle))
                    d.CycleSensor();
            }

            if (d.autoMode)
            {
                float minA = d.Spec != null ? d.Spec.MinAutoAltM : 15f;
                float maxA = d.Spec != null ? d.Spec.MaxAutoAltM : 350f;
                float sw = 320f, sh = 24f;
                AltSliderRect = new Rect((W - sw) * 0.5f, py - sh - 6f, sw, sh);
                Box(AltSliderRect, BgDark);
                Frame(AltSliderRect, MfdGreen, 1.0f);
                lblSmall.normal.textColor = MfdGreen;
                GUI.Label(new Rect(AltSliderRect.x + 8f, AltSliderRect.y + 4f, 115f, 16f), $"AUTO ALT: {d.autoAltM:F0}M", lblSmall);
                d.autoAltM = Mathf.Round(GUI.HorizontalSlider(new Rect(AltSliderRect.x + 124f, AltSliderRect.y + 6f, 184f, 14f), d.autoAltM, minA, maxA));
            }
            else
            {
                AltSliderRect = Rect.zero;
            }
        }

        void DrawSensorGrain(float W, float H)
        {
            var oc = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.06f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), scanTex, new Rect(0f, 0f, 1f, H / 3f), true);
            if (Time.unscaledTime >= nextGrain)
            {
                grainOffset = new Vector2(Random.value, Random.value);
                nextGrain = Time.unscaledTime + 0.04f;
            }
            GUI.color = new Color(1f, 1f, 1f, 0.045f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), texNoise, new Rect(grainOffset.x, grainOffset.y, W / 192f, H / 192f), true);
            GUI.color = oc;
        }

        void DrawHeatSignatures(ShahedDrone d, float W, float H)
        {
            var cam = Camera.main;
            if (cam == null || UnitRegistry.allUnits == null) return;
            Color baseC = d.sensorMode == ShahedDrone.SensorMode.WHOT ? Color.white : Color.black;
            float t = Time.unscaledTime;

            try
            {
                foreach (var u in UnitRegistry.allUnits)
                {
                    if (u == null || u.disabled) continue;
                    float dist = Vector3.Distance(d.transform.position, u.transform.position);
                    if (dist > 14000f || dist < 25f) continue;

                    Vector3 vp = cam.WorldToViewportPoint(u.transform.position);
                    if (vp.z <= 1f || vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f) continue;

                    if (Physics.Linecast(cam.transform.position, u.transform.position, out RaycastHit hit, PhysicsLayers.StaticsMask, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider != null && !hit.collider.transform.IsChildOf(u.transform)) continue;
                    }

                    float heat = (u is Building) ? 0.10f : ((u is Aircraft) ? 0.55f : 0.42f);
                    heat += Mathf.Clamp01(Mathf.Abs(u.speed) / 15f) * 0.35f;
                    try { if (u.HasIRSignature()) heat += 0.15f; } catch { }
                    heat = Mathf.Clamp01(heat) * (0.92f + 0.08f * Mathf.Sin(t * 9f + u.GetInstanceID() * 0.37f));
                    if (heat < 0.18f) continue;

                    Vector2 sp = new Vector2(vp.x * W, (1f - vp.y) * H);
                    float size = Mathf.Clamp(26000f / Mathf.Max(80f, dist) * (62f / Mathf.Max(6f, cam.fieldOfView)), 10f, 75f);

                    var oc = GUI.color;
                    GUI.color = new Color(baseC.r, baseC.g, baseC.b, 0.28f * heat);
                    GUI.DrawTexture(new Rect(sp.x - size * 0.5f, sp.y - size * 0.5f, size, size), texGlow);
                    GUI.color = new Color(baseC.r, baseC.g, baseC.b, 0.40f * heat);
                    GUI.DrawTexture(new Rect(sp.x - size * 0.275f, sp.y - size * 0.275f, size * 0.55f, size * 0.55f), texGlow);
                    GUI.color = oc;
                }
            }
            catch { }
        }

        static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
        static void Frame(Rect r, Color c, float w)
        {
            Box(new Rect(r.x, r.y, r.width, w), c);
            Box(new Rect(r.x, r.yMax - w, r.width, w), c);
            Box(new Rect(r.x, r.y, w, r.height), c);
            Box(new Rect(r.xMax - w, r.y, w, r.height), c);
        }
    }
}
