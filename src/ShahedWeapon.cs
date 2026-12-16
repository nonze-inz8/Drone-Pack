using System.Collections.Generic;
using UnityEngine;

namespace AtlasShahed
{
    public class ShahedWeapon : Weapon
    {
        public ShahedLauncher launcher;
        static readonly Dictionary<int, float> stationCooldown = new Dictionary<int, float>();

        public override int GetAmmoLoaded() => launcher != null ? launcher.remaining : ammo;
        public override int GetAmmoTotal() => launcher != null ? launcher.remaining : ammo;
        public override int GetFullAmmo() => launcher != null ? launcher.capacity : ammo;
        public override float GetReloadProgress() => 1f;
        public override bool HasMagazines() => false;

        public override void Fire(Unit owner, Unit target, Vector3 inheritedVelocity, WeaponStation weaponStation, GlobalPosition aimpoint)
        {
            TryFireOne(owner, target, weaponStation);
        }

        public override void RemoteSingleFire(Unit owner, Unit target, Vector3 inheritedVelocity, WeaponStation weaponStation, GlobalPosition aimpoint)
        {
            TryFireOne(owner, target, weaponStation);
        }

        void TryFireOne(Unit owner, Unit target, WeaponStation ws)
        {
            if (launcher == null || launcher.remaining <= 0) return;
            int key = ws != null ? ((owner != null ? owner.GetInstanceID() * 31 : 0) + ws.Number) : (owner != null ? owner.GetInstanceID() : GetInstanceID());
            if (stationCooldown.TryGetValue(key, out float until) && Time.time < until) return;
            stationCooldown[key] = Time.time + 0.35f;
            launcher.LaunchSingleFromWeapon(target, ws);
            ws?.AccountAmmo();
        }
    }
}
