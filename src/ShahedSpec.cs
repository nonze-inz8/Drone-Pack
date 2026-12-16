using System.Collections.Generic;

namespace AtlasShahed
{
    public enum DroneAudioKind { Jet = 0, Prop = 1, Electric = 2 }
    public enum DroneIconKind { Delta = 0, XWing = 1, Quad = 2 }

    public class DroneSpec
    {
        public string Id;
        public string Name;
        public string ShortName;
        public string PackGroup;
        public string Desc;
        public float LaunchSpeedKmh; // 0 = Instant launch, >0 = Run-up launch
        public float CruiseKmh;
        public float AccelMs2;
        public float WarheadYield;
        public float DirectDmg = 280f;
        public float AutoAltM = 15f;
        public float MinAutoAltM = 15f;
        public float MaxAutoAltM = 350f;
        public float HeatBonus; // direct armor-pierce multiplier on direct hit
        public float FxScale;   // explosion visual scale
        public float Rcs;
        public float VisibleRange;
        public float FuelSec;
        public float RackCost;
        public float PickupCost;
        public float RoundMass;
        public bool IsProp;
        public bool HasRato;
        public float TurnMul;
        public string RackGroup = "Shahed_Rack3";
        public int RackCount = 3;
        public string PickupGroup = "Shahed_Rail_Pickup";
        public int PickupCount = 1;
        public bool IsQuad;
        public bool HasThermal;
        public bool HasFoldingWings;
        public DroneAudioKind Audio;
        public DroneIconKind Icon;
    }

    public static class ShahedSpec
    {
        public static readonly DroneSpec[] All = new[]
        {
            new DroneSpec
            {
                Id = "shahed238", Name = "Shahed-238 Jet", ShortName = "SHD-238", PackGroup = "Shahed_Drone",
                Desc = "Jet-powered delta-wing loitering munition (580 km/h, 95 yield). Requires 80 km/h run-up launch.",
                LaunchSpeedKmh = 80f, CruiseKmh = 580f, AccelMs2 = 10.5f, WarheadYield = 0.85f, DirectDmg = 520f, AutoAltM = 15f, MaxAutoAltM = 5000f, HeatBonus = 32f, FxScale = 0.40f,
                Rcs = 1.40f, VisibleRange = 7500f, FuelSec = 420f, RackCost = 14f, PickupCost = 5f, RoundMass = 240f,
                IsProp = false, HasRato = false, TurnMul = 1.0f, HasThermal = true, Audio = DroneAudioKind.Jet, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "geran5", Name = "Geran-5 Turbojet", ShortName = "GERAN-5", PackGroup = "Geran5_Drone",
                Desc = "Heavy high-speed turbojet cruise drone (680 km/h, 250m..6000m AUTO cruise, heavy armor-piercing warhead). Requires 85 km/h run-up.",
                LaunchSpeedKmh = 85f, CruiseKmh = 680f, AccelMs2 = 14.5f, WarheadYield = 1.35f, DirectDmg = 680f, AutoAltM = 250f, MaxAutoAltM = 6000f, HeatBonus = 36f, FxScale = 0.48f,
                Rcs = 1.80f, VisibleRange = 8500f, FuelSec = 520f, RackCost = 18f, PickupCost = 6.5f, RoundMass = 280f,
                IsProp = false, HasRato = false, TurnMul = 1.1f, HasThermal = true,
                RackGroup = "Geran5_Rack2", RackCount = 2, PickupGroup = "Shahed_Rail_Pickup", PickupCount = 1,
                Audio = DroneAudioKind.Jet, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "shahed136", Name = "Shahed-136 RATO", ShortName = "SHD-136", PackGroup = "Shahed136_Drone",
                Desc = "Piston-engine loitering munition with RATO booster (220 km/h, up to 4000m). Instant stationary launch.",
                LaunchSpeedKmh = 0f, CruiseKmh = 220f, AccelMs2 = 7.5f, WarheadYield = 0.72f, DirectDmg = 460f, AutoAltM = 15f, MaxAutoAltM = 4000f, HeatBonus = 30f, FxScale = 0.38f,
                Rcs = 1.20f, VisibleRange = 6500f, FuelSec = 700f, RackCost = 8f, PickupCost = 3f, RoundMass = 200f,
                IsProp = true, HasRato = true, TurnMul = 0.9f, HasThermal = true, Audio = DroneAudioKind.Prop, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "fp1", Name = "FP-1 Strike UAV", ShortName = "FP-1", PackGroup = "FP1_Drone",
                Desc = "Long-range propeller strike UAV with RATO booster (210 km/h, up to 4000m, thermal EO/IR). Instant stationary launch.",
                LaunchSpeedKmh = 0f, CruiseKmh = 210f, AccelMs2 = 8.0f, WarheadYield = 0.85f, DirectDmg = 500f, AutoAltM = 15f, MaxAutoAltM = 4000f, HeatBonus = 32f, FxScale = 0.42f,
                Rcs = 1.25f, VisibleRange = 6800f, FuelSec = 780f, RackCost = 9.5f, PickupCost = 3.4f, RoundMass = 210f,
                IsProp = true, HasRato = true, TurnMul = 0.95f, HasThermal = true, Audio = DroneAudioKind.Prop, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "fp5", Name = "FP-5 Flamingo", ShortName = "FP-5", PackGroup = "FP5_Drone",
                Desc = "Heavy long-range turbojet cruise drone (900 km/h, 250m..5000m AUTO cruise, heavy warhead). RATO instant launch.",
                LaunchSpeedKmh = 0f, CruiseKmh = 900f, AccelMs2 = 18.0f, WarheadYield = 2.40f, DirectDmg = 980f, AutoAltM = 250f, MaxAutoAltM = 5000f, HeatBonus = 44f, FxScale = 0.60f,
                Rcs = 2.20f, VisibleRange = 9500f, FuelSec = 600f, RackCost = 22f, PickupCost = 22f, RoundMass = 520f,
                IsProp = false, HasRato = true, TurnMul = 1.0f, HasThermal = true,
                RackGroup = "FP5_Rack1", RackCount = 1, PickupGroup = "FP5_Rack1", PickupCount = 1,
                Audio = DroneAudioKind.Jet, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "gerbera", Name = "Gerbera UAV", ShortName = "GERBERA", PackGroup = "Gerbera_Drone",
                Desc = "Lightweight low-cost foam/composite attack UAV (185 km/h, up to 3000m). Requires 55 km/h run-up launch.",
                LaunchSpeedKmh = 55f, CruiseKmh = 185f, AccelMs2 = 6.5f, WarheadYield = 0.16f, DirectDmg = 190f, AutoAltM = 15f, MaxAutoAltM = 3000f, HeatBonus = 24f, FxScale = 0.22f,
                Rcs = 0.90f, VisibleRange = 5500f, FuelSec = 600f, RackCost = 3.5f, PickupCost = 1.2f, RoundMass = 95f,
                IsProp = true, HasRato = false, TurnMul = 1.05f, Audio = DroneAudioKind.Prop, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "lucas", Name = "LUCAS UAV", ShortName = "LUCAS", PackGroup = "LUCAS_Drone",
                Desc = "Low-cost electric combat delta UAV (260 km/h, up to 3000m). Instant pneumatic catapult launch (x4 rack / x2 pickup).",
                LaunchSpeedKmh = 0f, CruiseKmh = 260f, AccelMs2 = 11.5f, WarheadYield = 0.28f, DirectDmg = 300f, AutoAltM = 15f, MaxAutoAltM = 3000f, HeatBonus = 26f, FxScale = 0.26f,
                Rcs = 0.95f, VisibleRange = 5500f, FuelSec = 480f, RackCost = 5.5f, PickupCost = 1.8f, RoundMass = 75f,
                IsProp = true, HasRato = false, TurnMul = 1.15f,
                RackGroup = "Compact_Rack4", RackCount = 4, PickupGroup = "Compact_Pickup2", PickupCount = 2,
                Audio = DroneAudioKind.Electric, Icon = DroneIconKind.Delta
            },
            new DroneSpec
            {
                Id = "lancet", Name = "Lancet-3 (ZALA 52)", ShortName = "LANCET", PackGroup = "Lancet_Drone",
                Desc = "Tube-launched X-wing precision loitering munition (215 km/h, up to 2500m, folding wings, thermal EO/IR). 18-tube battery / 8-tube pickup.",
                LaunchSpeedKmh = 0f, CruiseKmh = 215f, AccelMs2 = 12.0f, WarheadYield = 0.22f, DirectDmg = 480f, AutoAltM = 15f, MaxAutoAltM = 2500f, HeatBonus = 52f, FxScale = 0.24f,
                Rcs = 0.80f, VisibleRange = 4800f, FuelSec = 420f, RackCost = 18.0f, PickupCost = 8.0f, RoundMass = 50f,
                IsProp = true, HasRato = false, TurnMul = 1.25f, HasThermal = true, HasFoldingWings = true,
                RackGroup = "Lancet_Tube18", RackCount = 18, PickupGroup = "Lancet_Tube8", PickupCount = 8,
                Audio = DroneAudioKind.Electric, Icon = DroneIconKind.XWing
            },
            new DroneSpec
            {
                Id = "fpvquad", Name = "FPV Quad RPG-7", ShortName = "FPV-RPG", PackGroup = "FPVQuad_Drone",
                Desc = "Agile strike quadcopter with PG-7V HEAT warhead (150 km/h, up to 1000m). Smooth vertical liftoff from 12-pad deck / 2-pad pickup.",
                LaunchSpeedKmh = 0f, CruiseKmh = 150f, AccelMs2 = 8.5f, WarheadYield = 0.12f, DirectDmg = 400f, AutoAltM = 15f, MaxAutoAltM = 1000f, HeatBonus = 60f, FxScale = 0.20f,
                Rcs = 0.65f, VisibleRange = 4200f, FuelSec = 260f, RackCost = 4.5f, PickupCost = 0.8f, RoundMass = 25f,
                IsProp = true, HasRato = false, TurnMul = 1.85f, IsQuad = true,
                RackGroup = "FPV_Pad12", RackCount = 12, PickupGroup = "FPV_Pad2", PickupCount = 2,
                Audio = DroneAudioKind.Electric, Icon = DroneIconKind.Quad
            }
        };

        static readonly Dictionary<string, DroneSpec> map = new Dictionary<string, DroneSpec>();
        static ShahedSpec()
        {
            foreach (var s in All) map[s.Id] = s;
        }

        public static DroneSpec Get(string id)
        {
            if (!string.IsNullOrEmpty(id) && map.TryGetValue(id, out var s)) return s;
            return All[0];
        }
    }
}
