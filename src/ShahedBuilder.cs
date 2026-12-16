using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;
using UnityEngine;

namespace AtlasShahed
{
    public static class ShahedBuilder
    {
        public static readonly Dictionary<string, GameObject> MissilePrefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<DroneIconKind, Sprite> IconCache = new Dictionary<DroneIconKind, Sprite>();
        static readonly HashSet<int> UsedHashes = new HashSet<int>();

        public static void Build(Encyclopedia enc)
        {
            if (enc == null) enc = Encyclopedia.i;
            if (enc == null || enc.aircraft == null) { Plugin.Warn("Encyclopedia not ready"); return; }

            using (var s = typeof(Plugin).Assembly.GetManifestResourceStream("AtlasShahed.shahed.bin.gz"))
            {
                if (s == null) throw new Exception("embedded resource AtlasShahed.shahed.bin.gz missing");
                Plugin.pack = Pack.Load(s);
            }

            AircraftDefinition atlasDef = FindDef(enc, "ATL_Atlas8x8", "atlas");
            AircraftDefinition msvDef = FindDef(enc, "kar_truk", "msv");
            AircraftDefinition lcv25Def = FindDef(enc, "kar_lcv25", "lcv25");
            AircraftDefinition lcv45Def = FindDef(enc, "kar_lcv45", "lcv45");
            AircraftDefinition ugvDef = FindDef(enc, "kar_UGV1", "ugv");

            var refDef = atlasDef ?? msvDef ?? lcv25Def ?? enc.aircraft.FirstOrDefault(d => d != null && d.unitPrefab != null);
            Plugin.VehicleLayer = refDef != null && refDef.unitPrefab != null ? refDef.unitPrefab.layer : 0;

            CacheExplosionFx();

            var holder = new GameObject("AtlasShahed_Holder");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            holder.hideFlags = HideFlags.HideAndDontSave;

            WeaponInfo donorInfo = null;
            foreach (var wi in Resources.FindObjectsOfTypeAll<WeaponInfo>())
            {
                if (wi == null) continue;
                if (wi.name == "info_rocket_MLRS1" || wi.name == "CruiseMissile1") { donorInfo = wi; break; }
            }
            if (donorInfo == null)
                donorInfo = Resources.FindObjectsOfTypeAll<WeaponInfo>().FirstOrDefault(w => w != null && !w.gun && !w.sling);

            foreach (var spec in ShahedSpec.All)
            {
                var info = donorInfo != null ? UnityEngine.Object.Instantiate(donorInfo) : ScriptableObject.CreateInstance<WeaponInfo>();
                info.name = "SHD_" + spec.Id + "_info";
                info.weaponName = spec.Name;
                info.shortName = spec.ShortName;
                info.description = spec.Desc;
                info.gun = false;
                info.sling = false;
                info.cargo = false;
                info.massPerRound = spec.RoundMass;
                info.weaponIcon = GetDroneIcon(spec.Icon);
                info.costPerRound = spec.PickupCost * 0.25f;

                BuildMissileHostPrefab(enc, holder.transform, spec);

                string launchTag = spec.LaunchSpeedKmh > 0 ? $"{spec.LaunchSpeedKmh:F0}km/h" : "Instant";

                // Multi-drone Rack for Atlas 8x8 & KAR MSV
                bool addAiLoadout = spec.Id == "shahed238" || spec.Id == "shahed136" || spec.Id == "lancet" || spec.Id == "fpvquad";
                var rackMount = CreateMount(enc, holder.transform, spec, $"ATL_mod_{spec.Id}_{spec.RackCount}",
                    $"[DRONE] {spec.Name} x{spec.RackCount} ({launchTag})", spec.RackGroup, spec.RackCount, info, 950f, spec.RackCost, new Vector3(2.2f, 2.8f, 4.8f));
                if (atlasDef != null) AttachToVehicle(atlasDef, rackMount, "Mission module", addAiLoadout, $"[DRONE] {spec.Name} x{spec.RackCount}");
                if (msvDef != null) AttachToVehicle(msvDef, rackMount, "Cargo", addAiLoadout, $"[DRONE] {spec.Name} x{spec.RackCount}");

                // Compact Pickup Launchers tuned per vehicle (KAR LCV25, LCV45, UGV1; skip heavy Geran-5 & FP-5 on small vehicles)
                if (spec.Id != "geran5" && spec.Id != "fp5")
                {
                    if (lcv25Def != null)
                    {
                        var lcv25Mount = CreateMount(enc, holder.transform, spec, $"KAR_lcv25_{spec.Id}_{spec.PickupCount}",
                            $"[DRONE] {spec.Name} {spec.PickupCount}x ({launchTag})", spec.PickupGroup, spec.PickupCount, info, 320f, spec.PickupCost, new Vector3(1.4f, 1.5f, 2.4f), false, new Vector3(0f, 0f, 0.22f));
                        AttachToVehicle(lcv25Def, lcv25Mount, "Truck bed", addAiLoadout, $"[DRONE] {spec.Name} {spec.PickupCount}x");
                    }
                    if (lcv45Def != null)
                    {
                        Vector3 lcv45Off = spec.PickupGroup == "Shahed_Rail_Pickup"
                            ? new Vector3(0f, -0.06f, -0.72f)
                            : new Vector3(0f, -0.04f, -0.60f);
                        var lcv45Mount = CreateMount(enc, holder.transform, spec, $"KAR_lcv45_{spec.Id}_{spec.PickupCount}",
                            $"[DRONE] {spec.Name} {spec.PickupCount}x ({launchTag})", spec.PickupGroup, spec.PickupCount, info, 320f, spec.PickupCost, new Vector3(1.4f, 1.5f, 2.4f), false, lcv45Off);
                        AttachToVehicle(lcv45Def, lcv45Mount, "Roof Mount", false, $"[DRONE] {spec.Name} {spec.PickupCount}x");
                    }
                    if (ugvDef != null && (spec.Id == "lancet" || spec.Id == "fpvquad" || spec.Id == "lucas"))
                    {
                        var ugvMount = CreateMount(enc, holder.transform, spec, $"KAR_ugv_{spec.Id}_{spec.PickupCount}",
                            $"[DRONE] {spec.Name} {spec.PickupCount}x ({launchTag})", spec.PickupGroup, spec.PickupCount, info, 320f, spec.PickupCost, new Vector3(1.4f, 1.5f, 2.4f), false, Vector3.zero);
                        AttachToVehicle(ugvDef, ugvMount, "Main Turret", false, $"[DRONE] {spec.Name} {spec.PickupCount}x");
                    }
                }


            }

            Plugin.Log.LogInfo($"NONZE_DRONE_pack built {ShahedSpec.All.Length} specs: Atlas={atlasDef != null}, MSV={msvDef != null}, LCV25={lcv25Def != null}, LCV45={lcv45Def != null}, UGV1={ugvDef != null}");
        }

        static Sprite GetDroneIcon(DroneIconKind kind)
        {
            if (IconCache.TryGetValue(kind, out var sp) && sp != null) return sp;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            void Fill(float x, float y, bool on)
            {
                int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
                if (ix >= 0 && ix < S && iy >= 0 && iy < S && on) px[iy * S + ix] = Color.white;
            }

            // Draw horizontal silhouette (nose right +X, tail left -X) matching Nuclear Option weaponIcon orientation
            for (int y = 0; y < S; y++)
            {
                float ny = (y - S * 0.5f) / (S * 0.5f); // -1..1
                for (int x = 0; x < S; x++)
                {
                    float nx = (x - S * 0.5f) / (S * 0.5f); // -1..1
                    bool on = false;
                    if (kind == DroneIconKind.Delta)
                    {
                        // Delta wing Shahed/Gerbera/LUCAS silhouette
                        bool fuse = Mathf.Abs(ny) < 0.11f && nx > -0.65f && nx < 0.78f;
                        bool nose = nx >= 0.65f && nx < 0.88f && Mathf.Abs(ny) < 0.11f * (1f - (nx - 0.65f) / 0.25f);
                        float wingSpan = nx < 0.50f && nx > -0.58f ? (0.50f - nx) * 0.66f : 0f;
                        bool wing = Mathf.Abs(ny) < wingSpan;
                        bool tips = nx > -0.64f && nx < -0.44f && Mathf.Abs(Mathf.Abs(ny) - 0.68f) < 0.07f;
                        on = fuse || nose || wing || tips;
                    }
                    else if (kind == DroneIconKind.XWing)
                    {
                        // Lancet-3 tandem X-wing silhouette
                        bool fuse = Mathf.Abs(ny) < 0.08f && nx > -0.74f && nx < 0.78f;
                        bool nose = nx >= 0.72f && nx < 0.90f && Mathf.Abs(ny) < 0.08f * (1f - (nx - 0.72f) / 0.20f);
                        bool fwdWing = nx > 0.02f && nx < 0.30f && Mathf.Abs(ny) < 0.68f - (nx - 0.02f) * 0.4f;
                        bool aftWing = nx > -0.56f && nx < -0.28f && Mathf.Abs(ny) < 0.62f - (nx + 0.56f) * 0.3f;
                        on = fuse || nose || fwdWing || aftWing;
                    }
                    else
                    {
                        // FPV Quadcopter with RPG-7 warhead
                        bool rpg = Mathf.Abs(ny) < 0.09f && nx > -0.60f && nx < 0.85f;
                        bool arm1 = Mathf.Abs(ny - nx * 0.9f) < 0.055f && Mathf.Abs(nx) < 0.55f;
                        bool arm2 = Mathf.Abs(ny + nx * 0.9f) < 0.055f && Mathf.Abs(nx) < 0.55f;
                        bool r1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.52f, 0.48f)) < 0.20f;
                        bool r2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.52f, -0.48f)) < 0.20f;
                        bool r3 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.52f, 0.48f)) < 0.20f;
                        bool r4 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.52f, -0.48f)) < 0.20f;
                        on = rpg || arm1 || arm2 || r1 || r2 || r3 || r4;
                    }
                    Fill(x, y, on);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            IconCache[kind] = sp;
            return sp;
        }

        static AircraftDefinition FindDef(Encyclopedia enc, string keyExact, string nameSub)
        {
            if (Encyclopedia.Lookup != null && Encyclopedia.Lookup.TryGetValue(keyExact, out var ud) && ud is AircraftDefinition ad)
                return ad;
            foreach (var d in enc.aircraft)
            {
                if (d == null || d.unitPrefab == null) continue;
                string k = (d.jsonKey ?? "").ToLowerInvariant();
                string n = (d.unitName ?? "").ToLowerInvariant();
                if (k == keyExact.ToLowerInvariant() || n.Contains(nameSub.ToLowerInvariant()))
                    return d;
            }
            return null;
        }

        static WeaponMount CreateMount(Encyclopedia enc, Transform holder, DroneSpec spec, string key, string mountName, string packGroup, int count, WeaponInfo info, float emptyMass, float cost, Vector3 colSize, bool gearSafety = false, Vector3 visualOffset = default)
        {
            var root = new GameObject("SHD_" + key) { layer = Plugin.VehicleLayer };
            root.transform.SetParent(holder, false);

            var mountRoot = new GameObject("MountVisual") { layer = Plugin.VehicleLayer };
            mountRoot.transform.SetParent(root.transform, false);
            mountRoot.transform.localPosition = visualOffset;

            var nodes = Plugin.pack.Build(packGroup, mountRoot.transform, Plugin.VehicleLayer);
            var pts = new Transform[count];
            var seated = new GameObject[count];

            for (int i = 0; i < count; i++)
            {
                var pt = Pack.Find(nodes, "pt_drone_" + i);
                pts[i] = pt;
                if (pt != null)
                {
                    var sGo = new GameObject("Drone_Seated_" + i) { layer = Plugin.VehicleLayer };
                    sGo.transform.SetParent(pt, false);
                    Plugin.pack.Build(spec.PackGroup, sGo.transform, Plugin.VehicleLayer);
                    if (spec.HasFoldingWings)
                    {
                        foreach (Transform t in sGo.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.StartsWith("wing_f_") || t.name.StartsWith("wing_r_"))
                            {
                                Vector3 rDir = new Vector3(t.localPosition.x, t.localPosition.y, 0f).normalized;
                                if (rDir.sqrMagnitude > 0.01f)
                                    t.localRotation = Quaternion.FromToRotation(rDir, Vector3.back) * t.localRotation;
                                t.localPosition = new Vector3(0f, 0f, t.localPosition.z);
                                t.localScale = t.localScale * 0.16f;
                            }
                        }
                    }
                    seated[i] = sGo;
                }
            }

            var col = root.AddComponent<BoxCollider>();
            col.center = visualOffset + new Vector3(0f, colSize.y * 0.5f, 0f);
            col.size = colSize;

            var launcher = root.AddComponent<ShahedLauncher>();
            launcher.specId = spec.Id;
            launcher.ptDrones = pts;
            launcher.seatedDrones = seated;

            var sw = root.AddComponent<ShahedWeapon>();
            sw.info = info;
            sw.ammo = count;
            sw.Rearmable = true;
            sw.launcher = launcher;
            launcher.linkedWeapon = sw;

            var wm = ScriptableObject.CreateInstance<WeaponMount>();
            wm.name = key;
            wm.jsonKey = key;
            wm.mountName = mountName;
            wm.prefab = root;
            wm.info = info;
            wm.ammo = count;
            wm.turret = false;
            wm.GearSafety = gearSafety;
            wm.GroundSafety = gearSafety;
            wm.emptyMass = emptyMass;
            wm.mass = emptyMass + info.massPerRound * count;
            wm.drag = 0f;
            wm.emptyDrag = 0f;
            wm.RCS = spec.Rcs;
            wm.emptyRCS = 0.4f;
            wm.emptyCost = cost;
            wm.colorable = false;
            wm.dontAutomaticallyAddToEncyclopedia = true;

            if (enc.weaponMounts == null) enc.weaponMounts = new List<WeaponMount>();
            enc.weaponMounts.Add(wm);
            if (Encyclopedia.WeaponLookup == null) Encyclopedia.WeaponLookup = new Dictionary<string, WeaponMount>();
            Encyclopedia.WeaponLookup[wm.jsonKey] = wm;
            if (enc.IndexLookup == null) enc.IndexLookup = new List<INetworkDefinition>();
            ((INetworkDefinition)wm).LookupIndex = enc.IndexLookup.Count;
            enc.IndexLookup.Add(wm);
            return wm;
        }

        static void AttachToVehicle(AircraftDefinition def, WeaponMount wm, string preferredSet, bool addLoadout, string loadoutName)
        {
            var ac = def.unitPrefab.GetComponent<Aircraft>();
            if (ac == null || ac.weaponManager == null || ac.weaponManager.hardpointSets == null || ac.weaponManager.hardpointSets.Length == 0)
                return;

            HardpointSet targetSet = ac.weaponManager.hardpointSets.FirstOrDefault(hs => hs != null && !string.IsNullOrEmpty(hs.name) && hs.name.ToLowerInvariant().Contains(preferredSet.ToLowerInvariant()))
                                     ?? ac.weaponManager.hardpointSets[0];

            if (targetSet.weaponOptions == null) targetSet.weaponOptions = new List<WeaponMount>();
            if (!targetSet.weaponOptions.Contains(wm))
                targetSet.weaponOptions.Add(wm);

            if (addLoadout && def.aircraftParameters != null)
            {
                var std = new StandardLoadout
                {
                    Name = loadoutName,
                    FuelRatio = 1f,
                    loadout = new Loadout { weapons = new List<WeaponMount> { wm } }
                };
                var list = def.aircraftParameters.StandardLoadouts != null ? def.aircraftParameters.StandardLoadouts.ToList() : new List<StandardLoadout>();
                list.Add(std);
                def.aircraftParameters.StandardLoadouts = list.ToArray();
                if (def.aircraftParameters.loadouts == null) def.aircraftParameters.loadouts = new List<Loadout>();
                def.aircraftParameters.loadouts.Add(std.loadout);
            }
        }

        static void BuildMissileHostPrefab(Encyclopedia enc, Transform holder, DroneSpec spec)
        {
            try
            {
                if (enc.missiles == null || enc.missiles.Count == 0) return;
                MissileDefinition donorDef = enc.missiles.FirstOrDefault(m => m != null && m.unitPrefab != null && (m.jsonKey ?? "").ToLowerInvariant().Contains("cruise"))
                                          ?? enc.missiles.FirstOrDefault(m => m != null && m.unitPrefab != null && (m.jsonKey ?? "").ToLowerInvariant().Contains("agm"))
                                          ?? enc.missiles.FirstOrDefault(m => m != null && m.unitPrefab != null);
                if (donorDef == null || donorDef.unitPrefab == null) return;

                var tpl = UnityEngine.Object.Instantiate(donorDef.unitPrefab, holder);
                tpl.name = "SHD_Host_" + spec.Id;
                tpl.transform.localPosition = Vector3.zero;
                tpl.transform.localRotation = Quaternion.identity;
                tpl.transform.localScale = Vector3.one;

                foreach (var r in tpl.GetComponentsInChildren<Renderer>(true))
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = false;
                foreach (var ps in tpl.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    UnityEngine.Object.DestroyImmediate(ps);
                }
                foreach (var tr in tpl.GetComponentsInChildren<TrailRenderer>(true))
                    UnityEngine.Object.DestroyImmediate(tr);
                foreach (var l in tpl.GetComponentsInChildren<Light>(true))
                    UnityEngine.Object.DestroyImmediate(l);
                foreach (var a in tpl.GetComponentsInChildren<AudioSource>(true))
                    UnityEngine.Object.DestroyImmediate(a);

                Plugin.pack.Build(spec.PackGroup, tpl.transform, Plugin.VehicleLayer);

                var mDef = UnityEngine.Object.Instantiate(donorDef);
                mDef.name = "SHD_" + spec.Id;
                mDef.jsonKey = "SHD_" + spec.Id;
                mDef.unitName = spec.Name;
                mDef.code = spec.ShortName;
                mDef.radarSize = spec.Rcs;
                mDef.visibleRange = spec.VisibleRange;
                mDef.unitPrefab = tpl;

                var ms = tpl.GetComponent<Missile>();
                if (ms != null) ((Unit)ms).definition = mDef;

                var ni = tpl.GetComponent<Mirage.NetworkIdentity>();
                if (ni != null) ni.PrefabHash = Fnv.Hash("AtlasShahed/" + spec.Id, UsedHashes);

                enc.missiles.Add(mDef);
                if (Encyclopedia.Lookup != null) Encyclopedia.Lookup[mDef.jsonKey] = mDef;
                if (enc.IndexLookup != null)
                {
                    ((INetworkDefinition)mDef).LookupIndex = enc.IndexLookup.Count;
                    enc.IndexLookup.Add(mDef);
                }

                MissilePrefabs[spec.Id] = tpl;
            }
            catch (Exception e)
            {
                Plugin.Warn("BuildMissileHostPrefab " + spec.Id + ": " + e.Message);
            }
        }

        static void CacheExplosionFx()
        {
            var missiles = Resources.FindObjectsOfTypeAll<Missile>()
                .Where(m => m != null)
                .OrderByDescending(m =>
                {
                    var n = m.name.ToLowerInvariant();
                    if (n.Contains("agm") || n.Contains("lynx") || n.Contains("kingpin") || n.Contains("atgm") || n.Contains("rocket")) return 2;
                    return (n.Contains("cruise") || n.Contains("bomb") || n.Contains("ashm")) ? 0 : 1;
                });

            foreach (var m in missiles)
            {
                var wh = R.Get<object>(m, "warhead");
                if (wh == null) continue;
                var tf = R.Get<GameObject>(wh, "terrainEffect");
                var af = R.Get<GameObject>(wh, "armorEffect");
                var wf = R.Get<GameObject>(wh, "underwaterEffect");
                var airf = R.Get<GameObject>(wh, "airEffect");
                if (tf != null && ShahedDrone.TerrainFx == null) ShahedDrone.TerrainFx = tf;
                if (af != null && ShahedDrone.ArmorFx == null) ShahedDrone.ArmorFx = af;
                if (wf != null && ShahedDrone.WaterFx == null) ShahedDrone.WaterFx = wf;
                if (airf != null && ShahedDrone.AirFx == null) ShahedDrone.AirFx = airf;
                if (ShahedDrone.TerrainFx != null && ShahedDrone.ArmorFx != null && ShahedDrone.WaterFx != null && ShahedDrone.AirFx != null)
                    break;
            }
        }
    }
}
